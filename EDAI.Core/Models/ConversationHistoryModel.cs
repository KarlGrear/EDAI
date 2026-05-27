namespace EDAI.Core.Models;

public sealed class ConversationHistoryModel
{
    public int Id { get; init; }
    public string Role { get; set; } = string.Empty;   // "user" or "assistant"
    public string Content { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
