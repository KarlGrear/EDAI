namespace EDAI.Core.Models;

public sealed class EventConfigurationModel
{
    public int Id { get; init; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public bool IsEnabled { get; set; }
    public string TriggerEvent { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public bool DisplayTitle { get; set; }
    public bool AnnounceTitle { get; set; }
    public bool ShowOverlayNotification { get; set; }
    public ScriptProcessingType ProcessingType { get; set; } = ScriptProcessingType.None;
    public string? ProcessScript { get; set; }
    public string? ModelOverride { get; set; }
    public string? TestTriggerJson { get; set; }
    public string? TriggerConditionScript { get; set; }
    public long TriggerTimeoutMs { get; set; }
    public TtsVoiceMode TtsVoiceMode { get; set; } = TtsVoiceMode.SystemDefault;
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
    public List<string> AiSessionKeys { get; set; } = [];
    public AnnouncementPriority Priority { get; set; } = AnnouncementPriority.Low;
    public Guid PipelineId { get; set; }
    public DateTime LastModified { get; set; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; set; }

    // ── Voice trigger (Phase 7A) ─────────────────────────────────────────────
    public TriggerType TriggerType { get; set; } = TriggerType.JournalEvent;
    public string? VoiceTriggerPatterns { get; set; }
    public VoiceTriggerPatternMode VoiceTriggerPatternMode { get; set; } = VoiceTriggerPatternMode.Simple;

    // ── Conversation history (Phase 7B) — transient, not persisted ───────────
    public IReadOnlyList<ConversationHistoryModel>? ConversationHistory { get; set; }
}
