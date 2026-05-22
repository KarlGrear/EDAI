using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

public interface IPresetImportService
{
    Task<(List<PresetCandidate> NewConfigs, List<PresetCandidate> UpdatedConfigs)> ScanAsync();
    Task<EventConfigurationModel> ApplyAsync(ConfigExportPayload payload, int? existingId);
}
