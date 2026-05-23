namespace EDAI.Core.Models;

public sealed class AiResponseReceivedEventArgs : EventArgs
{
    public required string ConfigTitle { get; init; }
    public required bool DisplayTitle { get; init; }
    public required string? DisplayedOutput { get; init; }
    public required string? AnnouncedOutput { get; init; }
    public required DateTime Timestamp { get; init; }
    public required bool ShowOverlayNotification { get; init; }
    public required AnnouncementPriority Priority { get; init; }
    public string PromptSent { get; init; } = string.Empty;
    public string RawAiResponse { get; init; } = string.Empty;
    public string TriggeringEventType { get; init; } = string.Empty;
    public string TriggeringEventJson { get; init; } = string.Empty;
}
