using System.IO;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;

namespace EDAI.Core.Pipeline;

public sealed class PresetImportService : IPresetImportService
{
    private readonly IConfigExportService _exportService;
    private readonly IEventConfigurationRepository _configRepo;
    private readonly ICategoryRepository _categoryRepo;
    private readonly string _presetsDir;

    public PresetImportService(
        IConfigExportService exportService,
        IEventConfigurationRepository configRepo,
        ICategoryRepository categoryRepo,
        string presetsDir)
    {
        _exportService = exportService;
        _configRepo    = configRepo;
        _categoryRepo  = categoryRepo;
        _presetsDir    = presetsDir;
    }

    public async Task<(List<PresetCandidate> NewConfigs, List<PresetCandidate> UpdatedConfigs)> ScanAsync()
    {
        var newConfigs     = new List<PresetCandidate>();
        var updatedConfigs = new List<PresetCandidate>();

        if (!Directory.Exists(_presetsDir))
            return (newConfigs, updatedConfigs);

        foreach (var file in Directory.GetFiles(_presetsDir, "*.edai.json", SearchOption.AllDirectories))
        {
            try
            {
                var json = await File.ReadAllTextAsync(file);
                var (valid, _, payload) = _exportService.Deserialize(json);
                if (!valid || payload is null) continue;

                var existing = await _configRepo.GetByPipelineIdAsync(payload.PipelineId);
                if (existing is null)
                    newConfigs.Add(new PresetCandidate(payload, null));
                else if (payload.LastModified > existing.LastModified)
                    updatedConfigs.Add(new PresetCandidate(payload, existing.Id));
                // equal or older → already up to date, skip
            }
            catch { }
        }

        return (newConfigs, updatedConfigs);
    }

    public async Task<EventConfigurationModel> ApplyAsync(ConfigExportPayload payload, int? existingId)
    {
        var categories = await _categoryRepo.GetAllAsync();
        var category   = categories.FirstOrDefault(c =>
            string.Equals(c.Name, payload.CategoryName, StringComparison.OrdinalIgnoreCase));

        int? categoryId = category?.Id;
        if (categoryId is null && !string.IsNullOrWhiteSpace(payload.CategoryName))
            categoryId = (await _categoryRepo.AddAsync(payload.CategoryName)).Id;

        var existingIsEnabled = payload.IsEnabled;
        if (existingId.HasValue)
        {
            var existing = await _configRepo.GetByIdAsync(existingId.Value);
            if (existing is not null)
                existingIsEnabled = existing.IsEnabled;
        }

        var model = new EventConfigurationModel
        {
            Id                     = existingId ?? 0,
            PipelineId             = payload.PipelineId,
            LastModified           = payload.LastModified,
            Title                  = payload.Title,
            Description            = payload.Description,
            CategoryId             = categoryId,
            CategoryName           = payload.CategoryName,
            IsEnabled              = existingIsEnabled,
            TriggerType            = payload.TriggerType,
            TriggerEvent           = payload.TriggerEvent,
            VoiceTriggerPatterns   = payload.VoiceTriggerPatterns,
            VoiceTriggerPatternMode = payload.VoiceTriggerPatternMode,
            TriggerConditionScript = payload.TriggerConditionScript,
            TriggerTimeoutMs       = payload.TriggerTimeoutMs,
            ProcessingType         = payload.ProcessingType,
            ProcessScript          = payload.ProcessScript,
            Prompt                 = payload.Prompt,
            ModelOverride          = payload.ModelOverride,
            DisplayTitle           = payload.DisplayTitle,
            AnnounceTitle          = payload.AnnounceTitle,
            ShowOverlayNotification   = payload.ShowOverlayNotification,
            TtsVoiceMode           = payload.TtsVoiceMode,
            TtsVoiceOverride       = payload.TtsVoiceOverride,
            TtsRateBase            = payload.TtsRateBase,
            TtsRateVariability     = payload.TtsRateVariability,
            TtsPitchBase           = payload.TtsPitchBase,
            TtsPitchVariability    = payload.TtsPitchVariability,
            AiIncludeStatus        = payload.AiIncludeStatus,
            AiIncludeNavRoute      = payload.AiIncludeNavRoute,
            AiIncludeMarket        = payload.AiIncludeMarket,
            AiIncludeOutfitting    = payload.AiIncludeOutfitting,
            AiIncludeShipyard      = payload.AiIncludeShipyard,
            AiIncludeShipLocker    = payload.AiIncludeShipLocker,
            AiIncludeModulesInfo   = payload.AiIncludeModulesInfo,
            AiSessionKeys          = [.. payload.AiSessionKeys],
            Priority               = payload.Priority,
        };

        if (existingId.HasValue)
        {
            await _configRepo.UpdateAsync(model);
            return model;
        }

        return await _configRepo.AddAsync(model);
    }
}
