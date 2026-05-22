using CommunityToolkit.Mvvm.ComponentModel;
using EDAI.Core.Models;

namespace EDAI.UI.ViewModels;

public partial class CodeSnippetItemViewModel : ObservableObject
{
    public int Id { get; set; }
    public int SortOrder { get; set; }
    public CodeSnippetItemType ItemType { get; set; }

    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _code = "";
    [ObservableProperty] private bool _isExpanded = true;
    [ObservableProperty] private bool _isVisible = true;
    [ObservableProperty] private int _childCount;

    public bool IsSeparator => ItemType == CodeSnippetItemType.Separator;

    // Set for auto-generated global function snippets — used by the drop handler to
    // insert `using static ClassName;` into the target script automatically.
    public string? GlobalClassName { get; set; }

    // True for system-generated items (Global Functions category); cannot be edited,
    // deleted, or reordered by the user.
    public bool IsSystem { get; set; }

    public string SeparatorLabel => ChildCount > 0 && !IsExpanded
        ? $"{Name} ({ChildCount})"
        : Name;

    partial void OnNameChanged(string value)      => OnPropertyChanged(nameof(SeparatorLabel));
    partial void OnIsExpandedChanged(bool value)  => OnPropertyChanged(nameof(SeparatorLabel));
    partial void OnChildCountChanged(int value)   => OnPropertyChanged(nameof(SeparatorLabel));
}
