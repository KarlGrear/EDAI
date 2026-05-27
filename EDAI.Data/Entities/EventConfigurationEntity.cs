namespace EDAI.Data.Entities;

public sealed class EventConfigurationEntity
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? CategoryId { get; set; }
    public CategoryEntity? Category { get; set; }
    public bool IsEnabled { get; set; }
    public string TriggerEvent { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public bool DisplayTitle { get; set; }
    public bool AnnounceTitle { get; set; }
    public bool ShowOverlayNotification { get; set; }
    public string ProcessingType { get; set; } = "None";
    public string? ProcessScript { get; set; }
    public string? ModelOverride { get; set; }
    public string? TestTriggerJson { get; set; }
    public string? TriggerConditionScript { get; set; }
    public long TriggerTimeoutMs { get; set; }
    public string TtsVoiceMode { get; set; } = "SystemDefault";
    public string? TtsVoiceOverride { get; set; }
    public int TtsRateBase { get; set; }
    public int TtsRateVariability { get; set; }
    public int TtsPitchBase { get; set; }
    public int TtsPitchVariability { get; set; }
    public bool AiIncludeStatus { get; set; }
    public bool AiIncludeNavRoute { get; set; }
    public bool AiIncludeMarket { get; set; }
    public bool AiIncludeOutfitting { get; set; }
    public bool AiIncludeShipyard { get; set; }
    public bool AiIncludeShipLocker { get; set; }
    public bool AiIncludeModulesInfo { get; set; }
    public string? AiSessionKeys { get; set; }
    public string Priority { get; set; } = "Low";
    public Guid PipelineId { get; set; }
    public DateTime LastModified { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string TriggerType { get; set; } = "JournalEvent";
    public string? VoiceTriggerPatterns { get; set; }
    public string VoiceTriggerPatternMode { get; set; } = "Simple";
}
