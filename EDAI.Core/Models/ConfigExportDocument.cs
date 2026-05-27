namespace EDAI.Core.Models;

/// <summary>
/// Root wrapper for a shareable event-configuration export file.
/// The <see cref="EdaiExportVersion"/> field acts as a type marker so that imports can
/// reject unrelated JSON files with a clear error message.
/// </summary>
public sealed class ConfigExportDocument
{
    public string EdaiExportVersion { get; init; } = "2.0";
    public DateTime ExportedAt { get; init; } = DateTime.UtcNow;
    public ConfigExportPayload Configuration { get; init; } = new();
}

/// <summary>
/// All shareable fields from <see cref="EventConfigurationModel"/>.
/// Database-specific fields (Id, CategoryId, CreatedAt, UpdatedAt) are excluded.
/// CategoryName is included so the importing system can find or create a matching category.
/// PipelineId is the stable cross-system identity; LastModified is used for import version comparison.
/// </summary>
public sealed class ConfigExportPayload
{
    public Guid PipelineId { get; init; }
    public DateTime LastModified { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? CategoryName { get; init; }

    // Trigger
    public bool IsEnabled { get; init; }
    public TriggerType TriggerType { get; init; } = TriggerType.JournalEvent;
    public string TriggerEvent { get; init; } = string.Empty;
    public string? VoiceTriggerPatterns { get; init; }
    public VoiceTriggerPatternMode VoiceTriggerPatternMode { get; init; } = VoiceTriggerPatternMode.Simple;
    public string? TriggerConditionScript { get; init; }
    public long TriggerTimeoutMs { get; init; }

    // Processing
    public ScriptProcessingType ProcessingType { get; init; } = ScriptProcessingType.None;
    public string? ProcessScript { get; init; }
    public string Prompt { get; init; } = string.Empty;
    public string? ModelOverride { get; init; }
    public bool AiIncludeStatus { get; init; }
    public bool AiIncludeNavRoute { get; init; }
    public bool AiIncludeMarket { get; init; }
    public bool AiIncludeOutfitting { get; init; }
    public bool AiIncludeShipyard { get; init; }
    public bool AiIncludeShipLocker { get; init; }
    public bool AiIncludeModulesInfo { get; init; }
    public List<string> AiSessionKeys { get; init; } = [];

    // Action — display
    public bool DisplayTitle { get; init; }

    // Action — announce
    public bool AnnounceTitle { get; init; }
    public TtsVoiceMode TtsVoiceMode { get; init; } = TtsVoiceMode.SystemDefault;
    public string? TtsVoiceOverride { get; init; }
    public int TtsRateBase { get; init; }
    public int TtsRateVariability { get; init; }
    public int TtsPitchBase { get; init; }
    public int TtsPitchVariability { get; init; }

    public bool ShowOverlayNotification { get; init; }

    public AnnouncementPriority Priority { get; init; } = AnnouncementPriority.Low;
}
