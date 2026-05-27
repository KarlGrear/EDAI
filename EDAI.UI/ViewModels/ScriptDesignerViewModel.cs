using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.Core.Scripting;
using EDAI.UI.Services;

namespace EDAI.UI.ViewModels;

public sealed partial class ScriptDesignerViewModel : ObservableObject
{
    private readonly IScriptingService           _scriptingService;
    private readonly ISessionService             _sessionService;
    private readonly IGlobalScriptRepository     _globalScriptRepo;
    private readonly IEventConfigurationRepository _eventConfigRepo;
    private readonly IGlobalScriptExportService  _globalScriptExportService;
    private readonly IFileDialogService          _fileDialogs;
    private readonly IDialogService              _dialogs;

    // ── Script selector ────────────────────────────────────────────────────
    public ObservableCollection<ScriptSelectorItem> ScriptOptions { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGlobalScript), nameof(ShowEventTestPanel),
        nameof(ShowGlobalTestPanel), nameof(ShowSnippetPanel),
        nameof(WindowTitle))]
    private ScriptSelectorItem? _currentScript;

    // ── Computed visibility flags ──────────────────────────────────────────
    public bool IsGlobalScript      => CurrentScript?.IsGlobalScript ?? false;
    public bool ShowEventTestPanel  => !IsGlobalScript;
    public bool ShowGlobalTestPanel => IsGlobalScript;
    public bool ShowSnippetPanel    => IsProcessScript || IsGlobalScript;

    // ── Event script setup state ───────────────────────────────────────────
    public bool IsProcessScript { get; private set; }
    public bool IsStandalone    { get; private set; }
    public string OkButtonLabel => IsStandalone ? "Close" : "OK";

    public string WindowTitle
    {
        get
        {
            if (IsGlobalScript) return $"Script Designer — {CurrentScript!.DisplayName}";
            if (IsProcessScript) return "Script Designer — Process Script";
            return "Script Designer — Condition Script";
        }
    }

    // ── Editor state ───────────────────────────────────────────────────────
    private bool _loadingScript;

    [ObservableProperty] private string _scriptText = string.Empty;
    [ObservableProperty] private bool   _isDirty;

    // Preserved event script state
    private string _eventScriptText   = string.Empty;
    private string _savedTestTrigger  = "{\n  \"event\": \"TestEvent\",\n  \"StarSystem\": \"Sol\"\n}";

    // Per-global pending edits (id → pending text/name/enabled) so switching and back preserves unsaved work
    private readonly Dictionary<int, (string Script, string Name, bool Enabled)> _pending = [];

    // ── Validation ─────────────────────────────────────────────────────────
    [ObservableProperty] private string _validationOutput = string.Empty;
    [ObservableProperty] private bool   _hasValidationErrors;

    // ── Event script test ──────────────────────────────────────────────────
    [ObservableProperty] private string _testTriggerJson = "{\n  \"event\": \"TestEvent\",\n  \"StarSystem\": \"Sol\"\n}";
    [ObservableProperty] private string _testOutput      = string.Empty;
    [ObservableProperty] private bool   _hasTestOutput;
    [ObservableProperty] private bool   _isTestRunning;

    // ── Global script metadata (toolbar) ──────────────────────────────────
    [ObservableProperty] private string _currentGlobalName    = string.Empty;
    [ObservableProperty] private bool   _currentGlobalEnabled = true;

    // ── Global script test ─────────────────────────────────────────────────
    [ObservableProperty] private string _testExpression      = string.Empty;
    [ObservableProperty] private string _globalTestOutput    = string.Empty;
    [ObservableProperty] private bool   _hasGlobalTestOutput;
    [ObservableProperty] private bool   _isGlobalTestRunning;

    // ── Find References ────────────────────────────────────────────────────
    public ObservableCollection<string> References { get; } = [];
    [ObservableProperty] private bool _hasReferences;

    // ── UI delegates (wired in code-behind, no WPF refs in VM) ────────────
    public Func<string, string, bool?>?   ShowConfirmation   { get; set; }
    public Func<string, string?>?         RequestScriptName  { get; set; }
    public Action<string?, string?>?      OnApplyEventScript { get; set; }
    public event EventHandler?            GlobalScriptsChanged;

    public string GlobalsReference => BuildGlobalsReference();

    public ScriptDesignerViewModel(
        IScriptingService scriptingService,
        ISessionService sessionService,
        IGlobalScriptRepository globalScriptRepo,
        IEventConfigurationRepository eventConfigRepo,
        IGlobalScriptExportService globalScriptExportService,
        IFileDialogService fileDialogs,
        IDialogService dialogs)
    {
        _scriptingService          = scriptingService;
        _sessionService            = sessionService;
        _globalScriptRepo          = globalScriptRepo;
        _eventConfigRepo           = eventConfigRepo;
        _globalScriptExportService = globalScriptExportService;
        _fileDialogs               = fileDialogs;
        _dialogs                   = dialogs;
    }

    // ── Synchronous setup (called before ShowDialog) ───────────────────────

    public void Setup(bool isProcessScript, string? existingScript, string? testTriggerJson)
    {
        IsProcessScript  = isProcessScript;
        _eventScriptText = existingScript ?? string.Empty;
        if (testTriggerJson is not null) _savedTestTrigger = testTriggerJson;
    }

    public void SetupStandalone()
    {
        IsStandalone    = true;
        IsProcessScript = true;
    }

    // ── Async initialisation (called from OnLoaded) ────────────────────────

    public async Task InitialiseAsync()
    {
        await LoadGlobalScriptOptionsAsync();
        await RefreshGlobalScriptsInServiceAsync();

        if (!IsStandalone)
            SelectEventScript();
        else if (ScriptOptions.Count > 0)
            await ActivateItemAsync(ScriptOptions[0]); // ScratchPad always at [0]

        NotifyComputedProperties();
    }

    // ── Script switching ───────────────────────────────────────────────────

    // Returns false if the user cancelled (code-behind should revert ComboBox).
    public async Task<bool> TrySwitchToAsync(ScriptSelectorItem target)
    {
        if (target == CurrentScript) return true;

        // Dirty check only applies when leaving a global script
        if (IsDirty && IsGlobalScript)
        {
            var msg = $"You have unsaved changes in '{CurrentScript!.DisplayName}'.\nApply changes before switching?";
            var answer = ShowConfirmation?.Invoke("Unsaved Changes", msg);
            if (answer == null) return false;   // cancelled
            if (answer == true) await ApplyAsync();
            // false = discard — fall through
        }

        // Stash the current global's pending edits before leaving
        SaveCurrentPendingState();

        await ActivateItemAsync(target);
        return true;
    }

    private void SaveCurrentPendingState()
    {
        if (IsGlobalScript && CurrentScript?.GlobalScript is { } g)
        {
            _pending[g.Id] = (ScriptText, CurrentGlobalName, CurrentGlobalEnabled);
        }
        else if (!IsGlobalScript)
        {
            _eventScriptText = ScriptText;
            _savedTestTrigger = TestTriggerJson;
        }
    }

    private async Task ActivateItemAsync(ScriptSelectorItem item)
    {
        _loadingScript = true;
        try
        {
            if (item.IsGlobalScript)
            {
                var g = item.GlobalScript!;
                if (_pending.TryGetValue(g.Id, out var p))
                {
                    ScriptText           = p.Script;
                    CurrentGlobalName    = p.Name;
                    CurrentGlobalEnabled = p.Enabled;
                }
                else
                {
                    ScriptText           = g.Script;
                    CurrentGlobalName    = g.Name;
                    CurrentGlobalEnabled = g.IsEnabled;
                }
            }
            else
            {
                ScriptText      = _eventScriptText;
                TestTriggerJson = _savedTestTrigger;
            }

            CurrentScript = item;
            IsDirty       = false;
            ValidationOutput    = string.Empty;
            HasValidationErrors = false;
            HasReferences       = false;
            References.Clear();
        }
        finally
        {
            _loadingScript = false;
        }

        // If we don't have global scripts loaded yet, refresh
        if (ScriptOptions.Count == 0)
            await LoadGlobalScriptOptionsAsync();
    }

    // ── Property change side-effects ───────────────────────────────────────

    partial void OnScriptTextChanged(string value)
    {
        if (!_loadingScript) IsDirty = true;
    }

    partial void OnCurrentGlobalNameChanged(string value)
    {
        if (!_loadingScript) IsDirty = true;
    }

    partial void OnCurrentGlobalEnabledChanged(bool value)
    {
        if (!_loadingScript) IsDirty = true;
    }

    // ── Commands ───────────────────────────────────────────────────────────

    [RelayCommand]
    private void Validate()
    {
        if (string.IsNullOrWhiteSpace(ScriptText))
        {
            ValidationOutput    = "Script is empty.";
            HasValidationErrors = false;
            return;
        }

        var errors = _scriptingService.ValidateScript(ScriptText);
        if (errors.Count == 0)
        {
            ValidationOutput    = "No errors found.";
            HasValidationErrors = false;
        }
        else
        {
            ValidationOutput    = string.Join("\n", errors);
            HasValidationErrors = true;
        }
    }

    [RelayCommand]
    private async Task ApplyAsync()
    {
        if (!IsGlobalScript)
        {
            if (OnApplyEventScript is null) return;
            OnApplyEventScript.Invoke(
                string.IsNullOrWhiteSpace(ScriptText) ? null : ScriptText,
                TestTriggerJson);
            ValidationOutput    = "Script applied to form.";
            HasValidationErrors = false;
            return;
        }

        if (CurrentScript?.GlobalScript is not { } global) return;

        var newName = CurrentGlobalName.Trim();
        if (!IsValidIdentifier(newName))
        {
            ValidationOutput    = "Name must be a valid C# identifier (letters, digits, underscores; cannot start with a digit).";
            HasValidationErrors = true;
            return;
        }

        // Rename: update using statics in all referencing scripts
        if (newName != global.Name)
        {
            var ok = await RenameGlobalAsync(global, newName);
            if (!ok) return;
        }

        global.Script    = ScriptText;
        global.IsEnabled = CurrentGlobalEnabled;
        global.Name      = newName;

        await _globalScriptRepo.UpdateAsync(global);
        _pending.Remove(global.Id);

        // Sync the selector item display name
        var item = ScriptOptions.FirstOrDefault(o => o.GlobalScript?.Id == global.Id);
        if (item is not null)
        {
            var idx = ScriptOptions.IndexOf(item);
            ScriptOptions[idx] = new ScriptSelectorItem(global.Name, global);
            CurrentScript = ScriptOptions[idx];
        }

        IsDirty = false;
        ValidationOutput    = "Saved.";
        HasValidationErrors = false;

        await RefreshGlobalScriptsInServiceAsync();
        GlobalScriptsChanged?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private async Task NewGlobalAsync()
    {
        var name = RequestScriptName?.Invoke("Enter a name for the new global script (valid C# identifier):");
        if (string.IsNullOrWhiteSpace(name)) return;

        name = name.Trim();
        if (!IsValidIdentifier(name))
        {
            ValidationOutput    = $"'{name}' is not a valid C# identifier.";
            HasValidationErrors = true;
            return;
        }

        var existing = await _globalScriptRepo.GetByNameAsync(name);
        if (existing is not null)
        {
            ValidationOutput    = $"A global script named '{name}' already exists.";
            HasValidationErrors = true;
            return;
        }

        var template = $$"""
            // {{name}}: describe what this global script does here

            public static class {{name}}
            {
                public static string Example(string input)
                {
                    return input;
                }
            }
            """;

        var model = await _globalScriptRepo.AddAsync(new GlobalScriptModel
        {
            Name      = name,
            Script    = template,
            IsEnabled = true,
            SortOrder = ScriptOptions.Count(o => o.IsGlobalScript),
        });

        var newItem = new ScriptSelectorItem(model.Name, model);
        ScriptOptions.Add(newItem);

        await RefreshGlobalScriptsInServiceAsync();
        GlobalScriptsChanged?.Invoke(this, EventArgs.Empty);

        await ActivateItemAsync(newItem);
    }

    [RelayCommand]
    private async Task DeleteGlobalAsync()
    {
        if (!IsGlobalScript || CurrentScript?.GlobalScript is not { } global) return;

        var refs = await FindReferencesForAsync(global.Name);
        string confirmMsg;
        if (refs.Count > 0)
        {
            confirmMsg = $"'{global.Name}' is referenced in {refs.Count} script(s):\n\n" +
                         string.Join("\n", refs.Take(10)) +
                         (refs.Count > 10 ? $"\n…and {refs.Count - 10} more" : "") +
                         "\n\nDelete anyway?";
        }
        else
        {
            confirmMsg = $"Delete '{global.Name}'? This cannot be undone.";
        }

        if (ShowConfirmation?.Invoke("Delete Global Script", confirmMsg) != true) return;

        await _globalScriptRepo.DeleteAsync(global.Id);
        _pending.Remove(global.Id);

        var idx = ScriptOptions.IndexOf(CurrentScript);
        ScriptOptions.Remove(CurrentScript);

        await RefreshGlobalScriptsInServiceAsync();
        GlobalScriptsChanged?.Invoke(this, EventArgs.Empty);

        // Switch to adjacent item or event script
        ScriptSelectorItem? next = null;
        if (ScriptOptions.Count > 0)
            next = ScriptOptions[Math.Min(idx, ScriptOptions.Count - 1)];
        else if (!IsStandalone)
            next = ScriptSelectorItem.EventScript;

        if (next is not null)
            await ActivateItemAsync(next);
        else
            CurrentScript = null;
    }

    [RelayCommand]
    private async Task FindReferencesAsync()
    {
        if (!IsGlobalScript || CurrentScript?.GlobalScript is not { } global) return;

        References.Clear();
        var refs = await FindReferencesForAsync(global.Name);
        foreach (var r in refs) References.Add(r);
        HasReferences = refs.Count > 0;

        if (refs.Count == 0)
        {
            References.Add($"No scripts reference '{global.Name}'.");
            HasReferences = false;
        }
    }

    [RelayCommand]
    private async Task ExportGlobalAsync()
    {
        if (!IsGlobalScript || CurrentScript?.GlobalScript is not { } global) return;

        var safeName = string.Concat(global.Name.Split(Path.GetInvalidFileNameChars()));
        var path = _fileDialogs.SaveFile(
            title: "Export Global Script",
            defaultFileName: $"{safeName}.edai-global.json",
            filter: "EDAI Global Script (*.edai-global.json)|*.edai-global.json|All files (*.*)|*.*");

        if (path == null) return;

        try
        {
            // Serialize the saved state (not unsaved editor text)
            var json = _globalScriptExportService.Serialize(global);
            await File.WriteAllTextAsync(path, json);
            ValidationOutput    = $"Exported to {Path.GetFileName(path)}.";
            HasValidationErrors = false;
        }
        catch (Exception ex)
        {
            _dialogs.ShowError("Export Error", $"Export failed:\n{ex.Message}");
        }
    }

    [RelayCommand]
    private async Task ImportGlobalAsync()
    {
        var path = _fileDialogs.OpenFile(
            title: "Import Global Script",
            filter: "EDAI Global Script (*.edai-global.json)|*.edai-global.json|All files (*.*)|*.*");

        if (path == null) return;

        string json;
        try
        {
            json = await File.ReadAllTextAsync(path);
        }
        catch (Exception ex)
        {
            _dialogs.ShowError("Import Error", $"Could not read file:\n{ex.Message}");
            return;
        }

        var (valid, error, payload) = _globalScriptExportService.Deserialize(json);
        if (!valid || payload == null)
        {
            _dialogs.ShowError("Import Error", $"Invalid global script file:\n{error}");
            return;
        }

        var existing = await _globalScriptRepo.GetByNameAsync(payload.Name);

        if (existing != null && existing.UpdatedAt > payload.LastModified)
        {
            if (!_dialogs.Confirm("Existing Script is Newer",
                    $"The existing global script '{existing.Name}' was last modified on {existing.UpdatedAt:g} UTC.\n" +
                    $"The script you are importing was last modified on {payload.LastModified:g} UTC.\n\n" +
                    "The existing script is newer. Import anyway?"))
                return;
        }

        if (existing != null)
        {
            existing.Script    = payload.Source;
            existing.UpdatedAt = payload.LastModified;
            await _globalScriptRepo.UpdateAsync(existing);

            // Refresh the selector item text if it's currently loaded
            var item = ScriptOptions.FirstOrDefault(o => o.GlobalScript?.Id == existing.Id);
            if (item is not null)
            {
                var idx = ScriptOptions.IndexOf(item);
                ScriptOptions[idx] = new ScriptSelectorItem(existing.Name, existing);
            }

            ValidationOutput    = $"Updated '{existing.Name}'.";
        }
        else
        {
            var model = await _globalScriptRepo.AddAsync(new GlobalScriptModel
            {
                Name      = payload.Name,
                Script    = payload.Source,
                IsEnabled = false, // disabled by default — user reviews before enabling
                SortOrder = ScriptOptions.Count(o => o.IsGlobalScript),
                UpdatedAt = payload.LastModified,
            });

            var newItem = new ScriptSelectorItem(model.Name, model);
            ScriptOptions.Add(newItem);
            await ActivateItemAsync(newItem);

            ValidationOutput = $"Imported '{model.Name}' (disabled — enable when ready).";
        }

        HasValidationErrors = false;
        await RefreshGlobalScriptsInServiceAsync();
        GlobalScriptsChanged?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private async Task TestRunAsync()
    {
        if (string.IsNullOrWhiteSpace(ScriptText)) return;

        IsTestRunning = true;
        TestOutput    = "Compiling…";
        HasTestOutput = true;

        try
        {
            var allGlobals = await _globalScriptRepo.GetAllAsync();
            var globals    = BuildTestGlobals();
            var output     = await _scriptingService
                .RunForTestAsync(ScriptText, IsProcessScript, globals, allGlobals)
                .ConfigureAwait(true);
            TestOutput    = output;
            HasTestOutput = true;
        }
        catch (Exception ex)
        {
            TestOutput    = $"Error: {ex.Message}";
            HasTestOutput = true;
        }
        finally
        {
            IsTestRunning = false;
        }
    }

    [RelayCommand]
    private async Task RunGlobalTestAsync()
    {
        if (string.IsNullOrWhiteSpace(ScriptText)) return;
        if (string.IsNullOrWhiteSpace(TestExpression))
        {
            GlobalTestOutput    = "Enter a test expression above, e.g. MyClass.MyMethod(42)";
            HasGlobalTestOutput = true;
            return;
        }

        IsGlobalTestRunning = true;
        GlobalTestOutput    = "Compiling…";
        HasGlobalTestOutput = true;

        try
        {
            var output = await _scriptingService
                .RunGlobalTestAsync(ScriptText, TestExpression)
                .ConfigureAwait(true);
            GlobalTestOutput    = output;
            HasGlobalTestOutput = true;
        }
        catch (Exception ex)
        {
            GlobalTestOutput    = $"Error: {ex.Message}";
            HasGlobalTestOutput = true;
        }
        finally
        {
            IsGlobalTestRunning = false;
        }
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private async Task LoadGlobalScriptOptionsAsync()
    {
        var globals = await _globalScriptRepo.GetAllAsync();

        ScriptOptions.Clear();
        if (!IsStandalone)
            ScriptOptions.Add(ScriptSelectorItem.EventScript);
        else
            ScriptOptions.Add(ScriptSelectorItem.ScratchPad);

        foreach (var g in globals)
            ScriptOptions.Add(new ScriptSelectorItem(g.Name, g));
    }

    private void NotifyComputedProperties()
    {
        OnPropertyChanged(nameof(IsGlobalScript));
        OnPropertyChanged(nameof(ShowEventTestPanel));
        OnPropertyChanged(nameof(ShowGlobalTestPanel));
        OnPropertyChanged(nameof(ShowSnippetPanel));
        OnPropertyChanged(nameof(OkButtonLabel));
        OnPropertyChanged(nameof(WindowTitle));
        OnPropertyChanged(nameof(GlobalsReference));
    }

    private void SelectEventScript()
    {
        _loadingScript = true;
        try
        {
            ScriptText      = _eventScriptText;
            TestTriggerJson = _savedTestTrigger;
            CurrentScript   = ScriptSelectorItem.EventScript;
            IsDirty         = false;
        }
        finally
        {
            _loadingScript = false;
        }
    }

    private async Task RefreshGlobalScriptsInServiceAsync()
    {
        var enabled = await _globalScriptRepo.GetEnabledAsync();
        _scriptingService.UpdateGlobalScripts(enabled);
    }

    private ScriptGlobals BuildTestGlobals()
    {
        JsonNode? ParseOrNull(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonNode.Parse(json); } catch { return null; }
        }

        return new ScriptGlobals(_sessionService)
        {
            Trigger = ParseOrNull(TestTriggerJson),
        };
    }

    private async Task<List<string>> FindReferencesForAsync(string className)
    {
        var results = new List<string>();
        var allConfigs = await _eventConfigRepo.GetAllAsync();

        foreach (var cfg in allConfigs)
        {
            if (ReferencesGlobal(cfg.ProcessScript, className))
                results.Add($"{cfg.Title} (process script)");
            if (ReferencesGlobal(cfg.TriggerConditionScript, className))
                results.Add($"{cfg.Title} (condition script)");
        }

        var allGlobals = await _globalScriptRepo.GetAllAsync();
        foreach (var g in allGlobals)
        {
            if (g.Name == className) continue;
            if (ReferencesGlobal(g.Script, className))
                results.Add($"Global: {g.Name}");
        }

        return results;
    }

    private static bool ReferencesGlobal(string? script, string className) =>
        !string.IsNullOrWhiteSpace(script) &&
        script.Contains($"using static {className};", StringComparison.Ordinal);

    private async Task<bool> RenameGlobalAsync(GlobalScriptModel global, string newName)
    {
        // Check name uniqueness
        var conflict = await _globalScriptRepo.GetByNameAsync(newName);
        if (conflict is not null && conflict.Id != global.Id)
        {
            ValidationOutput    = $"A global script named '{newName}' already exists.";
            HasValidationErrors = true;
            return false;
        }

        var oldDirective = $"using static {global.Name};";
        var newDirective = $"using static {newName};";

        // Update all event config scripts
        var allConfigs = await _eventConfigRepo.GetAllAsync();
        foreach (var cfg in allConfigs)
        {
            bool changed = false;
            if (cfg.ProcessScript?.Contains(oldDirective, StringComparison.Ordinal) == true)
            {
                cfg.ProcessScript = cfg.ProcessScript.Replace(oldDirective, newDirective, StringComparison.Ordinal);
                changed = true;
            }
            if (cfg.TriggerConditionScript?.Contains(oldDirective, StringComparison.Ordinal) == true)
            {
                cfg.TriggerConditionScript = cfg.TriggerConditionScript.Replace(
                    oldDirective, newDirective, StringComparison.Ordinal);
                changed = true;
            }
            if (changed) await _eventConfigRepo.UpdateAsync(cfg);
        }

        // Update other global scripts
        var allGlobals = await _globalScriptRepo.GetAllAsync();
        foreach (var g in allGlobals)
        {
            if (g.Id == global.Id) continue;
            if (g.Script.Contains(oldDirective, StringComparison.Ordinal))
            {
                g.Script = g.Script.Replace(oldDirective, newDirective, StringComparison.Ordinal);
                await _globalScriptRepo.UpdateAsync(g);
            }
        }

        // Rename class declaration in the current script text
        ScriptText = ScriptText.Replace(
            $"public static class {global.Name}",
            $"public static class {newName}",
            StringComparison.Ordinal);

        return true;
    }

    private static bool IsValidIdentifier(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        if (!char.IsLetter(name[0]) && name[0] != '_') return false;
        return name.All(c => char.IsLetterOrDigit(c) || c == '_');
    }

    // ── Result for dialog callers ──────────────────────────────────────────

    /// <summary>The current event script text — returned to the caller when OK is clicked.</summary>
    public string ResultScript => _eventScriptText;

    /// <summary>The current test trigger JSON — returned to the caller when OK is clicked.</summary>
    public string ResultTestJson => _savedTestTrigger;

    /// <summary>Captures the current editor state before the dialog closes.</summary>
    public void CommitEventScript()
    {
        if (!IsGlobalScript)
        {
            _eventScriptText = ScriptText;
            _savedTestTrigger = TestTriggerJson;
        }
    }

    internal static string BuildGlobalsReference() => """
        ── Globals available in every script ──────────────────

        Trigger       JsonNode?   The triggering journal event
        Secondary     JsonArray?  Secondary events collected after trigger
        NavRoute      JsonNode?   Current NavRoute.json content
        Status        JsonNode?   Current Status.json content
        Market        JsonNode?   Current Market.json content
        Outfitting    JsonNode?   Current Outfitting.json content
        Shipyard      JsonNode?   Current Shipyard.json content
        ShipLocker    JsonNode?   Current ShipLocker.json content
        ModulesInfo   JsonNode?   Current ModulesInfo.json content
        Session       JsonNode?   session.json — always read fresh at each access

        ── Process scripts only ───────────────────────────────

        Result.Announcement    string?   TTS announcement text
        Result.Display         string?   Display panel text
        Result["key"]          string?   Custom field (|result.key| token)

        ── Session read ───────────────────────────────────────

        var count = Session?["jumpCount"]?.GetValue<int>() ?? 0;
        var name  = Session?["lastSystem"]?.GetValue<string>();
        var flag  = Session?["warned"]?.GetValue<bool>() ?? false;

        ── Session write ──────────────────────────────────────

        SetSession("jumpCount", JsonValue.Create(count + 1));
        SetSession("lastSystem", JsonValue.Create("Sol"));
        SetSession("warned", JsonValue.Create(true));
        DeleteSession("tempKey");   // remove one key
        ClearSession();             // clear all keys

        ── JsonNode access patterns ───────────────────────────

        Trigger?["StarSystem"]?.GetValue<string>()
        Trigger?["RemainingJumpsInRoute"]?.GetValue<int>() ?? 0
        Trigger?["StarPos"]?[0]?.GetValue<double>()
        Trigger?["Factions"]?.AsArray()
          ?.FirstOrDefault(f => f?["Allegiance"]?.GetValue<string>() == "Empire")
        """;
}
