using System.Text.Json;
using System.Text.Json.Serialization;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;

namespace EDAI.Core.Scripting;

/// <summary>
/// Converts global scripts to/from a portable JSON format.
/// No database dependencies — purely a serialisation concern.
/// </summary>
public sealed class GlobalScriptExportService : IGlobalScriptExportService
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    /// <inheritdoc/>
    public string Serialize(GlobalScriptModel model)
    {
        var doc = new GlobalScriptExportDocument
        {
            ExportedAt = DateTime.UtcNow,
            Script = new GlobalScriptExportPayload
            {
                Name         = model.Name,
                Source       = model.Script,
                IsEnabled    = model.IsEnabled,
                LastModified = model.UpdatedAt,
            },
        };

        return JsonSerializer.Serialize(doc, WriteOptions);
    }

    /// <inheritdoc/>
    public (bool Valid, string? Error, GlobalScriptExportPayload? Payload) Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return (false, "File is empty.", null);

        GlobalScriptExportDocument? doc;
        try
        {
            doc = JsonSerializer.Deserialize<GlobalScriptExportDocument>(json, ReadOptions);
        }
        catch (JsonException ex)
        {
            return (false, $"Not valid JSON: {ex.Message}", null);
        }

        if (doc == null)
            return (false, "File could not be read.", null);

        if (string.IsNullOrWhiteSpace(doc.EdaiExportVersion))
            return (false, "This does not appear to be an EDAI export (missing version marker).", null);

        if (!string.Equals(doc.EdaiExportType, "GlobalScript", StringComparison.OrdinalIgnoreCase))
            return (false, "This file is not a global-script export. Use the correct import action for this file type.", null);

        if (doc.Script == null)
            return (false, "Export file has no script payload.", null);

        if (string.IsNullOrWhiteSpace(doc.Script.Name))
            return (false, "Global script is missing a required Name.", null);

        return (true, null, doc.Script);
    }
}
