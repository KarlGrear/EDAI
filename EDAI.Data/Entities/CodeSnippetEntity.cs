namespace EDAI.Data.Entities;

public class CodeSnippetEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public int SortOrder { get; set; }
    public int ItemType { get; set; } = 0;
    public bool IsExpanded { get; set; } = true;
}
