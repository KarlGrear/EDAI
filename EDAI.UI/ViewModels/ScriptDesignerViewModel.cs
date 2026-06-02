using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDAI.Core.Interfaces;
using EDAI.Core.Scripting;

namespace EDAI.UI.ViewModels;

public sealed partial class ScriptDesignerViewModel : ObservableObject
{
    private readonly IScriptingService       _scriptingService;
    private readonly ISessionService         _sessionService;
    private readonly IGlobalScriptRepository _globalScriptRepo;

    // ── Event script setup state ──────────────────────────────────────────────
    public bool IsProcessScript { get; private set; }

    public string WindowTitle =>
        IsProcessScript ? "Script Designer — Process Script" : "Script Designer — Condition Script";

    // ── Editor state ──────────────────────────────────────────────────────────
    [ObservableProperty] private string _scriptText = string.Empty;

    private string _eventScriptText  = string.Empty;
    private string _savedTestTrigger = "{\n  \"event\": \"TestEvent\",\n  \"StarSystem\": \"Sol\"\n}";

    // ── Validation ────────────────────────────────────────────────────────────
    [ObservableProperty] private string _validationOutput    = string.Empty;
    [ObservableProperty] private bool   _hasValidationErrors;

    // ── Test ──────────────────────────────────────────────────────────────────
    [ObservableProperty] private string _testTriggerJson = "{\n  \"event\": \"TestEvent\",\n  \"StarSystem\": \"Sol\"\n}";
    [ObservableProperty] private string _testOutput      = string.Empty;
    [ObservableProperty] private bool   _hasTestOutput;
    [ObservableProperty] private bool   _isTestRunning;

    // ── UI delegates ──────────────────────────────────────────────────────────
    public Action<string?, string?>? OnApplyEventScript { get; set; }

    public string GlobalsReference => BuildGlobalsReference();

    public ScriptDesignerViewModel(
        IScriptingService scriptingService,
        ISessionService sessionService,
        IGlobalScriptRepository globalScriptRepo)
    {
        _scriptingService = scriptingService;
        _sessionService   = sessionService;
        _globalScriptRepo = globalScriptRepo;
    }

    // ── Synchronous setup (called before ShowDialog) ──────────────────────────

    public void Setup(bool isProcessScript, string? existingScript, string? testTriggerJson)
    {
        IsProcessScript  = isProcessScript;
        _eventScriptText = existingScript ?? string.Empty;
        if (testTriggerJson is not null) _savedTestTrigger = testTriggerJson;
    }

    // ── Async initialisation (called from OnLoaded) ───────────────────────────

    public async Task InitialiseAsync()
    {
        var enabled = await _globalScriptRepo.GetEnabledAsync();
        _scriptingService.UpdateGlobalScripts(enabled);

        ScriptText      = _eventScriptText;
        TestTriggerJson = _savedTestTrigger;
        OnPropertyChanged(nameof(WindowTitle));
        OnPropertyChanged(nameof(GlobalsReference));
    }

    // ── Commands ──────────────────────────────────────────────────────────────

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
    private void Apply()
    {
        if (OnApplyEventScript is null) return;
        OnApplyEventScript.Invoke(
            string.IsNullOrWhiteSpace(ScriptText) ? null : ScriptText,
            TestTriggerJson);
        ValidationOutput    = "Script applied to form.";
        HasValidationErrors = false;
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

    // ── Helpers ───────────────────────────────────────────────────────────────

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

    // ── Result for dialog callers ─────────────────────────────────────────────

    public string ResultScript   => _eventScriptText;
    public string ResultTestJson => _savedTestTrigger;

    public void CommitEventScript()
    {
        _eventScriptText  = ScriptText;
        _savedTestTrigger = TestTriggerJson;
    }

    internal static string BuildGlobalsReference() => """
        ── Globals available in every script ──────────────────

        Trigger       JsonNode?   The triggering journal event
        NavRoute      JsonNode?   Current NavRoute.json content
        Status        JsonNode?   Current Status.json content
        Market        JsonNode?   Current Market.json content
        Outfitting    JsonNode?   Current Outfitting.json content
        Shipyard      JsonNode?   Current Shipyard.json content
        ShipLocker    JsonNode?   Current ShipLocker.json content
        ModulesInfo   JsonNode?   Current ModulesInfo.json content
        Session       JsonNode?   session.json — always read fresh at each access
        AppVars       IReadOnlyDictionary<string,string?>   Persistent key-value store
        EventHistory  JsonArray   Recent journal events (oldest→newest, max 500)

        ── Process scripts only ───────────────────────────────

        Result.Announcement    string?   TTS announcement text
        Result.Display         string?   Display panel text
        Result["key"]          string?   Custom field (|result.key| token)

        ── EventHistory patterns ──────────────────────────────

        // First matching event
        var e = EventHistory.FirstOrDefault(n =>
            n?["event"]?.GetValue<string>() == "FSDJump");

        // All matches
        var jumps = EventHistory
            .Where(n => n?["event"]?.GetValue<string>() == "FSDJump")
            .ToList();

        // Most recent of a type
        var last = EventHistory.LastOrDefault(n =>
            n?["event"]?.GetValue<string>() == "FSSSignalDiscovered");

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
