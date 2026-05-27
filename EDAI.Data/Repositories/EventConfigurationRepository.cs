using System.Text.Json;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace EDAI.Data.Repositories;

public sealed class EventConfigurationRepository : IEventConfigurationRepository
{
    private readonly IDbContextFactory<EdaiDbContext> _factory;

    public EventConfigurationRepository(IDbContextFactory<EdaiDbContext> factory) => _factory = factory;

    public async Task<IReadOnlyList<EventConfigurationModel>> GetAllAsync()
    {
        await using var context = await _factory.CreateDbContextAsync();
        var entities = await context.EventConfigurations
            .Include(e => e.Category)
            .OrderBy(e => e.Title)
            .ToListAsync();
        return entities.Select(ToModel).ToList();
    }

    public async Task<IReadOnlyList<EventConfigurationModel>> GetEnabledAsync()
    {
        await using var context = await _factory.CreateDbContextAsync();
        var entities = await context.EventConfigurations
            .Where(e => e.IsEnabled)
            .Include(e => e.Category)
            .ToListAsync();
        return entities.Select(ToModel).ToList();
    }

    public async Task<EventConfigurationModel?> GetByIdAsync(int id)
    {
        await using var context = await _factory.CreateDbContextAsync();
        var entity = await context.EventConfigurations
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == id);
        return entity is not null ? ToModel(entity) : null;
    }

    public async Task<EventConfigurationModel?> GetByPipelineIdAsync(Guid pipelineId)
    {
        await using var context = await _factory.CreateDbContextAsync();
        var entity = await context.EventConfigurations
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.PipelineId == pipelineId);
        return entity is not null ? ToModel(entity) : null;
    }

    public async Task<EventConfigurationModel> AddAsync(EventConfigurationModel model)
    {
        await using var context = await _factory.CreateDbContextAsync();
        var entity = ToEntity(model);
        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        if (entity.PipelineId == Guid.Empty) entity.PipelineId = Guid.NewGuid();
        if (entity.LastModified == default) entity.LastModified = DateTime.UtcNow;
        context.EventConfigurations.Add(entity);
        await context.SaveChangesAsync();
        return await GetByIdAsync(entity.Id) ?? ToModel(entity);
    }

    public async Task UpdateAsync(EventConfigurationModel model)
    {
        await using var context = await _factory.CreateDbContextAsync();
        var entity = await context.EventConfigurations.FindAsync(model.Id)
            ?? throw new InvalidOperationException($"EventConfiguration {model.Id} not found.");
        ApplyToEntity(model, entity);
        entity.UpdatedAt = DateTime.UtcNow;
        // LastModified is set from model via ApplyToEntity — caller controls whether it's UtcNow or a preserved import timestamp
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var context = await _factory.CreateDbContextAsync();
        var entity = await context.EventConfigurations.FindAsync(id);
        if (entity is not null)
        {
            var logs = await context.ResponseLogs
                .Where(r => r.EventConfigurationId == id)
                .ToListAsync();
            context.ResponseLogs.RemoveRange(logs);
            context.EventConfigurations.Remove(entity);
            await context.SaveChangesAsync();
        }
    }

    public async Task SetEnabledAsync(int id, bool isEnabled)
    {
        await using var context = await _factory.CreateDbContextAsync();
        var entity = await context.EventConfigurations.FindAsync(id)
            ?? throw new InvalidOperationException($"EventConfiguration {id} not found.");
        entity.IsEnabled = isEnabled;
        entity.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();
    }

    private static EventConfigurationModel ToModel(EventConfigurationEntity e) => new()
    {
        Id                     = e.Id,
        Title                  = e.Title,
        Description            = e.Description,
        CategoryId             = e.CategoryId,
        CategoryName           = e.Category?.Name,
        IsEnabled              = e.IsEnabled,
        TriggerEvent           = e.TriggerEvent,
        Prompt                 = e.Prompt,
        DisplayTitle           = e.DisplayTitle,
        AnnounceTitle          = e.AnnounceTitle,
        ShowOverlayNotification   = e.ShowOverlayNotification,
        ProcessingType         = Enum.TryParse<ScriptProcessingType>(e.ProcessingType, out var pt) ? pt : ScriptProcessingType.None,
        ProcessScript          = e.ProcessScript,
        ModelOverride          = e.ModelOverride,
        TestTriggerJson        = e.TestTriggerJson,
        TriggerConditionScript = e.TriggerConditionScript,
        TriggerTimeoutMs       = e.TriggerTimeoutMs,
        TtsVoiceMode           = Enum.TryParse<TtsVoiceMode>(e.TtsVoiceMode, out var vm) ? vm : TtsVoiceMode.SystemDefault,
        TtsVoiceOverride       = e.TtsVoiceOverride,
        TtsRateBase            = e.TtsRateBase,
        TtsRateVariability     = e.TtsRateVariability,
        TtsPitchBase           = e.TtsPitchBase,
        TtsPitchVariability    = e.TtsPitchVariability,
        AiIncludeStatus        = e.AiIncludeStatus,
        AiIncludeNavRoute      = e.AiIncludeNavRoute,
        AiIncludeMarket        = e.AiIncludeMarket,
        AiIncludeOutfitting    = e.AiIncludeOutfitting,
        AiIncludeShipyard      = e.AiIncludeShipyard,
        AiIncludeShipLocker    = e.AiIncludeShipLocker,
        AiIncludeModulesInfo   = e.AiIncludeModulesInfo,
        AiSessionKeys          = ParseStringList(e.AiSessionKeys),
        Priority               = Enum.TryParse<AnnouncementPriority>(e.Priority, out var pri) ? pri : AnnouncementPriority.Low,
        PipelineId             = e.PipelineId,
        LastModified           = e.LastModified,
        CreatedAt              = e.CreatedAt,
        UpdatedAt              = e.UpdatedAt,
        TriggerType            = Enum.TryParse<TriggerType>(e.TriggerType, out var tt) ? tt : TriggerType.JournalEvent,
        VoiceTriggerPatterns   = e.VoiceTriggerPatterns,
        VoiceTriggerPatternMode = Enum.TryParse<VoiceTriggerPatternMode>(e.VoiceTriggerPatternMode, out var vtpm) ? vtpm : VoiceTriggerPatternMode.Simple,
    };

    private static EventConfigurationEntity ToEntity(EventConfigurationModel m)
    {
        var entity = new EventConfigurationEntity();
        ApplyToEntity(m, entity);
        return entity;
    }

    private static void ApplyToEntity(EventConfigurationModel m, EventConfigurationEntity e)
    {
        e.Title                  = m.Title;
        e.Description            = m.Description;
        e.CategoryId             = m.CategoryId;
        e.IsEnabled              = m.IsEnabled;
        e.TriggerEvent           = m.TriggerEvent;
        e.Prompt                 = m.Prompt;
        e.DisplayTitle           = m.DisplayTitle;
        e.AnnounceTitle          = m.AnnounceTitle;
        e.ShowOverlayNotification   = m.ShowOverlayNotification;
        e.ProcessingType         = m.ProcessingType.ToString();
        e.ProcessScript          = m.ProcessScript;
        e.ModelOverride          = m.ModelOverride;
        e.TestTriggerJson        = m.TestTriggerJson;
        e.TriggerConditionScript = m.TriggerConditionScript;
        e.TriggerTimeoutMs       = m.TriggerTimeoutMs;
        e.TtsVoiceMode           = m.TtsVoiceMode.ToString();
        e.TtsVoiceOverride       = m.TtsVoiceOverride;
        e.TtsRateBase            = m.TtsRateBase;
        e.TtsRateVariability     = m.TtsRateVariability;
        e.TtsPitchBase           = m.TtsPitchBase;
        e.TtsPitchVariability    = m.TtsPitchVariability;
        e.AiIncludeStatus        = m.AiIncludeStatus;
        e.AiIncludeNavRoute      = m.AiIncludeNavRoute;
        e.AiIncludeMarket        = m.AiIncludeMarket;
        e.AiIncludeOutfitting    = m.AiIncludeOutfitting;
        e.AiIncludeShipyard      = m.AiIncludeShipyard;
        e.AiIncludeShipLocker    = m.AiIncludeShipLocker;
        e.AiIncludeModulesInfo   = m.AiIncludeModulesInfo;
        e.AiSessionKeys          = SerializeStringList(m.AiSessionKeys);
        e.Priority               = m.Priority.ToString();
        e.PipelineId             = m.PipelineId;
        e.LastModified           = m.LastModified;
        e.TriggerType            = m.TriggerType.ToString();
        e.VoiceTriggerPatterns   = m.VoiceTriggerPatterns;
        e.VoiceTriggerPatternMode = m.VoiceTriggerPatternMode.ToString();
    }

    private static List<string> ParseStringList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? []; }
        catch { return []; }
    }

    private static string? SerializeStringList(List<string> list)
        => list.Count == 0 ? null : JsonSerializer.Serialize(list);
}
