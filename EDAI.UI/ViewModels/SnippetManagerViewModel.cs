using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.Core.Scripting;
using EDAI.UI.Services;

namespace EDAI.UI.ViewModels;

// ── Left-panel item types ─────────────────────────────────────────────────────

public sealed class GlobalScriptManagerItem
{
    public int    Id        { get; init; }
    public string Name      { get; set; } = "";
    public bool   IsEnabled { get; set; }
    public string Label     => IsEnabled ? Name : $"{Name} (disabled)";
}

public sealed class SnippetCategoryManagerItem
{
    public string CategoryName { get; init; } = "";
    public ObservableCollection<SnippetManagerLeafItem> Snippets { get; } = [];
}

public sealed class SnippetManagerLeafItem
{
    public int    Id           { get; init; }
    public string Name         { get; set; } = "";
    public string? CategoryName { get; set; }
}

// ── ViewModel ─────────────────────────────────────────────────────────────────

internal enum ManagerEditorMode { None, Global, Snippet }

public sealed partial class SnippetManagerViewModel : ObservableObject
{
    private readonly IGlobalScriptRepository    _globalRepo;
    private readonly ICodeSnippetRepository     _snippetRepo;
    private readonly ISnippetLibraryEvents      _events;
    private readonly IScriptingService          _scriptingService;
    private readonly IGlobalScriptExportService _exportService;
    private readonly IFileDialogService         _fileDialogs;
    private readonly IDialogService             _dialogs;

    // ── Left panel collections ────────────────────────────────────────────────
    public ObservableCollection<GlobalScriptManagerItem>   GlobalScripts     { get; } = [];
    public ObservableCollection<SnippetCategoryManagerItem> SnippetCategories { get; } = [];

    // ── Selection ─────────────────────────────────────────────────────────────
    [ObservableProperty] private object? _selectedItem;

    private ManagerEditorMode _editorMode = ManagerEditorMode.None;

    public bool IsGlobalSelected  => _editorMode == ManagerEditorMode.Global;
    public bool IsSnippetSelected => _editorMode == ManagerEditorMode.Snippet;
    public bool IsNothingSelected => _editorMode == ManagerEditorMode.None;

    private void SetEditorMode(ManagerEditorMode mode)
    {
        _editorMode = mode;
        OnPropertyChanged(nameof(IsGlobalSelected));
        OnPropertyChanged(nameof(IsSnippetSelected));
        OnPropertyChanged(nameof(IsNothingSelected));
        OnPropertyChanged(nameof(WindowTitle));
    }

    // ── Global script editing ─────────────────────────────────────────────────
    [ObservableProperty] private string _globalName    = "";
    [ObservableProperty] private bool   _globalEnabled = true;
    [ObservableProperty] private string _globalScript  = "";

    // ── Snippet editing ───────────────────────────────────────────────────────
    [ObservableProperty] private string  _snippetName     = "";
    [ObservableProperty] private string  _snippetCategory = "";
    [ObservableProperty] private string  _snippetCode     = "";

    // ── Category autocomplete list ────────────────────────────────────────────
    public ObservableCollection<string> AllCategories { get; } = [];

    // ── Dirty / validation ────────────────────────────────────────────────────
    [ObservableProperty] private bool   _isDirty;
    [ObservableProperty] private string _validationOutput    = "";
    [ObservableProperty] private bool   _hasValidationErrors;
    [ObservableProperty] private string _testExpression      = "";
    [ObservableProperty] private string _testOutput          = "";
    [ObservableProperty] private bool   _hasTestOutput;
    [ObservableProperty] private bool   _isTestRunning;

    // ── Find references ───────────────────────────────────────────────────────
    public ObservableCollection<string> References { get; } = [];
    [ObservableProperty] private bool _hasReferences;

    public string WindowTitle => _editorMode switch
    {
        ManagerEditorMode.Global  => $"Snippet Manager — {GlobalName}",
        ManagerEditorMode.Snippet => $"Snippet Manager — {SnippetName}",
        _                         => "Snippet Manager",
    };

    // ── Pending new snippet (from Save-as-Snippet) ───────────────────────────
    private string? _pendingNewSnippetCode;

    // ── UI delegates ──────────────────────────────────────────────────────────
    public Func<string, string, bool?>? ShowConfirmation { get; set; }

