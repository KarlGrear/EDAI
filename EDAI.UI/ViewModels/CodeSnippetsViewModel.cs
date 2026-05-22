using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EDAI.UI.ViewModels;

public partial class CodeSnippetsViewModel : ObservableObject
{
    private readonly ICodeSnippetRepository _repository;
    private readonly IGlobalScriptRepository? _globalScriptRepo;

    // Number of system items (Global Functions separator + its children) at the top of Snippets.
    // These are never persisted and cannot be edited/deleted/dragged by the user.
    private int _systemItemCount;

    public ObservableCollection<CodeSnippetItemViewModel> Snippets { get; } = new();

    public Func<string, bool>? ConfirmDelete { get; set; }
    public Func<string, bool>? ConfirmSaveChanges { get; set; }

    public bool IsDirty => SelectedSnippet != null &&
        (EditName != SelectedSnippet.Name ||
         (!IsSeparatorSelected && EditCode != SelectedSnippet.Code));

    [ObservableProperty] private CodeSnippetItemViewModel? selectedSnippet;
    [ObservableProperty] private string editName = "";
    [ObservableProperty] private string editCode = "";
    [ObservableProperty] private bool hasSelection = false;
    [ObservableProperty] private bool isSeparatorSelected = false;

    private bool _keepEditZone;

    public CodeSnippetsViewModel(ICodeSnippetRepository repository)
    {
        _repository = repository;
    }

    public CodeSnippetsViewModel(ICodeSnippetRepository repository, IGlobalScriptRepository globalScriptRepo)
        : this(repository)
    {
        _globalScriptRepo = globalScriptRepo;
    }

    // ── Global Functions system category ─────────────────────────────────────

    public async Task RefreshGlobalFunctionsAsync()
    {
        // Remove old system items
        for (int i = 0; i < _systemItemCount; i++)
            Snippets.RemoveAt(0);
        _systemItemCount = 0;

        if (_globalScriptRepo is null) return;

        var globals = await _globalScriptRepo.GetEnabledAsync();
        var items = new List<CodeSnippetItemViewModel>();
        var separator = new CodeSnippetItemViewModel
        {
            Id         = -1,
            Name       = "Global Functions",
            ItemType   = CodeSnippetItemType.Separator,
            IsExpanded = true,
            IsVisible  = true,
            IsSystem   = true,
        };
        items.Add(separator);

        foreach (var global in globals)
        {
            var methods = ExtractPublicStaticMethods(global.Script, global.Name);
            foreach (var (methodName, paramList) in methods)
            {
                items.Add(new CodeSnippetItemViewModel
                {
                    Id              = -1,
                    Name            = $"{global.Name}.{methodName}",
                    Code            = $"{methodName}({paramList})",
                    ItemType        = CodeSnippetItemType.Snippet,
                    IsVisible       = true,
                    IsSystem        = true,
                    GlobalClassName = global.Name,
                });
            }
        }

        // Update child count on separator
        separator.ChildCount = items.Count - 1;

        // Insert at the top
        for (int i = items.Count - 1; i >= 0; i--)
            Snippets.Insert(0, items[i]);

        _systemItemCount = items.Count;
        RecomputeVisibility();
        RecomputeChildCounts();
    }

