using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.Core.Scripting;
using EDAI.UI.Services;
using System.Linq;

namespace EDAI.UI.ViewModels;

public sealed partial class EventConfigEditViewModel : ObservableValidator
{
    private readonly IEventConfigurationRepository _repo;
    private readonly ICategoryRepository _categoryRepo;
    private readonly INavigationService _navigation;
    private readonly ITtsService _ttsService;
    private readonly ISettingsRepository _settingsRepo;
    private readonly IJournalEventService _journalEventService;

    private int _id;
    private Guid _pipelineId;

    public ObservableCollection<CategoryModel?> Categories { get; } = [];
    public ObservableCollection<AiModelItem> AvailableAiModels { get; } = [];
    public ObservableCollection<string> JournalEvents { get; } = [];

    public ObservableCollection<TtsVoiceMode> TtsVoiceModes { get; } =
    [
        TtsVoiceMode.SystemDefault,
        TtsVoiceMode.Random,
        TtsVoiceMode.Specific,
    ];

    public ObservableCollection<AnnouncementPriority> AnnouncementPriorities { get; } =
    [
        AnnouncementPriority.Low,
        AnnouncementPriority.Medium,
        AnnouncementPriority.High,
        AnnouncementPriority.Critical,
    ];

    public ObservableCollection<string> AvailableTtsVoices { get; } = [];

    // Core fields
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _title = string.Empty;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private CategoryModel? _selectedCategory;
    [ObservableProperty] private bool _isEnabled;
    [ObservableProperty] private string _prompt = string.Empty;
    [ObservableProperty] private bool _displayTitle;
    [ObservableProperty] private bool _announceTitle;
    [ObservableProperty] private bool _showOverlayNotification;

    private static readonly string DefaultTestJson = "{\n  \"event\": \"TestEvent\",\n  \"StarSystem\": \"Sol\"\n}";

