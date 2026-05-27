using System.IO;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;

namespace EDAI.Core.Scripting;

public sealed class GlobalScriptPresetService : IGlobalScriptPresetService
{
    private readonly IGlobalScriptExportService _exportService;
    private readonly IGlobalScriptRepository    _scriptRepo;
    private readonly string                     _presetsDir;

    public GlobalScriptPresetService(
        IGlobalScriptExportService exportService,
        IGlobalScriptRepository scriptRepo,
        string presetsDir)
    {
        _exportService = exportService;
        _scriptRepo    = scriptRepo;
        _presetsDir    = presetsDir;
    }

    public async Task<(List<GlobalScriptPresetCandidate> NewScripts, List<GlobalScriptPresetCandidate> UpdatedScripts)> ScanAsync()
    {
        var newScripts     = new List<GlobalScriptPresetCandidate>();
        var updatedScripts = new List<GlobalScriptPresetCandidate>();

        if (!Directory.Exists(_presetsDir))
            return (newScripts, updatedScripts);

        foreach (var file in Directory.GetFiles(_presetsDir, "*.edai-global.json", SearchOption.AllDirectories))
        {
            try
            {
                var json = await File.ReadAllTextAsync(file);
                var (valid, _, payload) = _exportService.Deserialize(json);
                if (!valid || payload is null) continue;

                var existing = await _scriptRepo.GetByNameAsync(payload.Name);
                if (existing is null)
                    newScripts.Add(new GlobalScriptPresetCandidate(payload, null));
                else if (payload.LastModified > existing.UpdatedAt)
                    updatedScripts.Add(new GlobalScriptPresetCandidate(payload, existing.Id));
                // equal or older → already up to date, skip
            }
            catch { }
        }

        return (newScripts, updatedScripts);
    }

    public async Task<GlobalScriptModel> ApplyAsync(GlobalScriptExportPayload payload, int? existingId)
    {
        if (existingId.HasValue)
        {
            var existing = await _scriptRepo.GetByNameAsync(payload.Name);
            var isEnabled = existing?.IsEnabled ?? payload.IsEnabled;

            var model = new GlobalScriptModel
            {
                Id        = existingId.Value,
                Name      = payload.Name,
                Script    = payload.Source,
                IsEnabled = isEnabled,
                UpdatedAt = payload.LastModified,
            };

            await _scriptRepo.UpdateAsync(model);
            return model;
        }
        else
        {
            var model = new GlobalScriptModel
            {
                Name      = payload.Name,
                Script    = payload.Source,
                IsEnabled = false, // disabled by default — user reviews before enabling
                UpdatedAt = payload.LastModified,
            };

            return await _scriptRepo.AddAsync(model);
        }
    }
}
