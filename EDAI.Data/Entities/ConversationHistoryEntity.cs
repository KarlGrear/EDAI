namespace EDAI.Data.Entities;

public sealed class ConversationHistoryEntity
{
    public int Id { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
