using System.Text.Json;
using System.Text.Json.Serialization;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;

namespace EDAI.Core.Pipeline;

/// <summary>
/// Converts event configurations to/from a portable JSON format.
/// No database dependencies — purely a serialisation concern.
/// </summary>
public sealed class ConfigExportService : IConfigExportService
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
    public string Serialize(EventConfigurationModel config)
    {
        var doc = new ConfigExportDocument
        {
            ExportedAt    = DateTime.UtcNow,
            Configuration = new ConfigExportPayload
            {
                PipelineId           = config.PipelineId,
                LastModified         = config.LastModified,
                Title                = config.Title,
                Description          = config.Description,
                CategoryName         = config.CategoryName,
                IsEnabled            = config.IsEnabled,
                TriggerType          = config.TriggerType,
                TriggerEvent         = config.TriggerEvent,
                VoiceTriggerPatterns = config.VoiceTriggerPatterns,
                VoiceTriggerPatternMode = config.VoiceTriggerPatternMode,
                TriggerConditionScript = config.TriggerConditionScript,
                TriggerTimeoutMs     = config.TriggerTimeoutMs,
                ProcessingType       = config.ProcessingType,
                ProcessScript        = config.ProcessScript,
                Prompt               = config.Prompt,
                ModelOverride        = config.ModelOverride,
                AiIncludeStatus      = config.AiIncludeStatus,
                AiIncludeNavRoute    = config.AiIncludeNavRoute,
                AiIncludeMarket      = config.AiIncludeMarket,
                AiIncludeOutfitting  = config.AiIncludeOutfitting,
                AiIncludeShipyard    = config.AiIncludeShipyard,
                AiIncludeShipLocker  = config.AiIncludeShipLocker,
                AiIncludeModulesInfo = config.AiIncludeModulesInfo,
                AiSessionKeys        = config.AiSessionKeys,
                DisplayTitle         = config.DisplayTitle,
                AnnounceTitle        = config.AnnounceTitle,
                TtsVoiceMode         = config.TtsVoiceMode,
                TtsVoiceOverride     = config.TtsVoiceOverride,
                TtsRateBase          = config.TtsRateBase,
                TtsRateVariability   = config.TtsRateVariability,
                TtsPitchBase         = config.TtsPitchBase,
                TtsPitchVariability  = config.TtsPitchVariability,
                ShowOverlayNotification = config.ShowOverlayNotification,
                Priority             = config.Priority,
            },
        };

        return JsonSerializer.Serialize(doc, WriteOptions);
    }

    /// <inheritdoc/>
    public (bool Valid, string? Error, ConfigExportPayload? Payload) Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return (false, "File is empty.", null);

        ConfigExportDocument? doc;
        try
        {
            doc = JsonSerializer.Deserialize<ConfigExportDocument>(json, ReadOptions);
        }
        catch (JsonException ex)
        {
            return (false, $"Not valid JSON: {ex.Message}", null);
        }

        if (doc == null)
            return (false, "File could not be read.", null);

        if (string.IsNullOrWhiteSpace(doc.EdaiExportVersion))
            return (false, "This does not appear to be an EDAI configuration export (missing version marker).", null);

        if (doc.Configuration == null)
            return (false, "Export file has no configuration payload.", null);

        if (string.IsNullOrWhiteSpace(doc.Configuration.Title))
            return (false, "Configuration is missing a required Title.", null);

        return (true, null, doc.Configuration);
    }
}
