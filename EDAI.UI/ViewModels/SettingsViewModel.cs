using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDAI.Core.Interfaces;
using EDAI.Core.Journal;
using EDAI.Core.Logging;
using EDAI.Core.Models;
using EDAI.Core.Scripting;
using EDAI.Core.TTS;
using EDAI.UI.Services;
using Microsoft.Extensions.Logging;
using NAudio.Wave;

namespace EDAI.UI.ViewModels;

public sealed record TtsLanguageOption(string Display, string Locale);
public sealed record PresetImportBehaviorOption(string Display, PresetImportBehavior Value);
public sealed record SttEngineOption(string Display, string Value);
public sealed record TtsVoiceModeOption(string Display, TtsVoiceMode Value);
public sealed record VoicePttModeOption(string Display, VoicePttMode Value);
public sealed record GameInputWaitMultiplierOption(string Display, GameInputWaitMultiplier Value);

public sealed class AppVarViewModel : System.ComponentModel.INotifyPropertyChanged
{
    private string? _value;
    private bool _isDirty;

    public int     Id          { get; }
    public string  Key         { get; }
    public string? Description { get; }
    public bool    IsSecret    { get; }
    public bool    IsSystem    { get; }

    public string? Value
    {
        get => _value;
        set
        {
            if (_value == value) return;
            _value   = value;
            _isDirty = true;
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Value)));
        }
    }

    public bool IsDirty => _isDirty;

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public AppVarViewModel(AppVarModel model)
    {
        Id          = model.Id;
        Key         = model.Key;
        Description = model.Description;
        IsSecret    = model.IsSecret;
        IsSystem    = model.IsSystem;
        _value      = model.Value;
    }

    public AppVarModel ToModel() => new()
    {
        Id          = Id,
        Key         = Key,
        Value       = Value,
        Description = Description,
        IsSecret    = IsSecret,
        IsSystem    = IsSystem,
    };
}

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsRepository _repo;
    private readonly CompositeTtsService _tts;
    private readonly VoiceCacheService _voiceCache;
    private readonly IFileDialogService _fileDialog;
    private readonly JournalPathOptions _journalOptions;
    private readonly IScriptingService _scriptingService;
    private readonly ISessionService _sessionService;
    private readonly IVoiceInputService _voiceInput;
    private readonly IAppVarRepository _appVarRepo;
    private readonly FileLoggerProvider _fileLogger;
    private readonly ILogger<SettingsViewModel> _logger;

    private static readonly string _logPath = Path.Combine(AppContext.BaseDirectory, "EDAI.log");

    public Func<string, string, bool>? ShowConfirmation { get; set; }
    public Action? OpenThemeRequested { get; set; }
    public Action? ResetWindowsRequested { get; set; }

    private string _originalProvider = CompositeTtsService.ProviderSapi;

    // ── AI providers ────────────────────────────────────────────────────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AvailableAiModels))]
    private string _openAiApiKey = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AvailableAiModels))]
    private string _claudeApiKey = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AvailableAiModels))]
    private string _geminiApiKey = string.Empty;

    [ObservableProperty] private string _openAiModel   = "gpt-4o";
    [ObservableProperty] private string _systemPersona = SettingsModel.DefaultSystemPersona;

    public IEnumerable<AiModelItem> AvailableAiModels =>
        AiModelItem.All.Where(m =>
            (m.Provider == "OpenAI"  && !string.IsNullOrWhiteSpace(OpenAiApiKey)) ||
            (m.Provider == "Claude"  && !string.IsNullOrWhiteSpace(ClaudeApiKey)) ||
            (m.Provider == "Gemini"  && !string.IsNullOrWhiteSpace(GeminiApiKey)));

    // ── TTS engine ──────────────────────────────────────────────────────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSapiEngine))]
    [NotifyPropertyChangedFor(nameof(IsEdgeEngine))]
    private string _selectedTtsEngine = "Windows Speech (SAPI)";

    public bool IsSapiEngine => SelectedTtsEngine == "Windows Speech (SAPI)";
    public bool IsEdgeEngine => SelectedTtsEngine == "Edge Neural Voices (Online)";

    // ── SAPI voice ───────────────────────────────────────────────────────────
    [ObservableProperty] private string? _selectedTtsVoice;

    // ── Edge language ────────────────────────────────────────────────────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FilteredEdgeVoices))]
    private TtsLanguageOption? _selectedEdgeLanguage;

    // ── Edge voice ───────────────────────────────────────────────────────────
    [ObservableProperty] private EdgeVoiceInfo? _selectedEdgeVoice;

    // ── Edge rate / pitch ────────────────────────────────────────────────────
    [ObservableProperty] private double _edgeTtsRate  = 1.0;
    [ObservableProperty] private double _edgeTtsPitch = 1.0;

    // ── Global TTS settings ─────────────────────────────────────────────────
    [ObservableProperty] private bool _ttsEnabled;

    // ── Interface ───────────────────────────────────────────────────────────
    [ObservableProperty] private bool   _alwaysOnTop;
    [ObservableProperty] private bool   _showSplashScreen = true;
    [ObservableProperty] private bool   _minimizeToTray   = true;

    // ── Font ────────────────────────────────────────────────────────────────
    [ObservableProperty] private string? _selectedFontFamily;
    [ObservableProperty] private double  _fontSize = 14.0;

    // ── Journal path ─────────────────────────────────────────────────────────
    [ObservableProperty] private string _journalPath = SettingsModel.DefaultJournalPath;

    // ── Scripting permissions ────────────────────────────────────────────────
    [ObservableProperty] private bool _scriptingAllowFileSystem;
    [ObservableProperty] private bool _scriptingAllowNetwork;
    [ObservableProperty] private bool _scriptingAllowProcessExecution;
    [ObservableProperty] private bool _scriptingAllowReflection;
    [ObservableProperty] private bool _scriptingAllowGameInput;

    // ── Game input ───────────────────────────────────────────────────────────
    public IReadOnlyList<GameInputWaitMultiplierOption> GameInputWaitMultipliers { get; } =
    [
        new("Slow (1.5×)",   GameInputWaitMultiplier.Slow),
        new("Normal (1.0×)", GameInputWaitMultiplier.Normal),
        new("Fast (0.7×)",   GameInputWaitMultiplier.Fast),
    ];
    [ObservableProperty] private GameInputWaitMultiplierOption? _selectedGameInputWaitMultiplier;

    // ── History retention ────────────────────────────────────────────────────
    [ObservableProperty] private int _responseLogRetentionLimit = 500;

    // ── Preset auto-import ───────────────────────────────────────────────────
    [ObservableProperty] private bool _presetAutoImportEnabled = true;
    [ObservableProperty] private PresetImportBehaviorOption? _selectedPresetNewBehavior;
    [ObservableProperty] private PresetImportBehaviorOption? _selectedPresetUpdatedBehavior;

    // ── Notification overlay ─────────────────────────────────────────────────
    [ObservableProperty] private bool   _notificationOverlayEnabled;
    [ObservableProperty] private int    _notificationDisplayDuration = 8;
    [ObservableProperty] private int    _notificationMaxStack        = 5;
    [ObservableProperty] private double _notificationOpacity         = 0.85;

    // ── Voice input ──────────────────────────────────────────────────────────
    [ObservableProperty] private bool   _voiceInputEnabled;
    [ObservableProperty] private bool   _voiceHotkeyCtrl;
    [ObservableProperty] private bool   _voiceHotkeyAlt;
    [ObservableProperty] private bool   _voiceHotkeyShift;
    [ObservableProperty] private string _voiceHotkeyKey = string.Empty;
    [ObservableProperty] private string? _selectedVoiceMicDevice;
    [ObservableProperty] private SttEngineOption? _selectedVoiceSttEngine;
    [ObservableProperty] private string _voiceContextPrompt = SettingsModel.DefaultVoiceContextPrompt;
    [ObservableProperty] private string? _voiceModelOverride;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VoiceIsSpecificMode))]
    private TtsVoiceModeOption? _selectedVoiceTtsVoiceMode;

    [ObservableProperty] private string? _voiceTtsVoiceOverride;
    [ObservableProperty] private bool _voiceOverlayEnabled      = true;
    [ObservableProperty] private bool _voiceAudioCuesEnabled    = true;

    public ObservableCollection<VoicePttModeOption> VoicePttModes { get; } =
    [
        new("Toggle (press once to start, press again to stop)", VoicePttMode.Toggle),
        new("Hold to Talk (hold key to record, release to send)", VoicePttMode.Hold),
    ];

    [ObservableProperty] private VoicePttModeOption? _selectedVoicePttMode;
    [ObservableProperty] private int  _voiceMaxRecordingSeconds = 30;
    [ObservableProperty] private int  _voiceMinRecordingMs      = 300;
    [ObservableProperty] private bool _voiceIncludeStatus;
    [ObservableProperty] private bool _voiceIncludeNavRoute;
    [ObservableProperty] private bool _voiceIncludeMarket;
    [ObservableProperty] private bool _voiceIncludeOutfitting;
    [ObservableProperty] private bool _voiceIncludeShipyard;
    [ObservableProperty] private bool _voiceIncludeShipLocker;
    [ObservableProperty] private bool _voiceIncludeModulesInfo;
    [ObservableProperty] private string _voiceSessionKeys = string.Empty;

    public bool VoiceIsSpecificMode => SelectedVoiceTtsVoiceMode?.Value == TtsVoiceMode.Specific;

    // ── Conversation history ─────────────────────────────────────────────────
    [ObservableProperty] private int _conversationHistoryMaxTurns    = 20;
    [ObservableProperty] private int _conversationHistoryMaxAgeHours = 2;

    // ── AppVars ─────────────────────────────────────────────────────────────
    public ObservableCollection<AppVarViewModel> AppVars { get; } = [];
    [ObservableProperty] private AppVarViewModel? _selectedAppVar;
    [ObservableProperty] private string _newAppVarKey   = string.Empty;
    [ObservableProperty] private string _newAppVarValue = string.Empty;
    [ObservableProperty] private string? _newAppVarDescription;
    [ObservableProperty] private bool _newAppVarIsSecret;

    // ── Collections ─────────────────────────────────────────────────────────
    public ObservableCollection<string> TtsEngines { get; } =
        ["Windows Speech (SAPI)", "Edge Neural Voices (Online)"];

    public ObservableCollection<string> TtsVoices { get; } = [];

    public ObservableCollection<TtsLanguageOption> EdgeLanguages { get; } =
    [
        new("English (United States)", "en-US"),
        new("English (United Kingdom)", "en-GB"),
    ];

    public ObservableCollection<EdgeVoiceInfo> FilteredEdgeVoices { get; } = [];
    public ObservableCollection<string> FontFamilies { get; } = [];

    public ObservableCollection<PresetImportBehaviorOption> PresetImportBehaviors { get; } =
    [
        new("Never — don't prompt, don't import",      PresetImportBehavior.Never),
        new("Automatic — don't prompt, always import", PresetImportBehavior.Automatic),
        new("Prompt — ask for each one",               PresetImportBehavior.Prompt),
    ];

    public ObservableCollection<string> VoiceMicDevices { get; } = [];

    public ObservableCollection<SttEngineOption> VoiceSttEngineOptions { get; } =
    [
        new("Whisper (OpenAI API)", "Whisper"),
        new("SAPI (Offline)",       "SAPI"),
    ];

    public ObservableCollection<TtsVoiceModeOption> VoiceTtsVoiceModes { get; } =
    [
        new("System Default", TtsVoiceMode.SystemDefault),
        new("Random",         TtsVoiceMode.Random),
        new("Specific Voice", TtsVoiceMode.Specific),
    ];

    public event EventHandler? CloseRequested;

    public SettingsViewModel(
        ISettingsRepository repo,
        CompositeTtsService tts,
        VoiceCacheService voiceCache,
        IFileDialogService fileDialog,
        JournalPathOptions journalOptions,
        IScriptingService scriptingService,
        ISessionService sessionService,
        IVoiceInputService voiceInput,
        IAppVarRepository appVarRepo,
        FileLoggerProvider fileLogger,
        ILogger<SettingsViewModel> logger)
    {
        _repo             = repo;
        _tts              = tts;
        _voiceCache       = voiceCache;
        _fileDialog       = fileDialog;
        _journalOptions   = journalOptions;
        _scriptingService = scriptingService;
        _sessionService   = sessionService;
        _voiceInput       = voiceInput;
        _appVarRepo       = appVarRepo;
        _fileLogger       = fileLogger;
        _logger           = logger;
    }

    public async Task LoadAsync()
    {
        // Populate SAPI voices
        TtsVoices.Clear();
        foreach (var v in _tts.GetAvailableVoices())
            TtsVoices.Add(v);

        // Populate font list
        FontFamilies.Clear();
        foreach (var ff in Fonts.SystemFontFamilies.OrderBy(f => f.Source))
            FontFamilies.Add(ff.Source);

        // Populate microphone device list
        PopulateMicDevices();

        var s = await _repo.GetAsync();

        OpenAiApiKey             = s.OpenAiApiKey ?? string.Empty;
        ClaudeApiKey             = s.ClaudeApiKey ?? string.Empty;
        GeminiApiKey             = s.GeminiApiKey ?? string.Empty;
        OpenAiModel              = s.OpenAiModel;
        SystemPersona            = s.SystemPersona;
        TtsEnabled               = s.TtsEnabled;
        AlwaysOnTop              = s.AlwaysOnTop;
        ShowSplashScreen         = s.ShowSplashScreen;
        MinimizeToTray           = s.MinimizeToTray;
        SelectedFontFamily       = s.FontFamily;
        FontSize                 = s.FontSize > 0 ? s.FontSize : 14.0;
        JournalPath              = s.JournalPath;

        ScriptingAllowFileSystem       = s.ScriptingAllowFileSystem;
        ScriptingAllowNetwork          = s.ScriptingAllowNetwork;
        ScriptingAllowProcessExecution = s.ScriptingAllowProcessExecution;
        ScriptingAllowReflection       = s.ScriptingAllowReflection;
        ScriptingAllowGameInput        = s.ScriptingAllowGameInput;
        SelectedGameInputWaitMultiplier = GameInputWaitMultipliers.FirstOrDefault(o => o.Value == s.GameInputWaitMultiplier)
                                          ?? GameInputWaitMultipliers[1];

        ResponseLogRetentionLimit = s.ResponseLogRetentionLimit > 0 ? s.ResponseLogRetentionLimit : 500;

        PresetAutoImportEnabled      = s.PresetAutoImportEnabled;
        SelectedPresetNewBehavior    = PresetImportBehaviors.FirstOrDefault(o => o.Value == s.PresetNewConfigBehavior)
                                       ?? PresetImportBehaviors.Last();
        SelectedPresetUpdatedBehavior = PresetImportBehaviors.FirstOrDefault(o => o.Value == s.PresetUpdatedConfigBehavior)
                                        ?? PresetImportBehaviors.Last();

        // TTS engine
        _originalProvider   = s.TtsProvider;
        SelectedTtsEngine   = s.TtsProvider == CompositeTtsService.ProviderEdge
            ? "Edge Neural Voices (Online)"
            : "Windows Speech (SAPI)";

        SelectedTtsVoice = s.TtsVoiceName;
        EdgeTtsRate  = s.EdgeTtsRate  > 0 ? s.EdgeTtsRate  : 1.0;
        EdgeTtsPitch = s.EdgeTtsPitch > 0 ? s.EdgeTtsPitch : 1.0;

        SelectedEdgeLanguage = EdgeLanguages
            .FirstOrDefault(l => l.Locale == s.EdgeTtsLanguage)
            ?? EdgeLanguages.First();

        RefreshFilteredEdgeVoices();
        SelectedEdgeVoice = FilteredEdgeVoices
            .FirstOrDefault(v => v.ShortName == s.EdgeTtsVoice)
            ?? FilteredEdgeVoices.FirstOrDefault();

        // Notification overlay
        NotificationOverlayEnabled  = s.NotificationOverlayEnabled;
        NotificationDisplayDuration = s.NotificationDisplayDuration > 0 ? s.NotificationDisplayDuration : 8;
        NotificationMaxStack        = s.NotificationMaxStack > 0 ? s.NotificationMaxStack : 5;
        NotificationOpacity         = s.NotificationOpacity > 0 ? s.NotificationOpacity : 0.85;

        // Voice input
        VoiceInputEnabled = s.VoiceInputEnabled;
        var mods = (HotkeyModifiers)s.VoiceHotkeyModifiers;
        VoiceHotkeyCtrl  = mods.HasFlag(HotkeyModifiers.Ctrl);
        VoiceHotkeyAlt   = mods.HasFlag(HotkeyModifiers.Alt);
        VoiceHotkeyShift = mods.HasFlag(HotkeyModifiers.Shift);
        VoiceHotkeyKey   = s.VoiceHotkeyKey;

        SelectedVoiceMicDevice = string.IsNullOrWhiteSpace(s.VoiceMicrophoneDevice)
            ? "Default"
            : VoiceMicDevices.FirstOrDefault(d => d == s.VoiceMicrophoneDevice) ?? "Default";

        SelectedVoiceSttEngine = VoiceSttEngineOptions.FirstOrDefault(o => o.Value == s.VoiceSttEngine)
            ?? VoiceSttEngineOptions.First();

        VoiceContextPrompt        = string.IsNullOrWhiteSpace(s.VoiceContextPrompt)
            ? SettingsModel.DefaultVoiceContextPrompt : s.VoiceContextPrompt;
        VoiceModelOverride        = s.VoiceModelOverride;

        SelectedVoiceTtsVoiceMode = VoiceTtsVoiceModes.FirstOrDefault(o => o.Value == s.VoiceTtsVoiceMode)
            ?? VoiceTtsVoiceModes.First();
        VoiceTtsVoiceOverride     = s.VoiceTtsVoiceOverride;

        VoiceAudioCuesEnabled     = s.VoiceAudioCuesEnabled;
        VoiceMaxRecordingSeconds  = s.VoiceMaxRecordingSeconds > 0 ? s.VoiceMaxRecordingSeconds : 30;
        VoiceMinRecordingMs       = s.VoiceMinRecordingMs > 0 ? s.VoiceMinRecordingMs : 300;

        VoiceIncludeStatus     = s.VoiceIncludeStatus;
        VoiceIncludeNavRoute   = s.VoiceIncludeNavRoute;
        VoiceIncludeMarket     = s.VoiceIncludeMarket;
        VoiceIncludeOutfitting = s.VoiceIncludeOutfitting;
        VoiceIncludeShipyard   = s.VoiceIncludeShipyard;
        VoiceIncludeShipLocker = s.VoiceIncludeShipLocker;
        VoiceIncludeModulesInfo = s.VoiceIncludeModulesInfo;

        VoiceSessionKeys = s.VoiceSessionKeys.Count > 0
            ? string.Join(", ", s.VoiceSessionKeys)
            : string.Empty;

        SelectedVoicePttMode = VoicePttModes.FirstOrDefault(o => o.Value == s.VoicePttMode)
            ?? VoicePttModes.First();

        VoiceOverlayEnabled = s.VoiceOverlayEnabled;

        // Conversation history
        ConversationHistoryMaxTurns    = s.ConversationHistoryMaxTurns    > 0 ? s.ConversationHistoryMaxTurns    : 20;
        ConversationHistoryMaxAgeHours = s.ConversationHistoryMaxAgeHours > 0 ? s.ConversationHistoryMaxAgeHours : 2;

        // AppVars
        AppVars.Clear();
        var appVars = await _appVarRepo.GetAllAsync();
        foreach (var av in appVars)
            AppVars.Add(new AppVarViewModel(av));
    }

    partial void OnSelectedEdgeLanguageChanged(TtsLanguageOption? value)
        => RefreshFilteredEdgeVoices();

    partial void OnSelectedTtsEngineChanged(string value)
    {
        _tts.ActiveProvider = value == "Edge Neural Voices (Online)"
            ? CompositeTtsService.ProviderEdge
            : CompositeTtsService.ProviderSapi;

        if (IsSapiEngine)
        {
            TtsVoices.Clear();
            foreach (var v in _tts.GetAvailableVoices())
                TtsVoices.Add(v);
            SelectedTtsVoice = TtsVoices.FirstOrDefault();
        }
    }

    partial void OnSelectedEdgeVoiceChanged(EdgeVoiceInfo? value)
    {
        if (value != null && IsEdgeEngine)
            _tts.SetVoice(value.ShortName);
    }

    private void RefreshFilteredEdgeVoices()
    {
        FilteredEdgeVoices.Clear();
        var locale = SelectedEdgeLanguage?.Locale;
        if (locale == null) return;

        foreach (var v in _tts.GetEdgeVoices().Where(v => v.Locale == locale))
            FilteredEdgeVoices.Add(v);

        SelectedEdgeVoice = FilteredEdgeVoices.FirstOrDefault();
    }

    private void PopulateMicDevices()
    {
        VoiceMicDevices.Clear();
        VoiceMicDevices.Add("Default");
        try
        {
            int count = WaveIn.DeviceCount;
            for (int i = 0; i < count; i++)
            {
                var caps = WaveIn.GetCapabilities(i);
                if (!string.IsNullOrWhiteSpace(caps.ProductName))
                    VoiceMicDevices.Add(caps.ProductName);
            }
        }
        catch
        {
            // Audio subsystem unavailable; Default remains the only option
        }
    }

    [RelayCommand]
    private void OpenTheme() => OpenThemeRequested?.Invoke();

    [RelayCommand]
    private void ResetSystemPersona() => SystemPersona = SettingsModel.DefaultSystemPersona;

    [RelayCommand]
    private void ResetVoiceContextPrompt() => VoiceContextPrompt = SettingsModel.DefaultVoiceContextPrompt;

    [RelayCommand]
    private void TestVoice()
    {
        if (IsSapiEngine && !string.IsNullOrWhiteSpace(SelectedTtsVoice))
            _tts.SetVoice(SelectedTtsVoice);

        if (IsEdgeEngine && SelectedEdgeVoice != null)
            _tts.ConfigureEdge(
                SelectedEdgeVoice.ShortName,
                SelectedEdgeLanguage?.Locale ?? "en-US",
                EdgeTtsRate,
                EdgeTtsPitch);

        _tts.Enqueue("EDAI systems online, Commander.");
    }

    private async Task SaveCore()
    {
        var settings = await _repo.GetAsync();

        settings.OpenAiApiKey             = OpenAiApiKey;
        settings.ClaudeApiKey             = ClaudeApiKey;
        settings.GeminiApiKey             = GeminiApiKey;
        settings.OpenAiModel              = OpenAiModel;
        settings.SystemPersona            = SystemPersona;
        settings.TtsEnabled               = TtsEnabled;
        settings.AlwaysOnTop              = AlwaysOnTop;
        settings.ShowSplashScreen         = ShowSplashScreen;
        settings.MinimizeToTray           = MinimizeToTray;
        settings.FontFamily               = string.IsNullOrWhiteSpace(SelectedFontFamily) ? null : SelectedFontFamily;
        settings.FontSize                 = FontSize;
        settings.JournalPath              = JournalPath;

        settings.TtsProvider = IsEdgeEngine
            ? CompositeTtsService.ProviderEdge
            : CompositeTtsService.ProviderSapi;

        settings.TtsVoiceName    = SelectedTtsVoice;
        settings.EdgeTtsLanguage = SelectedEdgeLanguage?.Locale;
        settings.EdgeTtsVoice    = SelectedEdgeVoice?.ShortName;
        settings.EdgeTtsRate     = EdgeTtsRate;
        settings.EdgeTtsPitch    = EdgeTtsPitch;

        settings.ScriptingAllowFileSystem       = ScriptingAllowFileSystem;
        settings.ScriptingAllowNetwork          = ScriptingAllowNetwork;
        settings.ScriptingAllowProcessExecution = ScriptingAllowProcessExecution;
        settings.ScriptingAllowReflection       = ScriptingAllowReflection;
        settings.ScriptingAllowGameInput        = ScriptingAllowGameInput;
        settings.GameInputWaitMultiplier        = SelectedGameInputWaitMultiplier?.Value ?? GameInputWaitMultiplier.Normal;

        settings.ResponseLogRetentionLimit = ResponseLogRetentionLimit > 0 ? ResponseLogRetentionLimit : 500;

        settings.PresetAutoImportEnabled     = PresetAutoImportEnabled;
        settings.PresetNewConfigBehavior     = SelectedPresetNewBehavior?.Value     ?? PresetImportBehavior.Prompt;
        settings.PresetUpdatedConfigBehavior = SelectedPresetUpdatedBehavior?.Value ?? PresetImportBehavior.Prompt;

        // Notification overlay
        settings.NotificationOverlayEnabled  = NotificationOverlayEnabled;
        settings.NotificationDisplayDuration = NotificationDisplayDuration;
        settings.NotificationMaxStack        = NotificationMaxStack;
        settings.NotificationOpacity         = NotificationOpacity;

        // Voice input
        var mods = HotkeyModifiers.None;
        if (VoiceHotkeyCtrl)  mods |= HotkeyModifiers.Ctrl;
        if (VoiceHotkeyAlt)   mods |= HotkeyModifiers.Alt;
        if (VoiceHotkeyShift) mods |= HotkeyModifiers.Shift;
        settings.VoiceHotkeyModifiers = (int)mods;
        settings.VoiceHotkeyKey       = VoiceHotkeyKey;

        settings.VoiceInputEnabled     = VoiceInputEnabled;
        settings.VoiceSttEngine        = SelectedVoiceSttEngine?.Value ?? "Whisper";
        settings.VoiceMicrophoneDevice = SelectedVoiceMicDevice == "Default" ? null : SelectedVoiceMicDevice;
        settings.VoiceContextPrompt    = VoiceContextPrompt;
        settings.VoiceModelOverride    = string.IsNullOrWhiteSpace(VoiceModelOverride) ? null : VoiceModelOverride;
        settings.VoiceTtsVoiceMode     = SelectedVoiceTtsVoiceMode?.Value ?? TtsVoiceMode.SystemDefault;
        settings.VoiceTtsVoiceOverride = string.IsNullOrWhiteSpace(VoiceTtsVoiceOverride) ? null : VoiceTtsVoiceOverride;
        settings.VoiceAudioCuesEnabled = VoiceAudioCuesEnabled;
        settings.VoiceMaxRecordingSeconds = VoiceMaxRecordingSeconds;
        settings.VoiceMinRecordingMs      = VoiceMinRecordingMs;

        settings.VoiceIncludeStatus      = VoiceIncludeStatus;
        settings.VoiceIncludeNavRoute    = VoiceIncludeNavRoute;
        settings.VoiceIncludeMarket      = VoiceIncludeMarket;
        settings.VoiceIncludeOutfitting  = VoiceIncludeOutfitting;
        settings.VoiceIncludeShipyard    = VoiceIncludeShipyard;
        settings.VoiceIncludeShipLocker  = VoiceIncludeShipLocker;
        settings.VoiceIncludeModulesInfo = VoiceIncludeModulesInfo;

        settings.VoiceSessionKeys = VoiceSessionKeys
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        settings.VoicePttMode        = SelectedVoicePttMode?.Value ?? VoicePttMode.Toggle;
        settings.VoiceOverlayEnabled = VoiceOverlayEnabled;

        settings.ConversationHistoryMaxTurns    = ConversationHistoryMaxTurns    > 0 ? ConversationHistoryMaxTurns    : 20;
        settings.ConversationHistoryMaxAgeHours = ConversationHistoryMaxAgeHours > 0 ? ConversationHistoryMaxAgeHours : 2;

        await _repo.SaveAsync(settings);

        // Persist any edited AppVar values
        foreach (var vm in AppVars)
        {
            if (vm.IsDirty)
                await _appVarRepo.UpdateAsync(vm.ToModel());
        }

        _scriptingService.UpdatePermissions(new ScriptingPermissions
        {
            FileSystem       = ScriptingAllowFileSystem,
            Network          = ScriptingAllowNetwork,
            ProcessExecution = ScriptingAllowProcessExecution,
            Reflection       = ScriptingAllowReflection,
            GameInput        = ScriptingAllowGameInput,
            WaitMultiplier   = SelectedGameInputWaitMultiplier?.Value switch
            {
                GameInputWaitMultiplier.Slow => 1.5,
                GameInputWaitMultiplier.Fast => 0.7,
                _                           => 1.0,
            },
        });

        _originalProvider        = settings.TtsProvider;
        _tts.ActiveProvider      = settings.TtsProvider;
        _tts.IsEnabled           = TtsEnabled;

        if (IsEdgeEngine && SelectedEdgeVoice != null)
        {
            _tts.ConfigureEdge(
                SelectedEdgeVoice.ShortName,
                SelectedEdgeLanguage?.Locale ?? "en-US",
                EdgeTtsRate,
                EdgeTtsPitch);
        }
        else if (IsSapiEngine && !string.IsNullOrWhiteSpace(SelectedTtsVoice))
            _tts.SetVoice(SelectedTtsVoice);

        _journalOptions.Path = JournalPath;
        App.ApplyAppearance(settings);

        // Restart voice service so hotkey / engine changes take effect immediately
        _voiceInput.Stop();
        if (VoiceInputEnabled)
            _voiceInput.Start();
    }

    [RelayCommand]
    private async Task Save()
    {
        await SaveCore();
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private async Task Apply() => await SaveCore();

    [RelayCommand]
    private void BrowseJournalPath()
    {
        var chosen = _fileDialog.BrowseFolder("Select Elite Dangerous Journal Folder", JournalPath);
        if (chosen != null)
            JournalPath = chosen;
    }

    [RelayCommand]
    private async Task ClearVoiceCache()
    {
        var confirmed = ShowConfirmation?.Invoke(
            "This will permanently delete all cached voice audio files and database entries. Continue?",
            "Clear Voice Cache") ?? false;
        if (!confirmed) return;

        var (files, rows) = await _voiceCache.ClearCacheAsync();
        _logger.LogInformation("Voice Cache Cleared. Removed {Files} file{FS} and {Rows} database {RS}.",
            files, files == 1 ? "" : "s",
            rows,  rows  == 1 ? "entry" : "entries");
    }

    [RelayCommand]
    private void ClearSession()
    {
        var confirmed = ShowConfirmation?.Invoke(
            "This will clear all values from session.json. Scripts that read session variables will see an empty object until they write new values. Continue?",
            "Clear Session") ?? false;
        if (!confirmed) return;

        _sessionService.Clear();
        _logger.LogInformation("Session cleared.");
    }

    [RelayCommand]
    private void ClearLogFile()
    {
        var confirmed = ShowConfirmation?.Invoke(
            "This will permanently delete all content from EDAI.log. Continue?",
            "Clear Log File") ?? false;
        if (!confirmed) return;

        _fileLogger.Clear();
        _logger.LogInformation("Log file cleared.");
    }

    [RelayCommand]
    private void OpenLogFolder()
    {
        if (File.Exists(_logPath))
            Process.Start("explorer.exe", $"/select,\"{_logPath}\"");
        else
            Process.Start("explorer.exe", Path.GetDirectoryName(_logPath)!);
    }

    [RelayCommand]
    private async Task ResetWindowPositions()
    {
        var confirmed = ShowConfirmation?.Invoke(
            "This will reset all window sizes and positions to their defaults. Open windows are repositioned immediately. Continue?",
            "Reset Window Positions") ?? false;
        if (!confirmed) return;

        var settings = await _repo.GetAsync();
        settings.WindowLeft   = null;
        settings.WindowTop    = null;
        settings.WindowWidth  = 900;
        settings.WindowHeight = 600;
        settings.IsMaximized  = false;

        settings.TestWindowLeft   = null;
        settings.TestWindowTop    = null;
        settings.TestWindowWidth  = 900;
        settings.TestWindowHeight = 680;

        settings.ScriptDesignerLeft   = null;
        settings.ScriptDesignerTop    = null;
        settings.ScriptDesignerWidth  = 960;
        settings.ScriptDesignerHeight = 700;

        await _repo.SaveAsync(settings);
        ResetWindowsRequested?.Invoke();
        _logger.LogInformation("Window positions reset to defaults.");
    }

    [RelayCommand]
    private async Task AddAppVar()
    {
        var key = NewAppVarKey.Trim();
        if (string.IsNullOrEmpty(key)) return;
        if (AppVars.Any(v => string.Equals(v.Key, key, StringComparison.OrdinalIgnoreCase))) return;

        var model = new AppVarModel
        {
            Key         = key,
            Value       = NewAppVarValue,
            Description = string.IsNullOrWhiteSpace(NewAppVarDescription) ? null : NewAppVarDescription,
            IsSecret    = NewAppVarIsSecret,
            IsSystem    = false,
        };
        var saved = await _appVarRepo.AddAsync(model);
        AppVars.Add(new AppVarViewModel(saved));

        NewAppVarKey         = string.Empty;
        NewAppVarValue       = string.Empty;
        NewAppVarDescription = null;
        NewAppVarIsSecret    = false;
    }

    [RelayCommand]
    private async Task DeleteAppVar(AppVarViewModel vm)
    {
        if (vm.IsSystem) return;
        await _appVarRepo.DeleteAsync(vm.Id);
        AppVars.Remove(vm);
    }

    [RelayCommand]
    private void Cancel()
    {
        _tts.ActiveProvider = _originalProvider;
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }
}