    private static List<(string MethodName, string ParamList)> ExtractPublicStaticMethods(
        string scriptSource, string className)
    {
        var result = new List<(string, string)>();
        try
        {
            var tree = CSharpSyntaxTree.ParseText(scriptSource);
            var root = tree.GetRoot();

            var classDecl = root.DescendantNodes()
                .OfType<ClassDeclarationSyntax>()
                .FirstOrDefault(c => c.Identifier.Text == className);
            if (classDecl is null) return result;

            foreach (var method in classDecl.Members.OfType<MethodDeclarationSyntax>())
            {
                bool isPublic  = method.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword));
                bool isStatic  = method.Modifiers.Any(m => m.IsKind(SyntaxKind.StaticKeyword));
                if (!isPublic || !isStatic) continue;

                var paramList = string.Join(", ", method.ParameterList.Parameters
                    .Select(p => p.Identifier.Text));
                result.Add((method.Identifier.Text, paramList));
            }
        }
        catch { /* silently ignore parse errors */ }
        return result;
    }

    partial void OnSelectedSnippetChanged(CodeSnippetItemViewModel? oldValue, CodeSnippetItemViewModel? newValue)
    {
        if (!_keepEditZone)
            HasSelection = false;
        IsSeparatorSelected = newValue?.IsSeparator ?? false;
        if (newValue != null)
        {
            EditName = newValue.Name;
            EditCode = newValue.Code;
        }
        else
        {
            EditName = "";
            EditCode = "";
        }
    }

    [RelayCommand]
    public void BeginEdit(CodeSnippetItemViewModel item)
    {
        _keepEditZone = true;
        SelectedSnippet = item;
        _keepEditZone = false;
        HasSelection = true;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        var models = await _repository.GetAllAsync();
        Snippets.Clear();
        foreach (var model in models)
        {
            Snippets.Add(new CodeSnippetItemViewModel
            {
                Id = model.Id,
                Name = model.Name,
                Code = model.Code,
                SortOrder = model.SortOrder,
                ItemType = model.ItemType,
                IsExpanded = model.IsExpanded
            });
        }
        RecomputeVisibility();
        RecomputeChildCounts();
    }

    [RelayCommand]
    public async Task AddSnippetAsync()
    {
        var newModel = await _repository.AddAsync(new CodeSnippetModel
        {
            Name = "New Snippet",
            Code = "",
            ItemType = CodeSnippetItemType.Snippet,
            IsExpanded = true
        });

        var item = new CodeSnippetItemViewModel
        {
            Id = newModel.Id,
            Name = newModel.Name,
            Code = newModel.Code,
            SortOrder = newModel.SortOrder,
            ItemType = CodeSnippetItemType.Snippet,
            IsExpanded = true,
            IsVisible = true
        };

        Snippets.Add(item);
        RecomputeChildCounts();
        BeginEdit(item);
    }

    [RelayCommand]
    public async Task AddSeparatorAsync()
    {
        var newModel = await _repository.AddAsync(new CodeSnippetModel
        {
            Name = "New Group",
            Code = "",
            ItemType = CodeSnippetItemType.Separator,
            IsExpanded = true
        });

        var item = new CodeSnippetItemViewModel
        {
            Id = newModel.Id,
            Name = newModel.Name,
            Code = newModel.Code,
            SortOrder = newModel.SortOrder,
            ItemType = CodeSnippetItemType.Separator,
            IsExpanded = true,
            IsVisible = true
        };

        Snippets.Add(item);
        RecomputeChildCounts();
        BeginEdit(item);
    }

    [RelayCommand]
    public async Task DeleteSelectedAsync()
    {
        if (SelectedSnippet == null) return;
        if (ConfirmDelete != null && !ConfirmDelete($"Delete \"{SelectedSnippet.Name}\"?")) return;

        var toDelete = SelectedSnippet;
        var index = Snippets.IndexOf(toDelete);

        await _repository.DeleteAsync(toDelete.Id);
        Snippets.Remove(toDelete);

        RecomputeVisibility();
        RecomputeChildCounts();

        SelectedSnippet = Snippets.Count > 0
            ? Snippets[Math.Min(index, Snippets.Count - 1)]
            : null;
    }

    [RelayCommand]
    public async Task ToggleSeparatorAsync(CodeSnippetItemViewModel separator)
    {
        if (!separator.IsSeparator) return;

        separator.IsExpanded = !separator.IsExpanded;

        await _repository.UpdateAsync(new CodeSnippetModel
        {
            Id = separator.Id,
            Name = separator.Name,
            Code = separator.Code,
            SortOrder = separator.SortOrder,
            ItemType = separator.ItemType,
            IsExpanded = separator.IsExpanded
        });

        RecomputeVisibility();
    }

    [RelayCommand]
    public async Task SaveEditAsync()
    {
        if (SelectedSnippet == null) return;

        SelectedSnippet.Name = EditName;
        SelectedSnippet.Code = IsSeparatorSelected ? "" : EditCode;

        await _repository.UpdateAsync(new CodeSnippetModel
        {
            Id = SelectedSnippet.Id,
            Name = SelectedSnippet.Name,
            Code = SelectedSnippet.Code,
            SortOrder = SelectedSnippet.SortOrder,
            ItemType = SelectedSnippet.ItemType,
            IsExpanded = SelectedSnippet.IsExpanded
        });

        RecomputeChildCounts();
        HasSelection = false;
    }

    [RelayCommand]
    public void CancelEdit()
    {
        if (SelectedSnippet != null)
        {
            EditName = SelectedSnippet.Name;
            EditCode = SelectedSnippet.Code;
        }
        HasSelection = false;
    }

    public async Task MoveItemAsync(CodeSnippetItemViewModel dragged, CodeSnippetItemViewModel target, bool insertAfter)
    {
        if (dragged == target) return;

        var draggedIndex = Snippets.IndexOf(dragged);
        if (draggedIndex < 0) return;

        // Build the group to move: when dragging a separator, carry its children with it.
        var toMove = new List<CodeSnippetItemViewModel> { dragged };
        if (dragged.IsSeparator)
        {
            for (int i = draggedIndex + 1; i < Snippets.Count && !Snippets[i].IsSeparator; i++)
                toMove.Add(Snippets[i]);
        }

        var targetIndex = Snippets.IndexOf(target);
        if (targetIndex < 0) return;
        if (toMove.Contains(target)) return; // can't drop on self or own children

        // Compute insertion index before any removals.
        // When dropping on/near a separator, insert relative to the separator's entire group.
        int insertIndex;
        if (target.IsSeparator)
        {
            if (!insertAfter)
            {
                // Before the target separator
                insertIndex = targetIndex;
            }
            else if (!target.IsExpanded)
            {
                // After the entire collapsed group
                insertIndex = FindGroupEnd(targetIndex) + 1;
            }
            else
            {
                // Inside the expanded group: at the top (just after the separator header)
                insertIndex = targetIndex + 1;
            }
        }
        else
        {
            // Dropping relative to a snippet: find what separator owns the target
            // and insert before/after the target snippet itself
            insertIndex = insertAfter ? targetIndex + 1 : targetIndex;
        }

        // Remove moved items from highest index down to preserve other indices.
        var originalIndices = toMove.Select(item => Snippets.IndexOf(item))
                                    .OrderByDescending(i => i).ToList();
        foreach (var idx in originalIndices)
            Snippets.RemoveAt(idx);

        // Adjust insertIndex for items removed before it.
        int removedBefore = originalIndices.Count(i => i < insertIndex);
        insertIndex = Math.Clamp(insertIndex - removedBefore, 0, Snippets.Count);

        // Insert the group in order.
        for (int i = 0; i < toMove.Count; i++)
            Snippets.Insert(insertIndex + i, toMove[i]);

        // Renumber all sort orders.
        for (int i = 0; i < Snippets.Count; i++)
            Snippets[i].SortOrder = i + 1;

        await _repository.UpdateSortOrdersAsync(Snippets.Select(s => new CodeSnippetModel
        {
            Id = s.Id,
            Name = s.Name,
            Code = s.Code,
            SortOrder = s.SortOrder,
            ItemType = s.ItemType,
            IsExpanded = s.IsExpanded
        }));

        RecomputeVisibility();
        RecomputeChildCounts();
    }

    public async Task UpdateSortOrderAsync(CodeSnippetItemViewModel item1, CodeSnippetItemViewModel item2)
    {
        await _repository.UpdateAsync(new CodeSnippetModel
        {
            Id = item1.Id,
            Name = item1.Name,
            Code = item1.Code,
            SortOrder = item1.SortOrder,
            ItemType = item1.ItemType,
            IsExpanded = item1.IsExpanded
        });

        await _repository.UpdateAsync(new CodeSnippetModel
        {
            Id = item2.Id,
            Name = item2.Name,
            Code = item2.Code,
            SortOrder = item2.SortOrder,
            ItemType = item2.ItemType,
            IsExpanded = item2.IsExpanded
        });
    }

    private int FindGroupEnd(int separatorIndex)
    {
        for (int i = separatorIndex + 1; i < Snippets.Count; i++)
        {
            if (Snippets[i].IsSeparator) return i - 1;
        }
        return Snippets.Count - 1;
    }

    public void RecomputeVisibility()
    {
        bool currentGroupExpanded = true;

        foreach (var item in Snippets)
        {
            if (item.IsSeparator)
            {
                item.IsVisible = true;
                currentGroupExpanded = item.IsExpanded;
            }
            else
            {
                item.IsVisible = currentGroupExpanded;
            }
        }
    }

    public void RecomputeChildCounts()
    {
        CodeSnippetItemViewModel? currentSeparator = null;
        int count = 0;

        foreach (var item in Snippets)
        {
            if (item.IsSeparator)
            {
                if (currentSeparator != null)
                    currentSeparator.ChildCount = count;

                currentSeparator = item;
                count = 0;
            }
            else
            {
                count++;
            }
        }

        if (currentSeparator != null)
            currentSeparator.ChildCount = count;
    }
}
