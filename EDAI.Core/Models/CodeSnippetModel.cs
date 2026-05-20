namespace EDAI.Core.Models;

public class CodeSnippetModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public int SortOrder { get; set; }
    public CodeSnippetItemType ItemType { get; set; } = CodeSnippetItemType.Snippet;
    public bool IsExpanded { get; set; } = true;
}
