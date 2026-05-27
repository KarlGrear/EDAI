using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

/// <summary>
/// Candidate global script found during a preset scan.
/// <see cref="ExistingId"/> is non-null when the script's <c>Name</c> already exists in the DB.
/// </summary>
public sealed record GlobalScriptPresetCandidate(GlobalScriptExportPayload Payload, int? ExistingId);

/// <summary>
/// Scans the preset directory for <c>.edai-global.json</c> files and applies them to the database.
/// </summary>
public interface IGlobalScriptPresetService
{
    /// <summary>
    /// Scans the preset globals directory and classifies each file as new or updated
    /// relative to what is already in the database.
    /// </summary>
    Task<(List<GlobalScriptPresetCandidate> NewScripts, List<GlobalScriptPresetCandidate> UpdatedScripts)> ScanAsync();

    /// <summary>
    /// Inserts or updates the script described by <paramref name="payload"/>.
    /// When <paramref name="existingId"/> is provided the existing row is updated;
    /// otherwise a new row is inserted (disabled by default so the user can review it).
    /// </summary>
    Task<GlobalScriptModel> ApplyAsync(GlobalScriptExportPayload payload, int? existingId);
}
