using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

/// <summary>
/// Serialises global scripts to a shareable JSON format and deserialises them back.
/// No database access — purely a formatting concern.
/// </summary>
public interface IGlobalScriptExportService
{
    /// <summary>
    /// Converts <paramref name="model"/> to a formatted JSON string ready to be
    /// written to a <c>.edai-global.json</c> file.
    /// </summary>
    string Serialize(GlobalScriptModel model);

    /// <summary>
    /// Parses and validates <paramref name="json"/>.
    /// Returns <c>(true, null, payload)</c> on success.
    /// Returns <c>(false, errorMessage, null)</c> if the JSON is invalid, missing required
    /// fields, or does not look like an EDAI global-script export.
    /// </summary>
    (bool Valid, string? Error, GlobalScriptExportPayload? Payload) Deserialize(string json);
}
