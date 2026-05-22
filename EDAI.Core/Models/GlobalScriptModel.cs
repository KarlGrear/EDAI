namespace EDAI.Core.Models;

public sealed class GlobalScriptModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Script { get; set; } = "";
    public bool IsEnabled { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
