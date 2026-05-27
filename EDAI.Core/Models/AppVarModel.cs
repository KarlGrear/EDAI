namespace EDAI.Core.Models;

public sealed class AppVarModel
{
    public int Id { get; init; }
    public string Key { get; set; } = string.Empty;
    public string? Value { get; set; }
    public string? Description { get; set; }
    public bool IsSecret { get; set; }
    public bool IsSystem { get; set; }
}