    public SnippetManagerViewModel(
        IGlobalScriptRepository    globalRepo,
        ICodeSnippetRepository     snippetRepo,
        ISnippetLibraryEvents      events,
        IScriptingService          scriptingService,
        IGlobalScriptExportService exportService,
        IFileDialogService         fileDialogs,
        IDialogService             dialogs)
    {
        _globalRepo       = globalRepo;
        _snippetRepo      = snippetRepo;
        _events           = events;
        _scriptingService = scriptingService;
        _exportService    = exportService;
        _fileDialogs      = fileDialogs;
        _dialogs          = dialogs;
    }

    public async Task LoadAsync()
    {
        await LoadGlobalsAsync();
        await LoadSnippetsAsync();
    }

    // Called by ScriptDesignerWindow: open manager and create a new snippet
    // pre-populated with the given code.
    public async Task PrepareNewSnippetAsync(string code)
    {
        _pendingNewSnippetCode = code;
        await LoadAsync();
        StartNewSnippet(code);
    }

    // ── Commands ──────────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task ApplyAsync()
    {
        if (IsGlobalSelected) await ApplyGlobalAsync();
        else if (IsSnippetSelected) await ApplySnippetAsync();
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        if (IsGlobalSelected) await DeleteGlobalAsync();
        else if (IsSnippetSelected) await DeleteSnippetAsync();
    }

    [RelayCommand]
    private void NewGlobal()
    {
        if (!ConfirmDiscardDirty()) return;
        _loading = true;
        try
        {
            SelectedItem  = null;
            GlobalName    = "NewGlobalScript";
            GlobalEnabled = true;
            GlobalScript  =
                "// New global script\n" +
                "public static class NewGlobalScript\n" +
                "{\n" +
                "    public static string Hello() => \"Hello from global script!\";\n" +
                "}\n";
            IsDirty = false;
        }
        finally { _loading = false; }
        SetEditorMode(ManagerEditorMode.Global);
    }

    [RelayCommand]
    private void NewSnippet()
    {
        if (!ConfirmDiscardDirty()) return;
        StartNewSnippet(null);
    }

    [RelayCommand(CanExecute = nameof(IsGlobalSelected))]
    private async Task ExportGlobalAsync()
    {
        if (SelectedItem is not GlobalScriptManagerItem item) return;
        var model = await _globalRepo.GetByNameAsync(item.Name);
        if (model is null) return;
        var path = _fileDialogs.SaveFile("Export Global Script", $"{model.Name}.edai-global.json",
            "Global Script|*.edai-global.json");
        if (path is null) return;
        var json = _exportService.Serialize(model);
        await File.WriteAllTextAsync(path, json);
    }

    [RelayCommand]
    private async Task ImportGlobalAsync()
    {
        if (!ConfirmDiscardDirty()) return;
        var path = _fileDialogs.OpenFile("Import Global Script", "Global Script|*.edai-global.json");
        if (path is null) return;

        var json = await File.ReadAllTextAsync(path);
        var (valid, error, payload) = _exportService.Deserialize(json);
        if (!valid || payload is null)
        {
            _dialogs.ShowError("Import failed", error ?? "The file could not be read or is not a valid global script export.");
            return;
        }
        var model = new GlobalScriptModel
        {
            Name      = payload.Name,
            Script    = payload.Source,
            IsEnabled = payload.IsEnabled,
        };

        var existing = await _globalRepo.GetByNameAsync(model.Name);
        if (existing is not null)
        {
            var ok = ShowConfirmation?.Invoke("Overwrite?",
                $"A global script named '{model.Name}' already exists. Overwrite?");
            if (ok != true) return;
            model.Id = existing.Id;
            await _globalRepo.UpdateAsync(model);
        }
        else
        {
            model = await _globalRepo.AddAsync(model);
        }

        _events.NotifyGlobalScriptsChanged();
        await LoadGlobalsAsync();
        SelectGlobalById(model.Id);
    }

    [RelayCommand(CanExecute = nameof(IsGlobalSelected))]
    private async Task FindRefsAsync()
    {
        if (SelectedItem is not GlobalScriptManagerItem item) return;
        var configs = await _globalRepo.GetAllAsync();
        var name    = item.Name;
        var refs    = (await GetAllEventScriptsAsync())
            .Where(s => GlobalScriptInjector.ParseReferencedNames(s.Script).Contains(name, StringComparer.Ordinal))
            .Select(s => s.Name)
            .ToList();

        References.Clear();
        foreach (var r in refs) References.Add(r);
        HasReferences = refs.Count > 0;
    }

