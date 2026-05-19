using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.UI.Services;
using EDAI.UI.Validators;

namespace EDAI.UI.ViewModels;

public sealed partial class EventConfigEditViewModel : ObservableValidator
{
    private readonly IEventConfigurationRepository _repo;
    private readonly ICategoryRepository _categoryRepo;
    private readonly INavigationService _navigation;

    private int _id;

    public ObservableCollection<CategoryModel?> Categories { get; } = [];
    public ObservableCollection<string> OpenAiModels { get; } =
    [
        "gpt-5", "gpt-5-mini", "gpt-5-nano",
        "gpt-4o", "gpt-4o-mini", "gpt-4-turbo", "gpt-4", "gpt-3.5-turbo",
    ];

    // Core fields
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _title = string.Empty;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private CategoryModel? _selectedCategory;
    [ObservableProperty] private bool _isEnabled;
    [ObservableProperty] private string _prompt = string.Empty;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AvailableTokens))]
    [NotifyPropertyChangedFor(nameof(ResultTokenList))]
    [CustomValidation(typeof(JsonValidator), nameof(JsonValidator.ValidateSingleObject))]
    private string _expectedResultsSchema = string.Empty;
    [ObservableProperty] private bool _displayTitle;
    [ObservableProperty] private bool _announceTitle;
    [ObservableProperty] private bool _showTrayNotification;
    [ObservableProperty] private int _secondaryWaitTimeMs = 1000;

    private static readonly string DefaultTestJson = "{\n  \"event\": \"TestEvent\",\n  \"StarSystem\": \"Sol\"\n}";

    // Pipeline behaviour
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSecondaryEventsEnabled))]
    [NotifyPropertyChangedFor(nameof(IsPromptEnabled))]
    [NotifyPropertyChangedFor(nameof(IsSchemaEnabled))]
    [NotifyPropertyChangedFor(nameof(IsAiMode))]
    [NotifyPropertyChangedFor(nameof(IsScriptMode))]
    private ScriptProcessingType _processingType = ScriptProcessingType.Ai;

    // Keep SendToAi in sync with ProcessingType for backward compat
    private bool _sendToAi = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProcessScriptSummary))]
    [NotifyPropertyChangedFor(nameof(HasProcessScript))]
    private string? _processScript;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTriggerConditionScript))]
    private string? _triggerConditionScript;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDisplayConditionScript))]
    private string? _displayConditionScript;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAnnounceConditionScript))]
    private string? _announceConditionScript;

    [ObservableProperty] private string? _modelOverride;
    [ObservableProperty] private string _triggerCondition = string.Empty;
    [ObservableProperty] private string _displayCondition = string.Empty;
    [ObservableProperty] private string _announceCondition = string.Empty;
    [ObservableProperty] private string _testTriggerJson = DefaultTestJson;

    // Trigger cooldown — stored as ms in the model, presented as value + unit in the UI
    [ObservableProperty] private int    _triggerTimeoutValue;
    [ObservableProperty] private string _triggerTimeoutUnit = "Seconds";

    public ObservableCollection<string> TriggerTimeoutUnits { get; } =
        ["Milliseconds", "Seconds", "Minutes", "Hours"];

    public bool IsAiMode     => ProcessingType == ScriptProcessingType.Ai;
    public bool IsScriptMode => ProcessingType == ScriptProcessingType.Script;

    public bool IsSecondaryEventsEnabled => ProcessingType is ScriptProcessingType.Ai or ScriptProcessingType.Script;
    public bool IsPromptEnabled          => ProcessingType == ScriptProcessingType.Ai;
    public bool IsSchemaEnabled          => ProcessingType == ScriptProcessingType.Ai;

    public bool HasProcessScript           => !string.IsNullOrWhiteSpace(ProcessScript);
    public bool HasTriggerConditionScript  => !string.IsNullOrWhiteSpace(TriggerConditionScript);
    public bool HasDisplayConditionScript  => !string.IsNullOrWhiteSpace(DisplayConditionScript);
    public bool HasAnnounceConditionScript => !string.IsNullOrWhiteSpace(AnnounceConditionScript);

    public string ProcessScriptSummary => string.IsNullOrWhiteSpace(ProcessScript)
        ? "No script defined" : "Script configured";

    /// <summary>
    /// Wired by the view code-behind to open the script designer dialog.
    /// Parameters: isProcessScript, existingScript, testTriggerJson
    /// Returns: (newScript, newTestJson) or null if cancelled.
    /// </summary>
    public Func<bool, string?, string?, (string? Script, string? TestJson)?>? OpenScriptDesigner { get; set; }

    // Multi-value collections
    public ObservableCollection<string> TriggeringEvents { get; } = [];
    public ObservableCollection<string> SecondaryEvents { get; } = [];
    public ObservableCollection<string> DisplayFields { get; } = [];
    public ObservableCollection<string> AnnounceFields { get; } = [];

    // New-item inputs
    [ObservableProperty] private string _newTriggeringEvent = string.Empty;
    [ObservableProperty] private string _newSecondaryEvent = string.Empty;
    [ObservableProperty] private string _newDisplayField = string.Empty;
    [ObservableProperty] private string _newAnnounceField = string.Empty;

    [ObservableProperty] private string? _validationError;
    public event EventHandler? CloseRequested;

    public string AvailableTokens
    {
        get
        {
            const string triggerHint = "|trigger.fieldName|  (e.g. |trigger.StarSystem|, |trigger.StarPos[0]|)";
            if (string.IsNullOrWhiteSpace(ExpectedResultsSchema))
                return $"Trigger: {triggerHint}\nResult:  define schema above to see tokens";
            try
            {
                using var doc = JsonDocument.Parse(ExpectedResultsSchema);
                var resultTokens = string.Join("   ", doc.RootElement.EnumerateObject()
                    .Select(p => $"|result.{p.Name}|"));
                return $"Trigger: {triggerHint}\nResult:  {resultTokens}";
            }
            catch { return $"Trigger: {triggerHint}\nResult:  (schema JSON is invalid)"; }
        }
    }

    public IReadOnlyList<string> ResultTokenList
    {
        get
        {
            if (string.IsNullOrWhiteSpace(ExpectedResultsSchema)) return [];
            try
            {
                using var doc = JsonDocument.Parse(ExpectedResultsSchema);
                return doc.RootElement.EnumerateObject()
                    .Select(p => $"result.{p.Name}")
                    .ToList();
            }
            catch { return []; }
        }
    }

    public bool IsEditMode => _id > 0;

    public EventConfigEditViewModel(
        IEventConfigurationRepository repo,
        ICategoryRepository categoryRepo,
        INavigationService navigation)
    {
        _repo = repo;
        _categoryRepo = categoryRepo;
        _navigation = navigation;
        ErrorsChanged += (_, _) => SaveCommand.NotifyCanExecuteChanged();
    }

    public async Task LoadAsync(int? configId = null)
    {
        Categories.Clear();
        Categories.Add(null);
        var cats = await _categoryRepo.GetAllAsync();
        foreach (var c in cats) Categories.Add(c);

        if (configId.HasValue && configId.Value > 0)
        {
            var model = await _repo.GetByIdAsync(configId.Value);
            if (model != null) PopulateFromModel(model);
        }
    }

    private void PopulateFromModel(EventConfigurationModel m)
    {
        _id = m.Id;
        Title = m.Title;
        Description = m.Description ?? string.Empty;
        SelectedCategory = Categories.FirstOrDefault(c => c?.Id == m.CategoryId);
        IsEnabled = m.IsEnabled;
        Prompt = m.Prompt;
        ExpectedResultsSchema = m.ExpectedResultsSchema ?? string.Empty;
        DisplayTitle = m.DisplayTitle;
        AnnounceTitle = m.AnnounceTitle;
        ShowTrayNotification = m.ShowTrayNotification;
        SecondaryWaitTimeMs   = m.SecondaryWaitTimeMs;
        _sendToAi             = m.SendToAi;
        ProcessingType        = m.ProcessingType;
        ProcessScript         = m.ProcessScript;
        TriggerConditionScript  = m.TriggerConditionScript;
        DisplayConditionScript  = m.DisplayConditionScript;
        AnnounceConditionScript = m.AnnounceConditionScript;
        ModelOverride         = m.ModelOverride;
        TriggerCondition      = m.TriggerCondition ?? string.Empty;
        DisplayCondition      = m.DisplayCondition ?? string.Empty;
        AnnounceCondition     = m.AnnounceCondition ?? string.Empty;
        TestTriggerJson       = m.TestTriggerJson ?? DefaultTestJson;
        SetTimeoutFromMs(m.TriggerTimeoutMs);

        foreach (var e in m.TriggeringEvents) TriggeringEvents.Add(e);
        foreach (var e in m.SecondaryEvents) SecondaryEvents.Add(e);
        foreach (var f in m.DisplayFields) DisplayFields.Add(f);
        foreach (var f in m.AnnounceFields) AnnounceFields.Add(f);
    }

    // Add/Remove commands for multi-value lists
    [RelayCommand]
    private void AddTriggeringEvent()
    {
        var v = NewTriggeringEvent.Trim();
        if (!string.IsNullOrEmpty(v) && !TriggeringEvents.Contains(v)) { TriggeringEvents.Add(v); NewTriggeringEvent = string.Empty; }
    }

    [RelayCommand]
    private void AddSecondaryEvent()
    {
        var v = NewSecondaryEvent.Trim();
        if (!string.IsNullOrEmpty(v) && !SecondaryEvents.Contains(v)) { SecondaryEvents.Add(v); NewSecondaryEvent = string.Empty; }
    }

    [RelayCommand]
    private void AddDisplayField()
    {
        var v = NewDisplayField.Trim();
        if (!string.IsNullOrEmpty(v) && !DisplayFields.Contains(v)) { DisplayFields.Add(v); NewDisplayField = string.Empty; }
    }

    [RelayCommand]
    private void AddAnnounceField()
    {
        var v = NewAnnounceField.Trim();
        if (!string.IsNullOrEmpty(v) && !AnnounceFields.Contains(v)) { AnnounceFields.Add(v); NewAnnounceField = string.Empty; }
    }

    [RelayCommand]
    private void EditProcessScript()
    {
        var result = OpenScriptDesigner?.Invoke(true, ProcessScript, TestTriggerJson);
        if (result is not null)
        {
            ProcessScript = string.IsNullOrWhiteSpace(result.Value.Script) ? null : result.Value.Script;
            if (!string.IsNullOrWhiteSpace(result.Value.TestJson))
                TestTriggerJson = result.Value.TestJson;
        }
    }

    [RelayCommand]
    private void EditTriggerConditionScript()
    {
        var result = OpenScriptDesigner?.Invoke(false, TriggerConditionScript, TestTriggerJson);
        if (result is not null)
        {
            TriggerConditionScript = string.IsNullOrWhiteSpace(result.Value.Script) ? null : result.Value.Script;
            if (!string.IsNullOrWhiteSpace(result.Value.TestJson))
                TestTriggerJson = result.Value.TestJson;
            if (TriggerConditionScript is not null)
                TriggerCondition = string.Empty;
        }
    }

    [RelayCommand]
    private void EditDisplayConditionScript()
    {
        var result = OpenScriptDesigner?.Invoke(false, DisplayConditionScript, TestTriggerJson);
        if (result is not null)
        {
            DisplayConditionScript = string.IsNullOrWhiteSpace(result.Value.Script) ? null : result.Value.Script;
            if (!string.IsNullOrWhiteSpace(result.Value.TestJson))
                TestTriggerJson = result.Value.TestJson;
        }
    }

    [RelayCommand]
    private void EditAnnounceConditionScript()
    {
        var result = OpenScriptDesigner?.Invoke(false, AnnounceConditionScript, TestTriggerJson);
        if (result is not null)
        {
            AnnounceConditionScript = string.IsNullOrWhiteSpace(result.Value.Script) ? null : result.Value.Script;
            if (!string.IsNullOrWhiteSpace(result.Value.TestJson))
                TestTriggerJson = result.Value.TestJson;
        }
    }

    [RelayCommand] private void ClearProcessScript()            => ProcessScript            = null;
    [RelayCommand] private void ClearTriggerConditionScript()   => TriggerConditionScript   = null;
    [RelayCommand] private void ClearDisplayConditionScript()   => DisplayConditionScript   = null;
    [RelayCommand] private void ClearAnnounceConditionScript()  => AnnounceConditionScript  = null;

    [RelayCommand] private void RemoveTriggeringEvent(string item) => TriggeringEvents.Remove(item);
    [RelayCommand] private void RemoveSecondaryEvent(string item)  => SecondaryEvents.Remove(item);
    [RelayCommand] private void RemoveDisplayField(string item)    => DisplayFields.Remove(item);
    [RelayCommand] private void RemoveAnnounceField(string item)   => AnnounceFields.Remove(item);

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void ManageCategories() =>
        _navigation.ShowCategoryManagement(async () =>
        {
            var cats = await _categoryRepo.GetAllAsync();
            var previousId = SelectedCategory?.Id;
            Categories.Clear();
            Categories.Add(null);
            foreach (var c in cats) Categories.Add(c);
            SelectedCategory = Categories.FirstOrDefault(c => c?.Id == previousId);
        });

    private bool CanSave() => !HasErrors && !string.IsNullOrWhiteSpace(Title);

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        ValidateAllProperties();
        if (HasErrors || string.IsNullOrWhiteSpace(Title))
        {
            ValidationError = "Please fix the errors above before saving.";
            return;
        }
        ValidationError = null;

        var model = BuildModel();
        if (_id == 0)
            await _repo.AddAsync(model);
        else
            await _repo.UpdateAsync(model);

        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private async Task Delete()
    {
        if (_id > 0)
        {
            await _repo.DeleteAsync(_id);
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private void SetTimeoutFromMs(long ms)
    {
        if (ms <= 0)                       { TriggerTimeoutValue = 0;              TriggerTimeoutUnit = "Seconds";      return; }
        if (ms % 3_600_000 == 0)           { TriggerTimeoutValue = (int)(ms / 3_600_000); TriggerTimeoutUnit = "Hours";   return; }
        if (ms % 60_000 == 0)              { TriggerTimeoutValue = (int)(ms / 60_000);    TriggerTimeoutUnit = "Minutes"; return; }
        if (ms % 1_000 == 0)               { TriggerTimeoutValue = (int)(ms / 1_000);     TriggerTimeoutUnit = "Seconds"; return; }
        TriggerTimeoutValue = (int)Math.Min(ms, int.MaxValue);
        TriggerTimeoutUnit  = "Milliseconds";
    }

    private long ComputeTimeoutMs() => TriggerTimeoutUnit switch
    {
        "Hours"   => (long)TriggerTimeoutValue * 3_600_000,
        "Minutes" => (long)TriggerTimeoutValue * 60_000,
        "Seconds" => (long)TriggerTimeoutValue * 1_000,
        _         => TriggerTimeoutValue,
    };

    private EventConfigurationModel BuildModel() => new()
    {
        Id = _id,
        Title = Title,
        Description = string.IsNullOrWhiteSpace(Description) ? null : Description,
        CategoryId = SelectedCategory?.Id,
        IsEnabled = IsEnabled,
        TriggeringEvents = TriggeringEvents.ToList(),
        SecondaryEvents = SecondaryEvents.ToList(),
        SecondaryWaitTimeMs = SecondaryWaitTimeMs,
        Prompt = Prompt,
        ExpectedResultsSchema = string.IsNullOrWhiteSpace(ExpectedResultsSchema) ? null : ExpectedResultsSchema,
        DisplayTitle = DisplayTitle,
        AnnounceTitle = AnnounceTitle,
        DisplayFields = DisplayFields.ToList(),
        AnnounceFields = AnnounceFields.ToList(),
        ShowTrayNotification    = ShowTrayNotification,
        SendToAi                = ProcessingType == ScriptProcessingType.Ai,
        ProcessingType          = ProcessingType,
        ProcessScript           = ProcessScript,
        TriggerConditionScript  = TriggerConditionScript,
        DisplayConditionScript  = DisplayConditionScript,
        AnnounceConditionScript = AnnounceConditionScript,
        ModelOverride           = string.IsNullOrWhiteSpace(ModelOverride) ? null : ModelOverride,
        TriggerCondition        = string.IsNullOrWhiteSpace(TriggerCondition) ? null : TriggerCondition,
        DisplayCondition        = string.IsNullOrWhiteSpace(DisplayCondition) ? null : DisplayCondition,
        AnnounceCondition       = string.IsNullOrWhiteSpace(AnnounceCondition) ? null : AnnounceCondition,
        TestTriggerJson         = string.IsNullOrWhiteSpace(TestTriggerJson) ? null : TestTriggerJson,
        TriggerTimeoutMs        = ComputeTimeoutMs(),
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow,
    };

    // Allows the navigation service to return a value indicating save vs cancel
    public interface INavigationCallback
    {
        void OnSaved();
        void OnCancelled();
    }
}
