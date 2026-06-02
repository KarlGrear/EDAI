using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.Core.Scripting;

namespace EDAI.UI.ViewModels;

// ── Display item types ────────────────────────────────────────────────────────

public sealed class GlobalScriptGroupItem
{
    public string ClassName  { get; init; } = "";
    public bool   IsEnabled  { get; init; }
    public string Label      => IsEnabled ? ClassName : $"{ClassName} (disabled)";
    public List<GlobalMethodBrowserItem> Methods { get; init; } = [];
}

public sealed class GlobalMethodBrowserItem
{
    public string  ClassName    { get; init; } = "";
    public string  MethodName   { get; init; } = "";
    public string  Signature    { get; init; } = "";
    public string? Description  { get; init; }

    // Code fragment inserted at caret: awaited call if async, plain call otherwise.
    public string InsertCode
    {
        get
        {
            var paramList = BuildParamList();
            var call = $"{MethodName}({paramList})";
            return Signature.Contains("Task") ? $"await {call}" : call;
        }
    }

    // Signature parameter names as a comma-separated list for the call expression.
    private string BuildParamList()
    {
        var paren = Signature.IndexOf('(');
        if (paren < 0) return "";
        var inner = Signature[(paren + 1)..].TrimEnd(')', ';').Trim();
        if (string.IsNullOrEmpty(inner)) return "";
        return string.Join(", ", inner.Split(',').Select(p =>
        {
            var parts = p.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 2 ? parts[^1] : p.Trim();
        }));
    }
}

public sealed class SnippetCategoryItem
{
    public string CategoryName { get; init; } = "";
    public List<SnippetBrowserItem> Snippets { get; init; } = [];
}

public sealed class SnippetBrowserItem
{
    public int    Id   { get; init; }
    public string Name { get; init; } = "";
    public string Code { get; init; } = "";
}

// ── ViewModel ─────────────────────────────────────────────────────────────────

public sealed partial class SnippetBrowserViewModel : ObservableObject
{
    private readonly IGlobalScriptRepository _globalRepo;
    private readonly ICodeSnippetRepository  _snippetRepo;
    private readonly ISnippetLibraryEvents   _events;
    private readonly IClipboardService       _clipboard;

    private List<GlobalScriptGroupItem> _allGlobalGroups     = [];
    private List<SnippetCategoryItem>   _allSnippetCategories = [];

    [ObservableProperty] private string  _searchText   = "";
    [ObservableProperty] private object? _selectedItem;

    public ObservableCollection<GlobalScriptGroupItem> GlobalGroups      { get; } = [];
    public ObservableCollection<SnippetCategoryItem>   SnippetCategories { get; } = [];

    // Delegates wired by ScriptDesignerWindow so the browser can act on its editor.
    public Action<string, string?>? InsertAtCursor    { get; set; }
    public Action?                  OpenManagerRequested { get; set; }

    public SnippetBrowserViewModel(
        IGlobalScriptRepository globalRepo,
        ICodeSnippetRepository  snippetRepo,
        ISnippetLibraryEvents   events,
        IClipboardService       clipboard)
    {
        _globalRepo  = globalRepo;
        _snippetRepo = snippetRepo;
        _events      = events;
        _clipboard   = clipboard;

        _events.GlobalScriptsChanged += (_, _) => _ = ReloadGlobalsAsync();
        _events.SnippetsChanged      += (_, _) => _ = ReloadSnippetsAsync();
    }