    [RelayCommand(CanExecute = nameof(CanRunTest))]
    private async Task RunTestAsync()
    {
        if (!IsGlobalSelected) return;
        IsTestRunning = true;
        TestOutput    = "";
        HasTestOutput = false;
        try
        {
            var result = await _scriptingService.RunGlobalTestAsync(GlobalScript, TestExpression);
            TestOutput    = result;
            HasTestOutput = !string.IsNullOrEmpty(result);
        }
        catch (Exception ex)
        {
            TestOutput    = ex.Message;
            HasTestOutput = true;
        }
        finally
        {
            IsTestRunning = false;
        }
    }

    // ── Dirty tracking ────────────────────────────────────────────────────────

    partial void OnGlobalNameChanged(string value)    => MarkDirtyIfLoaded();
    partial void OnGlobalEnabledChanged(bool value)   => MarkDirtyIfLoaded();
    partial void OnGlobalScriptChanged(string value)  => MarkDirtyIfLoaded();
    partial void OnSnippetNameChanged(string value)   => MarkDirtyIfLoaded();
    partial void OnSnippetCategoryChanged(string value) => MarkDirtyIfLoaded();
    partial void OnSnippetCodeChanged(string value)   => MarkDirtyIfLoaded();

    partial void OnSelectedItemChanged(object? value)
    {
        DeleteCommand.NotifyCanExecuteChanged();
        ExportGlobalCommand.NotifyCanExecuteChanged();
        FindRefsCommand.NotifyCanExecuteChanged();
        RunTestCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(WindowTitle));
    }

    private bool _loading;
    private void MarkDirtyIfLoaded() { if (!_loading) IsDirty = true; }

    // ── Load helpers ──────────────────────────────────────────────────────────

    private async Task LoadGlobalsAsync()
    {
        var scripts = await _globalRepo.GetAllAsync();
        GlobalScripts.Clear();
        foreach (var s in scripts.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
            GlobalScripts.Add(new GlobalScriptManagerItem { Id = s.Id, Name = s.Name, IsEnabled = s.IsEnabled });
    }

    private async Task LoadSnippetsAsync()
    {
        var snippets = await _snippetRepo.GetAllAsync();
        SnippetCategories.Clear();

        var cats = await _snippetRepo.GetCategoriesAsync();
        foreach (var cat in cats)
        {
            var group = new SnippetCategoryManagerItem { CategoryName = cat };
            foreach (var s in snippets.Where(s =>
                string.Equals(s.CategoryName, cat, StringComparison.OrdinalIgnoreCase))
                .OrderBy(s => s.Name))
            {
                group.Snippets.Add(new SnippetManagerLeafItem
                {
                    Id = s.Id, Name = s.Name, CategoryName = s.CategoryName
                });
            }
            SnippetCategories.Add(group);
        }

        AllCategories.Clear();
        foreach (var c in cats) AllCategories.Add(c);
    }

    // ── Selection activation ──────────────────────────────────────────────────

    public async Task SelectGlobalAsync(GlobalScriptManagerItem item)
    {
        _loading = true;
        try
        {
            var model = (await _globalRepo.GetAllAsync()).FirstOrDefault(s => s.Id == item.Id);
            if (model is null) return;
            GlobalName    = model.Name;
            GlobalEnabled = model.IsEnabled;
            GlobalScript  = model.Script;
            SelectedItem  = item;
            IsDirty       = false;
            ValidationOutput    = "";
            HasValidationErrors = false;
            HasReferences       = false;
            References.Clear();
            TestOutput    = "";
            HasTestOutput = false;
        }
        finally { _loading = false; }
        SetEditorMode(ManagerEditorMode.Global);
    }

    public async Task SelectSnippetAsync(SnippetManagerLeafItem item)
    {
        _loading = true;
        try
        {
            var model = (await _snippetRepo.GetAllAsync()).FirstOrDefault(s => s.Id == item.Id);
            if (model is null) return;
            SnippetName     = model.Name;
            SnippetCategory = model.CategoryName ?? "";
            SnippetCode     = model.Code;
            SelectedItem    = item;
            IsDirty         = false;
        }
        finally { _loading = false; }
        SetEditorMode(ManagerEditorMode.Snippet);
    }

    // ── Private implementation ────────────────────────────────────────────────

    private async Task ApplyGlobalAsync()
    {
        if (string.IsNullOrWhiteSpace(GlobalName)) return;

        if (SelectedItem is GlobalScriptManagerItem existing)
        {
            var model = (await _globalRepo.GetAllAsync()).FirstOrDefault(s => s.Id == existing.Id);
            if (model is null) return;
            model.Name      = GlobalName;
            model.IsEnabled = GlobalEnabled;
            model.Script    = GlobalScript;
            await _globalRepo.UpdateAsync(model);
            existing.Name      = model.Name;
            existing.IsEnabled = model.IsEnabled;
        }
        else
        {
            // New global
            var model = await _globalRepo.AddAsync(new GlobalScriptModel
            {
                Name      = GlobalName,
                IsEnabled = GlobalEnabled,
                Script    = GlobalScript,
            });
            var item = new GlobalScriptManagerItem { Id = model.Id, Name = model.Name, IsEnabled = model.IsEnabled };
            GlobalScripts.Add(item);
            SelectedItem = item;
        }

        IsDirty = false;
        _events.NotifyGlobalScriptsChanged();
        await LoadGlobalsAsync();
    }

    private async Task ApplySnippetAsync()
    {
        if (string.IsNullOrWhiteSpace(SnippetName)) return;

        if (SelectedItem is SnippetManagerLeafItem existing)
        {
            var all = await _snippetRepo.GetAllAsync();
            var model = all.FirstOrDefault(s => s.Id == existing.Id);
            if (model is null) return;
            model.Name         = SnippetName;
            model.CategoryName = string.IsNullOrWhiteSpace(SnippetCategory) ? null : SnippetCategory;
            model.Code         = SnippetCode;
            await _snippetRepo.UpdateAsync(model);
        }
        else
        {
            // New snippet
            var model = await _snippetRepo.AddAsync(new CodeSnippetModel
            {
                Name         = SnippetName,
                CategoryName = string.IsNullOrWhiteSpace(SnippetCategory) ? null : SnippetCategory,
                Code         = SnippetCode,
            });
            var leaf = new SnippetManagerLeafItem { Id = model.Id, Name = model.Name, CategoryName = model.CategoryName };
            SelectedItem = leaf;
        }

        IsDirty = false;
        _events.NotifySnippetsChanged();
        await LoadSnippetsAsync();
    }

    private async Task DeleteGlobalAsync()
    {
        if (SelectedItem is not GlobalScriptManagerItem item) return;
        var ok = ShowConfirmation?.Invoke("Delete Global Script",
            $"Delete '{item.Name}'? This cannot be undone.");
        if (ok != true) return;

        var model = (await _globalRepo.GetAllAsync()).FirstOrDefault(s => s.Id == item.Id);
        if (model is null) return;
        await _globalRepo.DeleteAsync(model.Id);
        GlobalScripts.Remove(item);
        SelectedItem  = null;
        GlobalScript  = "";
        GlobalName    = "";
        IsDirty       = false;
        SetEditorMode(ManagerEditorMode.None);
        _events.NotifyGlobalScriptsChanged();
    }

    private async Task DeleteSnippetAsync()
    {
        if (SelectedItem is not SnippetManagerLeafItem item) return;
        var ok = ShowConfirmation?.Invoke("Delete Snippet",
            $"Delete '{item.Name}'? This cannot be undone.");
        if (ok != true) return;

        await _snippetRepo.DeleteAsync(item.Id);
        SelectedItem    = null;
        SnippetCode     = "";
        SnippetName     = "";
        SnippetCategory = "";
        IsDirty         = false;
        SetEditorMode(ManagerEditorMode.None);
        _events.NotifySnippetsChanged();
        await LoadSnippetsAsync();
    }

    private void StartNewSnippet(string? code)
    {
        _loading = true;
        try
        {
            SelectedItem    = null;
            SnippetName     = "New Snippet";
            SnippetCategory = "";
            SnippetCode     = code ?? "";
            IsDirty         = false;
        }
        finally { _loading = false; }

        SetEditorMode(ManagerEditorMode.Snippet);
    }

    private bool ConfirmDiscardDirty()
    {
        if (!IsDirty) return true;
        var ok = ShowConfirmation?.Invoke("Unsaved Changes", "Discard unsaved changes?");
        return ok != false;
    }

    private bool CanDelete()  => SelectedItem is GlobalScriptManagerItem or SnippetManagerLeafItem;
    private bool CanRunTest() => _editorMode == ManagerEditorMode.Global && !string.IsNullOrWhiteSpace(TestExpression);

    private async Task<List<GlobalScriptModel>> GetAllEventScriptsAsync()
        => await _globalRepo.GetAllAsync();

    private void SelectGlobalById(int id)
    {
        var item = GlobalScripts.FirstOrDefault(g => g.Id == id);
        if (item is not null)
            SelectedItem = item;
    }
}