    // Trigger
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsJournalTrigger))]
    [NotifyPropertyChangedFor(nameof(IsVoiceTrigger))]
    private TriggerType _triggerType = TriggerType.JournalEvent;

    [ObservableProperty] private string _triggerEvent = string.Empty;
    [ObservableProperty] private string? _voiceTriggerPatterns;
    [ObservableProperty] private VoiceTriggerPatternMode _voiceTriggerPatternMode = VoiceTriggerPatternMode.Simple;

    public ObservableCollection<TriggerType> TriggerTypes { get; } =
    [
        TriggerType.JournalEvent,
        TriggerType.Voice,
        TriggerType.Both,
    ];

    public ObservableCollection<VoiceTriggerPatternMode> VoiceTriggerPatternModes { get; } =
    [
        VoiceTriggerPatternMode.Simple,
        VoiceTriggerPatternMode.Regex,
    ];

    public bool IsJournalTrigger => TriggerType != TriggerType.Voice;
    public bool IsVoiceTrigger   => TriggerType != TriggerType.JournalEvent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTriggerConditionScript))]
    [NotifyPropertyChangedFor(nameof(TriggerConditionScriptSummary))]
    private string? _triggerConditionScript;

    // Trigger cooldown
    [ObservableProperty] private int _triggerTimeoutValue;
    [ObservableProperty] private string _triggerTimeoutUnit = "Seconds";

    public ObservableCollection<string> TriggerTimeoutUnits { get; } =
        ["Milliseconds", "Seconds", "Minutes", "Hours"];

    // Pipeline behaviour
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPromptEnabled))]
    [NotifyPropertyChangedFor(nameof(IsAiMode))]
    [NotifyPropertyChangedFor(nameof(IsScriptMode))]
    private ScriptProcessingType _processingType = ScriptProcessingType.Ai;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProcessScriptSummary))]
    [NotifyPropertyChangedFor(nameof(HasProcessScript))]
    private string? _processScript;

    [ObservableProperty] private string? _modelOverride;
    [ObservableProperty] private string _testTriggerJson = DefaultTestJson;

    // AI context options
    [ObservableProperty] private bool _aiIncludeStatus;
    [ObservableProperty] private bool _aiIncludeNavRoute;
    [ObservableProperty] private bool _aiIncludeMarket;
    [ObservableProperty] private bool _aiIncludeOutfitting;
    [ObservableProperty] private bool _aiIncludeShipyard;
    [ObservableProperty] private bool _aiIncludeShipLocker;
    [ObservableProperty] private bool _aiIncludeModulesInfo;
    [ObservableProperty] private string _sessionKeyInput = string.Empty;
    public ObservableCollection<string> AiSessionKeys { get; } = [];

    // Announcement priority
    [ObservableProperty] private AnnouncementPriority _priority = AnnouncementPriority.Low;

    // TTS overrides
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSpecificVoice))]
    private TtsVoiceMode _ttsVoiceMode = TtsVoiceMode.SystemDefault;

    [ObservableProperty] private string? _ttsVoiceOverride;
    [ObservableProperty] private int _ttsRateBase;
    [ObservableProperty] private int _ttsRateVariability;
    [ObservableProperty] private int _ttsPitchBase;
    [ObservableProperty] private int _ttsPitchVariability;

    public bool IsAiAvailable   => AvailableAiModels.Count > 0;
    public bool IsAiMode        => ProcessingType == ScriptProcessingType.Ai;
    public bool IsScriptMode    => ProcessingType == ScriptProcessingType.Script;
    public bool IsPromptEnabled => ProcessingType == ScriptProcessingType.Ai;
    public bool HasProcessScript          => !string.IsNullOrWhiteSpace(ProcessScript);
    public bool HasTriggerConditionScript => !string.IsNullOrWhiteSpace(TriggerConditionScript);
    public bool IsSpecificVoice           => TtsVoiceMode == TtsVoiceMode.Specific;

    public string ProcessScriptSummary =>
        string.IsNullOrWhiteSpace(ProcessScript) ? "No script defined" :
        ScriptCommentExtractor.ExtractLeadingComment(ProcessScript) ?? "A script with no description has been defined";

    public string TriggerConditionScriptSummary =>
        string.IsNullOrWhiteSpace(TriggerConditionScript) ? "No script defined" :
        ScriptCommentExtractor.ExtractLeadingComment(TriggerConditionScript) ?? "A script with no description has been defined";

    /// <summary>
    /// Wired by the view code-behind to open the script designer dialog.
    /// Parameters: isProcessScript, existingScript, testTriggerJson
    /// Returns: (newScript, newTestJson) or null if cancelled.
    /// </summary>
    public Func<bool, string?, string?, (string? Script, string? TestJson)?>? OpenScriptDesigner { get; set; }

    [ObservableProperty] private string? _validationError;
    public event EventHandler? CloseRequested;

    public bool IsEditMode => _id > 0;

    public EventConfigEditViewModel(
        IEventConfigurationRepository repo,
        ICategoryRepository categoryRepo,
        INavigationService navigation,
        ITtsService ttsService,
        ISettingsRepository settingsRepo,
        IJournalEventService journalEventService)
    {
        _repo               = repo;
        _categoryRepo       = categoryRepo;
        _navigation         = navigation;
        _ttsService         = ttsService;
        _settingsRepo       = settingsRepo;
        _journalEventService = journalEventService;
        ErrorsChanged += (_, _) => SaveCommand.NotifyCanExecuteChanged();

        foreach (var voice in _ttsService.GetAvailableVoices())
            AvailableTtsVoices.Add(voice);

        foreach (var ev in _journalEventService.GetEventNames())
            JournalEvents.Add(ev);
    }

    public async Task LoadAsync(int? configId = null)
    {
        Categories.Clear();
        Categories.Add(null);
        var cats = await _categoryRepo.GetAllAsync();
        foreach (var c in cats) Categories.Add(c);

        var settings = await _settingsRepo.GetAsync();
        AvailableAiModels.Clear();
        foreach (var m in AiModelItem.All.Where(m =>
            (m.Provider == "OpenAI"  && !string.IsNullOrWhiteSpace(settings.OpenAiApiKey)) ||
            (m.Provider == "Claude"  && !string.IsNullOrWhiteSpace(settings.ClaudeApiKey)) ||
            (m.Provider == "Gemini"  && !string.IsNullOrWhiteSpace(settings.GeminiApiKey))))
        {
            AvailableAiModels.Add(m);
        }
        OnPropertyChanged(nameof(IsAiAvailable));

        if (configId.HasValue && configId.Value > 0)
        {
            var model = await _repo.GetByIdAsync(configId.Value);
            if (model != null) PopulateFromModel(model);
        }
    }

    private void PopulateFromModel(EventConfigurationModel m)
    {
        _id = m.Id;
        _pipelineId = m.PipelineId;
        Title = m.Title;
        Description = m.Description ?? string.Empty;
        SelectedCategory = Categories.FirstOrDefault(c => c?.Id == m.CategoryId);
        IsEnabled = m.IsEnabled;
        TriggerType = m.TriggerType;
        TriggerEvent = m.TriggerEvent;
        VoiceTriggerPatterns = m.VoiceTriggerPatterns;
        VoiceTriggerPatternMode = m.VoiceTriggerPatternMode;
        Prompt = m.Prompt;
        DisplayTitle = m.DisplayTitle;
        AnnounceTitle = m.AnnounceTitle;
        ShowOverlayNotification = m.ShowOverlayNotification;
        ProcessingType = m.ProcessingType;
        ProcessScript = m.ProcessScript;
        TriggerConditionScript = m.TriggerConditionScript;
        ModelOverride = m.ModelOverride;
        TestTriggerJson = m.TestTriggerJson ?? DefaultTestJson;
        SetTimeoutFromMs(m.TriggerTimeoutMs);
        Priority = m.Priority;
        TtsVoiceMode = m.TtsVoiceMode;
        TtsVoiceOverride = m.TtsVoiceOverride;
        TtsRateBase = m.TtsRateBase;
        TtsRateVariability = m.TtsRateVariability;
        TtsPitchBase = m.TtsPitchBase;
        TtsPitchVariability = m.TtsPitchVariability;
        AiIncludeStatus      = m.AiIncludeStatus;
        AiIncludeNavRoute    = m.AiIncludeNavRoute;
        AiIncludeMarket      = m.AiIncludeMarket;
        AiIncludeOutfitting  = m.AiIncludeOutfitting;
        AiIncludeShipyard    = m.AiIncludeShipyard;
        AiIncludeShipLocker  = m.AiIncludeShipLocker;
        AiIncludeModulesInfo = m.AiIncludeModulesInfo;
        AiSessionKeys.Clear();
        foreach (var k in m.AiSessionKeys) AiSessionKeys.Add(k);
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
        }
    }

    [RelayCommand] private void ClearProcessScript()          => ProcessScript          = null;
    [RelayCommand] private void ClearTriggerConditionScript() => TriggerConditionScript = null;

    [RelayCommand]
    private void AddSessionKey()
    {
        var key = SessionKeyInput.Trim();
        if (string.IsNullOrEmpty(key) || AiSessionKeys.Contains(key)) return;
        AiSessionKeys.Add(key);
        SessionKeyInput = string.Empty;
    }

    [RelayCommand]
    private void RemoveSessionKey(string key) => AiSessionKeys.Remove(key);

    [RelayCommand]
    private void TestAnnounce()
    {
        switch (TtsVoiceMode)
        {
            case TtsVoiceMode.Specific when !string.IsNullOrWhiteSpace(TtsVoiceOverride):
                _ttsService.SetVoice(TtsVoiceOverride);
                break;
            case TtsVoiceMode.Random:
                var voices = _ttsService.GetAvailableVoices();
                if (voices.Count > 0)
                    _ttsService.SetVoice(voices[Random.Shared.Next(voices.Count)]);
                break;
            // TtsVoiceMode.SystemDefault: leave voice unchanged
        }

        var rateOffset  = TtsRateBase  + RandomOffset(TtsRateVariability);
        var pitchOffset = TtsPitchBase + RandomOffset(TtsPitchVariability);
        _ttsService.SetProsody(rateOffset, pitchOffset);

        _ttsService.Enqueue("EDAI systems online, Commander.");
    }

    private static int RandomOffset(int variability)
        => variability > 0 ? Random.Shared.Next(-variability, variability + 1) : 0;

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

    private async Task<bool> SaveCore()
    {
        ValidateAllProperties();
        if (HasErrors || string.IsNullOrWhiteSpace(Title))
        {
            ValidationError = "Please fix the errors above before saving.";
            return false;
        }
        ValidationError = null;

        var model = BuildModel();
        if (_id == 0)
        {
            var saved = await _repo.AddAsync(model);
            _id = saved.Id;
        }
        else
            await _repo.UpdateAsync(model);

        return true;
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        if (await SaveCore())
            CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private async Task Apply() => await SaveCore();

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
        if (ms <= 0)                       { TriggerTimeoutValue = 0;                    TriggerTimeoutUnit = "Seconds";      return; }
        if (ms % 3_600_000 == 0)           { TriggerTimeoutValue = (int)(ms / 3_600_000); TriggerTimeoutUnit = "Hours";       return; }
        if (ms % 60_000 == 0)              { TriggerTimeoutValue = (int)(ms / 60_000);    TriggerTimeoutUnit = "Minutes";     return; }
        if (ms % 1_000 == 0)               { TriggerTimeoutValue = (int)(ms / 1_000);     TriggerTimeoutUnit = "Seconds";     return; }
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
        Id                     = _id,
        PipelineId             = _pipelineId, // preserved for updates; AddAsync generates one if Guid.Empty (new config)
        LastModified           = DateTime.UtcNow,
        Title                  = Title,
        Description            = string.IsNullOrWhiteSpace(Description) ? null : Description,
        CategoryId             = SelectedCategory?.Id,
        IsEnabled              = IsEnabled,
        TriggerType            = TriggerType,
        TriggerEvent           = TriggerEvent,
        VoiceTriggerPatterns   = string.IsNullOrWhiteSpace(VoiceTriggerPatterns) ? null : VoiceTriggerPatterns,
        VoiceTriggerPatternMode = VoiceTriggerPatternMode,
        Prompt                 = Prompt,
        DisplayTitle           = DisplayTitle,
        AnnounceTitle          = AnnounceTitle,
        ShowOverlayNotification   = ShowOverlayNotification,
        ProcessingType         = ProcessingType,
        ProcessScript          = ProcessScript,
        TriggerConditionScript = TriggerConditionScript,
        ModelOverride          = string.IsNullOrWhiteSpace(ModelOverride) ? null : ModelOverride,
        TestTriggerJson        = string.IsNullOrWhiteSpace(TestTriggerJson) ? null : TestTriggerJson,
        TriggerTimeoutMs       = ComputeTimeoutMs(),
        Priority               = Priority,
        TtsVoiceMode           = TtsVoiceMode,
        TtsVoiceOverride       = IsSpecificVoice ? TtsVoiceOverride : null,
        TtsRateBase            = TtsRateBase,
        TtsRateVariability     = TtsRateVariability,
        TtsPitchBase           = TtsPitchBase,
        TtsPitchVariability    = TtsPitchVariability,
        AiIncludeStatus        = AiIncludeStatus,
        AiIncludeNavRoute      = AiIncludeNavRoute,
        AiIncludeMarket        = AiIncludeMarket,
        AiIncludeOutfitting    = AiIncludeOutfitting,
        AiIncludeShipyard      = AiIncludeShipyard,
        AiIncludeShipLocker    = AiIncludeShipLocker,
        AiIncludeModulesInfo   = AiIncludeModulesInfo,
        AiSessionKeys          = [.. AiSessionKeys],
        CreatedAt              = DateTime.UtcNow,
        UpdatedAt              = DateTime.UtcNow,
    };

    public interface INavigationCallback
    {
        void OnSaved();
        void OnCancelled();
    }
}