    public async Task LoadAsync()
    {
        await LoadGlobalsInternalAsync();
        await LoadSnippetsInternalAsync();
        ApplyFilter();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    // ── Commands ──────────────────────────────────────────────────────────────

    [RelayCommand(CanExecute = nameof(CanInsertOrCopy))]
    private void InsertAtCursorAction()
    {
        var (code, className) = GetSelectedCode();
        if (code is null) return;
        InsertAtCursor?.Invoke(code, className);
    }

    [RelayCommand(CanExecute = nameof(CanInsertOrCopy))]
    private async Task CopyToClipboardAsync()
    {
        var (code, _) = GetSelectedCode();
        if (code is null) return;
        await _clipboard.SetTextAsync(code);
    }

    [RelayCommand]
    private void OpenManager() => OpenManagerRequested?.Invoke();

    [RelayCommand]
    private void ClearSearch() => SearchText = "";

    // ── Partial property callbacks ────────────────────────────────────────────

    partial void OnSelectedItemChanged(object? value)
    {
        InsertAtCursorActionCommand.NotifyCanExecuteChanged();
        CopyToClipboardCommand.NotifyCanExecuteChanged();
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private bool CanInsertOrCopy() => SelectedItem is GlobalMethodBrowserItem or SnippetBrowserItem;

    private (string? Code, string? ClassName) GetSelectedCode() => SelectedItem switch
    {
        GlobalMethodBrowserItem m => (m.InsertCode, m.ClassName),
        SnippetBrowserItem      s => (s.Code, null),
        _                         => (null, null),
    };

    private async Task ReloadGlobalsAsync()
    {
        await LoadGlobalsInternalAsync();
        ApplyFilter();
    }

    private async Task ReloadSnippetsAsync()
    {
        await LoadSnippetsInternalAsync();
        ApplyFilter();
    }

    private async Task LoadGlobalsInternalAsync()
    {
        var scripts = await _globalRepo.GetAllAsync();
        _allGlobalGroups = scripts
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .Select(s => new GlobalScriptGroupItem
            {
                ClassName = s.Name,
                IsEnabled = s.IsEnabled,
                Methods   = GlobalMethodParser.Parse(s.Name, s.Script)
                    .Select(m => new GlobalMethodBrowserItem
                    {
                        ClassName   = m.ClassName,
                        MethodName  = m.MethodName,
                        Signature   = m.Signature,
                        Description = m.Description,
                    })
                    .ToList(),
            })
            .ToList();
    }

    private async Task LoadSnippetsInternalAsync()
    {
        var snippets = await _snippetRepo.GetAllAsync();
        _allSnippetCategories = snippets
            .GroupBy(s => s.CategoryName ?? "Uncategorized", StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => new SnippetCategoryItem
            {
                CategoryName = g.Key,
                Snippets     = g.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                                .Select(s => new SnippetBrowserItem { Id = s.Id, Name = s.Name, Code = s.Code })
                                .ToList(),
            })
            .ToList();
    }

    private void ApplyFilter()
    {
        var q = SearchText.Trim();

        GlobalGroups.Clear();
        foreach (var group in FilterGlobalGroups(q))
            GlobalGroups.Add(group);

        SnippetCategories.Clear();
        foreach (var cat in FilterSnippetCategories(q))
            SnippetCategories.Add(cat);
    }

    private IEnumerable<GlobalScriptGroupItem> FilterGlobalGroups(string q)
    {
        if (string.IsNullOrEmpty(q))
            return _allGlobalGroups;

        return _allGlobalGroups.Select(g =>
        {
            bool groupMatch = Contains(g.ClassName, q);
            var methods = g.Methods.Where(m =>
                groupMatch ||
                Contains(m.MethodName, q) ||
                Contains(m.Signature, q) ||
                Contains(m.Description, q)).ToList();

            return methods.Count > 0
                ? new GlobalScriptGroupItem { ClassName = g.ClassName, IsEnabled = g.IsEnabled, Methods = methods }
                : null;
        }).Where(g => g is not null).Cast<GlobalScriptGroupItem>();
    }

    private IEnumerable<SnippetCategoryItem> FilterSnippetCategories(string q)
    {
        if (string.IsNullOrEmpty(q))
            return _allSnippetCategories;

        return _allSnippetCategories.Select(cat =>
        {
            bool catMatch = Contains(cat.CategoryName, q);
            var snippets = cat.Snippets.Where(s =>
                catMatch ||
                Contains(s.Name, q) ||
                Contains(s.Code, q)).ToList();

            return snippets.Count > 0
                ? new SnippetCategoryItem { CategoryName = cat.CategoryName, Snippets = snippets }
                : null;
        }).Where(c => c is not null).Cast<SnippetCategoryItem>();
    }

    private static bool Contains(string? source, string q) =>
        source is not null && source.Contains(q, StringComparison.OrdinalIgnoreCase);
}
