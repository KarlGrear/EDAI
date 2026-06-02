using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using FontFamily = System.Windows.Media.FontFamily;
using EDAI.Core.Input;
using EDAI.Core.Interfaces;
using EDAI.Core.Journal;
using EDAI.Core.Logging;
using EDAI.Core.Models;
using EDAI.Core.OpenAI;
using EDAI.Core.Pipeline;
using EDAI.Core.Scripting;
using EDAI.Core.TTS;
using EDAI.Data;
using EDAI.Data.Repositories;
using EDAI.UI.Services;
using EDAI.UI.ViewModels;
using EDAI.UI.Views;
using MaterialDesignThemes.Wpf;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EDAI.UI;

public partial class App : Application
{
    private ServiceProvider? _services;
    private TrayIconService? _tray;
    private INotificationOverlayService? _notificationOverlay;
    private IVoiceInputService? _voiceInput;
    private VoiceOverlayWindow? _voiceOverlay;
    private int? _currentSessionId;
    private CancellationTokenSource? _voicePosSaveCts;

    // Set before calling Shutdown() so MainWindow.OnClosing knows not to cancel.
    internal bool IsShuttingDown { get; private set; }

    internal void BeginShutdown()
    {
        IsShuttingDown = true;
        Shutdown();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Set before any windows open so closing splash/terms never triggers auto-shutdown.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var showSplash = TryApplyEarlyAppearance();

        SplashWindow? splash = null;
        Task splashMinimum = Task.CompletedTask;
        if (showSplash)
        {
            splash = new SplashWindow();
            CenterOnPrimaryMonitor(splash);
            splash.Show();
            splashMinimum = Task.Delay(5000);
        }

        _services = BuildServiceProvider();

        // Apply EF migrations
        var factory = _services.GetRequiredService<IDbContextFactory<EdaiDbContext>>();
        await using (var ctx = await factory.CreateDbContextAsync())
            await ctx.Database.MigrateAsync();

        // Seed default snippets on first run (no-op if table already has rows)
        var snippetRepo = _services.GetRequiredService<ICodeSnippetRepository>();
        await snippetRepo.SeedAsync();
        await snippetRepo.SeedApiSnippetsAsync();
        await snippetRepo.SeedGameInputSnippetsAsync();
        await snippetRepo.SeedEventHistorySnippetsAsync();

        // Seed system AppVar entries (SPANSH_API_KEY, EDSM_API_KEY, etc.) — no-op if already exist
        var appVarRepo = _services.GetRequiredService<IAppVarRepository>();
        await appVarRepo.SeedSystemEntriesAsync();

        // Start the global action queue (FIFO serialiser for display + TTS + logging)
        var actionQueue = _services.GetRequiredService<IActionQueue>();
        await actionQueue.StartAsync();

        // Apply saved settings
        var settingsRepo = _services.GetRequiredService<ISettingsRepository>();
        var settings = await settingsRepo.GetAsync();

        // Auto-import presets on first run (event configs + global scripts)
        if (!settings.PresetsImported)
        {
            var exportService = _services.GetRequiredService<IConfigExportService>();
            var configRepo = _services.GetRequiredService<IEventConfigurationRepository>();
            var categoryRepo = _services.GetRequiredService<ICategoryRepository>();
            await ImportPresetsAsync(exportService, configRepo, categoryRepo);

            var globalExportService   = _services.GetRequiredService<IGlobalScriptExportService>();
            var globalScriptRepoBootstrap = _services.GetRequiredService<IGlobalScriptRepository>();
            await ImportGlobalScriptPresetsAsync(globalExportService, globalScriptRepoBootstrap);

            settings.PresetsImported = true;
            await settingsRepo.SaveAsync(settings);
        }

        // First-run terms acceptance — show before the main window appears.
        if (!settings.TermsAccepted)
        {
            await splashMinimum;
            splash?.Close();
            splash = null;

            var termsWindow = _services.GetRequiredService<TermsWindow>();
            App.ApplyFontToWindow(termsWindow);
            CenterOnPrimaryMonitor(termsWindow);
            termsWindow.ShowDialog();

            if (!termsWindow.Accepted)
            {
                BeginShutdown();
                return;
            }

            settings.TermsAccepted   = true;
            settings.TermsAcceptedAt = DateTime.UtcNow;
            await settingsRepo.SaveAsync(settings);
        }

        // Resolve journal path before starting the watcher.
        var journalPathOptions = _services.GetRequiredService<JournalPathOptions>();
        journalPathOptions.Path = settings.JournalPath;

        ApplyAppearance(settings);

        var scriptingService = _services.GetRequiredService<IScriptingService>();
        scriptingService.UpdatePermissions(new ScriptingPermissions
        {
            FileSystem       = settings.ScriptingAllowFileSystem,
            Network          = settings.ScriptingAllowNetwork,
            ProcessExecution = settings.ScriptingAllowProcessExecution,
            Reflection       = settings.ScriptingAllowReflection,
            GameInput        = settings.ScriptingAllowGameInput,
            WaitMultiplier   = settings.GameInputWaitMultiplier switch
            {
                GameInputWaitMultiplier.Slow => 1.5,
                GameInputWaitMultiplier.Fast => 0.7,
                _                           => 1.0,
            },
        });
        var globalScriptRepo = _services.GetRequiredService<IGlobalScriptRepository>();
        scriptingService.UpdateGlobalScripts(await globalScriptRepo.GetEnabledAsync());

        var composite = _services.GetRequiredService<CompositeTtsService>();
        composite.ActiveProvider = settings.TtsProvider;
        composite.IsEnabled      = settings.TtsEnabled;

        // Load Edge voices in background so startup isn't blocked by the network call.
        _ = composite.LoadEdgeVoicesAsync();

        // Apply saved voice / rate / pitch for the active engine.
        if (composite.ActiveProvider == CompositeTtsService.ProviderEdge)
        {
            composite.ConfigureEdge(
                settings.EdgeTtsVoice    ?? "en-US-AvaNeural",
                settings.EdgeTtsLanguage ?? "en-US",
                settings.EdgeTtsRate,
                settings.EdgeTtsPitch);

            // Pre-warm the WebSocket connection pool in the background so the first
            // TTS request doesn't pay the handshake cost.
            _ = composite.PreWarmEdgeAsync();
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(settings.TtsVoiceName))
                composite.SetVoice(settings.TtsVoiceName);
        }

        // Start tray icon
        _tray = new TrayIconService();
        _tray.Show();

        // Initialize notification overlay window (hidden until first notification arrives)
        _notificationOverlay = _services.GetRequiredService<INotificationOverlayService>();
        _notificationOverlay.Initialize();

        // Initialize voice overlay + voice input service
        var voiceVm = _services.GetRequiredService<VoiceOverlayViewModel>();
        voiceVm.OverlayOpacity = settings.VoiceOverlayOpacity;
        voiceVm.OverlayScale   = settings.VoiceOverlayScale;
        _voiceOverlay = new VoiceOverlayWindow(voiceVm);
        PositionVoiceOverlay(_voiceOverlay, settings);
        _voiceOverlay.PositionChanged = (left, top) =>
        {
            _voicePosSaveCts?.Cancel();
            _voicePosSaveCts = new CancellationTokenSource();
            var cts = _voicePosSaveCts;
            _ = Task.Delay(400, cts.Token).ContinueWith(async t =>
            {
                if (!t.IsCanceled)
                    await SaveVoicePositionAsync(settingsRepo, left, top);
            }, TaskScheduler.Default);
        };

        _voiceInput = _services.GetRequiredService<IVoiceInputService>();
        _voiceInput.StateChanged += (_, e) =>
        {
            _ = Task.Run(async () =>
            {
                var s = await settingsRepo.GetAsync();
                var overlayState = s.VoiceOverlayEnabled
                    ? (VoiceOverlayState)(int)e.State
                    : VoiceOverlayState.Idle;
                voiceVm.SetState(overlayState);
            });
        };

        if (settings.VoiceInputEnabled)
            _voiceInput.Start();

        // Wire overlay notifications from OutputDispatcher
        var dispatcher = _services.GetRequiredService<IOutputDispatcher>();
        dispatcher.ResponseReceived += OnResponseReceived;

        // Wire journal → pipeline
        var watcher = _services.GetRequiredService<IJournalWatcher>();
        var parser = _services.GetRequiredService<IJournalParser>();
        var orchestrator = _services.GetRequiredService<IPipelineOrchestrator>();
        var mainVm = _services.GetRequiredService<MainWindowViewModel>();

        var sessionRepo = _services.GetRequiredService<ISessionHistoryRepository>();

        orchestrator.EventReceived += (_, e) => mainVm.NotifyJournalEvent(e.EventType);

        watcher.JournalLineReceived += async (_, args) =>
        {
            var parsed = parser.TryParse(args.Line.RawJson);
            if (parsed != null)
            {
                if (parsed.EventType == "LoadGame")
                    await HandleLoadGameAsync(parsed.RawJson, watcher, sessionRepo);

                await orchestrator.ProcessAsync(parsed);
            }
        };

        await watcher.StartAsync();

        var mainWindow = _services.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;

        // Size — use saved values or sensible defaults so centering is accurate.
        double winW = settings.WindowWidth  > 0 ? settings.WindowWidth  : 900;
        double winH = settings.WindowHeight > 0 ? settings.WindowHeight : 600;
        mainWindow.Width  = winW;
        mainWindow.Height = winH;

        // Start centered on the primary monitor; override with saved position if it is
        // still within the current virtual desktop bounds (guard against saved positions
        // from a monitor that is no longer connected).
        CenterOnPrimaryMonitor(mainWindow);
        if (settings.WindowLeft.HasValue && settings.WindowTop.HasValue)
        {
            double left = settings.WindowLeft.Value;
            double top  = settings.WindowTop.Value;
            double vLeft   = SystemParameters.VirtualScreenLeft;
            double vTop    = SystemParameters.VirtualScreenTop;
            double vRight  = vLeft + SystemParameters.VirtualScreenWidth;
            double vBottom = vTop  + SystemParameters.VirtualScreenHeight;

            // Require at least a 100×50 strip of the window to be on-screen.
            // Compute the actual pixel overlap between the window rect and the virtual desktop.
            double xVisible = Math.Min(left + winW, vRight)  - Math.Max(left, vLeft);
            double yVisible = Math.Min(top  + winH, vBottom) - Math.Max(top,  vTop);
            bool onScreen = xVisible >= 100 && yVisible >= 50;

            if (onScreen)
            {
                mainWindow.Left = left;
                mainWindow.Top  = top;
            }
        }

        mainWindow.Topmost = settings.AlwaysOnTop;

        // Splash closes first, then main window appears.
        await splashMinimum;
        splash?.Close();

        ApplyFontToWindow(mainWindow);
        mainWindow.Show();

        // Maximize AFTER Show so the window has an HWND and monitor association;
        // setting WindowState before Show always maximizes to the primary monitor.
        if (settings.IsMaximized) mainWindow.WindowState = WindowState.Maximized;
    }

    private void OnResponseReceived(object? sender, AiResponseReceivedEventArgs e)
    {
        if (!e.ShowOverlayNotification) return;
        if (_notificationOverlay == null) return;

        var body = e.DisplayedOutput ?? e.AnnouncedOutput;
        _notificationOverlay.Show(e.ConfigTitle, body, e.Priority);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_services != null)
        {
            // Stop watching first — no new events will enter the pipeline.
            var watcher = _services.GetService<IJournalWatcher>();
            if (watcher != null) await watcher.StopAsync();

            // Drain the action queue so any in-flight display/TTS/log work finishes
            // before we tear down dependencies (DB, TTS synth, session).
            var actionQueue = _services.GetService<IActionQueue>();
            if (actionQueue != null) await actionQueue.StopAsync();

            if (_currentSessionId.HasValue)
            {
                var sessionRepo = _services.GetService<ISessionHistoryRepository>();
                if (sessionRepo != null)
                    await sessionRepo.EndSessionAsync(_currentSessionId.Value);
            }

            _voiceInput?.Stop();
            _tray?.Dispose();
            await _services.DisposeAsync();
        }
        base.OnExit(e);
    }

    private static async Task SaveVoicePositionAsync(ISettingsRepository repo, double left, double top)
    {
        var s = await repo.GetAsync();
        s.VoiceOverlayLeft = left;
        s.VoiceOverlayTop  = top;
        await repo.SaveAsync(s);
    }

    private static void PositionVoiceOverlay(VoiceOverlayWindow window, SettingsModel settings)
    {
        double left, top;

        if (settings.VoiceOverlayLeft.HasValue && settings.VoiceOverlayTop.HasValue)
        {
            left = settings.VoiceOverlayLeft.Value;
            top  = settings.VoiceOverlayTop.Value;
        }
        else
        {
            // Default: top-right corner of primary screen
            const double margin = 20;
            left = SystemParameters.WorkArea.Right  - 200 - margin;
            top  = SystemParameters.WorkArea.Top    + margin;
        }

        window.SetPosition(left, top);
    }

    private async Task HandleLoadGameAsync(
        string rawJson, IJournalWatcher watcher, ISessionHistoryRepository sessionRepo)
    {
        // Close any previously open session from a prior run.
        if (_currentSessionId.HasValue)
            await sessionRepo.EndSessionAsync(_currentSessionId.Value);

        string commanderName = "Unknown";
        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            if (doc.RootElement.TryGetProperty("Commander", out var prop))
                commanderName = prop.GetString() ?? commanderName;
        }
        catch { }

        var session = await sessionRepo.StartSessionAsync(
            commanderName, watcher.CurrentJournalFileName ?? string.Empty);
        _currentSessionId = session.Id;
    }

    private static ServiceProvider BuildServiceProvider()
    {
        var sc = new ServiceCollection();

        var logPath = Path.Combine(AppContext.BaseDirectory, "EDAI.log");
        var fileLoggerProvider = new FileLoggerProvider(logPath);
        sc.AddSingleton(fileLoggerProvider);
        sc.AddLogging(b =>
        {
            b.AddProvider(fileLoggerProvider);
            b.SetMinimumLevel(LogLevel.Information);
        });

        var dbPath = Path.Combine(AppContext.BaseDirectory, "EDAI.db");
        sc.AddDbContextFactory<EdaiDbContext>(opt =>
            opt.UseSqlite($"Data Source={dbPath}")
               .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));

        // Repositories
        sc.AddSingleton<ISettingsRepository, SettingsRepository>();
        sc.AddSingleton<ICategoryRepository, CategoryRepository>();
        sc.AddSingleton<IEventConfigurationRepository, EventConfigurationRepository>();
        sc.AddSingleton<ISessionHistoryRepository, SessionHistoryRepository>();
        sc.AddSingleton<IResponseLogRepository, ResponseLogRepository>();
        sc.AddSingleton<IVoiceCacheRepository, VoiceCacheRepository>();
        sc.AddSingleton<ICodeSnippetRepository, CodeSnippetRepository>();
        sc.AddSingleton<IGlobalScriptRepository, GlobalScriptRepository>();
        sc.AddSingleton<IConversationHistoryRepository, ConversationHistoryRepository>();
        sc.AddSingleton<IAppVarRepository, AppVarRepository>();

        // Core services
        sc.AddSingleton<IJournalEventService>(sp => new JournalEventService(
            Path.Combine(AppContext.BaseDirectory, "Data"),
            sp.GetRequiredService<ILogger<JournalEventService>>()));
        sc.AddSingleton<IErrorService, ErrorService>();
        sc.AddSingleton<JournalPathOptions>();
        sc.AddSingleton<IJournalParser, JournalParser>();
        sc.AddSingleton<IJournalWatcher, JournalWatcher>();
        sc.AddSingleton<JournalAuxFileReader>();
        sc.AddSingleton<ISessionService, SessionService>();
        sc.AddSingleton<IJournalAuxFileReader>(sp =>
            new CompositeAuxReader(
                sp.GetRequiredService<JournalAuxFileReader>(),
                sp.GetRequiredService<ISessionService>()));
        sc.AddSingleton<ITriggerMatcher, TriggerMatcher>();
        sc.AddSingleton<IVoiceTriggerMatcher, VoiceTriggerMatcher>();
        sc.AddSingleton<IJournalEventBus, JournalEventBus>();
        sc.AddSingleton<IJournalEventStore, JournalEventStore>();
        sc.AddSingleton<IBindsReader, BindsParser>();
        sc.AddSingleton<IClipboardService, ClipboardService>();
        sc.AddSingleton<IPromptBuilder, PromptBuilder>();
        sc.AddSingleton<IOpenAIService, OpenAIService>();
        sc.AddSingleton<IClaudeService, ClaudeService>();
        sc.AddSingleton<IGeminiService, GeminiService>();
        sc.AddSingleton<IResponseParser, ResponseParser>();
        sc.AddSingleton<TtsService>();
        sc.AddSingleton<EdgeTtsService>();
        sc.AddSingleton<VoiceCacheService>(sp =>
        {
            var cacheDir = Path.Combine(AppContext.BaseDirectory, "voice_cache");
            return new VoiceCacheService(
                sp.GetRequiredService<IVoiceCacheRepository>(),
                cacheDir,
                sp.GetRequiredService<ILogger<VoiceCacheService>>());
        });
        sc.AddSingleton<CompositeTtsService>();
        sc.AddSingleton<ITtsService>(sp => sp.GetRequiredService<CompositeTtsService>());
        sc.AddSingleton<IActionQueue, ActionQueue>();
        sc.AddSingleton<IOutputDispatcher, OutputDispatcher>();
        sc.AddSingleton<IPipelineOrchestrator, PipelineOrchestrator>();
        sc.AddSingleton<IConfigExportService, ConfigExportService>();
        sc.AddSingleton<IGlobalScriptExportService, GlobalScriptExportService>();
        sc.AddSingleton<IScriptingService, ScriptingService>();
        sc.AddSingleton<IPresetImportService>(sp => new PresetImportService(
            sp.GetRequiredService<IConfigExportService>(),
            sp.GetRequiredService<IEventConfigurationRepository>(),
            sp.GetRequiredService<ICategoryRepository>(),
            Path.Combine(AppContext.BaseDirectory, "Presets")));
        sc.AddSingleton<IGlobalScriptPresetService>(sp => new GlobalScriptPresetService(
            sp.GetRequiredService<IGlobalScriptExportService>(),
            sp.GetRequiredService<IGlobalScriptRepository>(),
            Path.Combine(AppContext.BaseDirectory, "Presets", "globals")));

        // Overlay services
        sc.AddSingleton<INotificationOverlayService, NotificationOverlayService>();
        sc.AddSingleton<VoiceOverlayViewModel>();

        // Snippet library
        sc.AddSingleton<ISnippetLibraryEvents, SnippetLibraryEvents>();
        sc.AddSingleton<SnippetBrowserViewModel>();
        sc.AddSingleton<SnippetBrowserWindow>();
        sc.AddSingleton<SnippetManagerViewModel>();
        sc.AddSingleton<SnippetManagerWindow>();

        // Voice input services
        sc.AddSingleton<IGlobalHotkeyService, GlobalHotkeyService>();
        sc.AddSingleton<WhisperSpeechEngine>();
        sc.AddSingleton<SapiSpeechEngine>();
        sc.AddSingleton<IVoiceInputService>(sp => new VoiceInputService(
            sp.GetRequiredService<IGlobalHotkeyService>(),
            sp.GetRequiredService<WhisperSpeechEngine>(),
            sp.GetRequiredService<SapiSpeechEngine>(),
            sp.GetRequiredService<IPipelineOrchestrator>(),
            sp.GetRequiredService<IVoiceTriggerMatcher>(),
            sp.GetRequiredService<IConversationHistoryRepository>(),
            sp.GetRequiredService<ISettingsRepository>(),
            sp.GetRequiredService<ITtsService>(),
            sp.GetRequiredService<ILogger<VoiceInputService>>()));

        // UI — navigation, ViewModels, Windows
        sc.AddSingleton<INavigationService, NavigationService>();
        sc.AddSingleton<IFileDialogService, FileDialogService>();
        sc.AddSingleton<IDialogService, DialogService>();
        sc.AddSingleton<IHelpService, HelpService>();
        sc.AddSingleton<MainWindowViewModel>();
        sc.AddSingleton<MainWindow>();

        sc.AddTransient<SettingsViewModel>();
        sc.AddTransient<SettingsWindow>();
        sc.AddTransient<CategoryManagementViewModel>();
        sc.AddTransient<CategoryManagementWindow>();
        sc.AddTransient<EventConfigEditViewModel>();
        sc.AddTransient<EventConfigEditWindow>();
        sc.AddTransient<ScriptDesignerViewModel>();
        sc.AddTransient<ScriptDesignerWindow>();
        sc.AddTransient<EventConfigSelectionViewModel>();
        sc.AddTransient<EventConfigSelectionWindow>();
        sc.AddTransient<TestViewModel>();
        sc.AddTransient<TestWindow>();
        sc.AddTransient<ThemeViewModel>();
        sc.AddTransient<ThemeWindow>();
        sc.AddTransient<AboutWindow>();
        sc.AddTransient<TermsWindow>();
        sc.AddTransient<HistoryViewModel>();
        sc.AddTransient<HistoryWindow>();

        return sc.BuildServiceProvider();
    }

    private static void CenterOnPrimaryMonitor(Window w)
    {
        w.WindowStartupLocation = WindowStartupLocation.Manual;
        w.Left = (SystemParameters.PrimaryScreenWidth  - w.Width)  / 2;
        w.Top  = (SystemParameters.PrimaryScreenHeight - w.Height) / 2;
    }

    // Synchronous — must not yield before the splash window is shown so that no WPF
    // frame is ever rendered with the App.xaml orange defaults.
    // Raw SQL targets only stable columns so that missing pending-migration columns
    // don't prevent appearance loading.
    private static bool TryApplyEarlyAppearance()
    {
        var dbPath = Path.Combine(AppContext.BaseDirectory, "EDAI.db");
        if (!File.Exists(dbPath)) return true;
        try
        {
            var options = new DbContextOptionsBuilder<EdaiDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;
            using var ctx = new EdaiDbContext(options);
            ctx.Database.OpenConnection();
            var conn = ctx.Database.GetDbConnection();

            using var cmd = conn.CreateCommand();
            cmd.CommandText =
                "SELECT Theme, PrimaryColor, CustomBackgroundColor, " +
                "CustomForegroundColor, FontFamily, FontSize " +
                "FROM Settings LIMIT 1";
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return true;

            ApplyAppearance(new SettingsModel
            {
                Theme                 = reader.IsDBNull(0) ? "Dark"    : reader.GetString(0),
                PrimaryColor          = reader.IsDBNull(1) ? "#FF6D00" : reader.GetString(1),
                CustomBackgroundColor = reader.IsDBNull(2) ? null       : reader.GetString(2),
                CustomForegroundColor = reader.IsDBNull(3) ? null       : reader.GetString(3),
                FontFamily            = reader.IsDBNull(4) ? null       : reader.GetString(4),
                FontSize              = reader.IsDBNull(5) ? 14.0       : reader.GetDouble(5),
            });

            // ShowSplashScreen was added later — query separately; fall back to true if absent.
            try
            {
                using var splashCmd = conn.CreateCommand();
                splashCmd.CommandText = "SELECT ShowSplashScreen FROM Settings LIMIT 1";
                var result = splashCmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                    return Convert.ToInt32(result) != 0;
            }
            catch { }

            return true;
        }
        catch { return true; }
    }

    // Cached for font application to new windows opened after settings are saved.
    private static string? _currentFontFamily;
    private static double _currentFontSize = 14.0;

    internal static void ApplyAppearance(SettingsModel settings)
    {
        // ── Base theme + primary color ───────────────────────────────────────
        var paletteHelper = new PaletteHelper();
        var theme = paletteHelper.GetTheme();
        theme.SetBaseTheme(string.Equals(settings.Theme, "Light", StringComparison.OrdinalIgnoreCase)
            ? BaseTheme.Light
            : BaseTheme.Dark);
        var primaryColor = ParseColor(settings.PrimaryColor, Color.FromRgb(0xFF, 0x6D, 0x00));
        theme.SetPrimaryColor(primaryColor);
        paletteHelper.SetTheme(theme);

        // ── Custom background / foreground overrides ─────────────────────────
        var resources = Current.Resources;

        if (!string.IsNullOrEmpty(settings.CustomBackgroundColor))
            resources["MaterialDesign.Brush.Background"] =
                new SolidColorBrush(ParseColor(settings.CustomBackgroundColor, Color.FromRgb(18, 18, 18)));
        else
            resources.Remove("MaterialDesign.Brush.Background");

        if (!string.IsNullOrEmpty(settings.CustomForegroundColor))
        {
            var brush = new SolidColorBrush(ParseColor(settings.CustomForegroundColor, Colors.White));
            resources["MaterialDesign.Brush.Foreground"] = brush;
            resources["MaterialDesign.Brush.Body"]       = brush;
        }
        else
        {
            resources.Remove("MaterialDesign.Brush.Foreground");
            resources.Remove("MaterialDesign.Brush.Body");
        }

        // ── Toolbar / button custom colors ───────────────────────────────────
        // ToolbarBackground: custom color, or fall back to the primary accent color
        resources["EDAI.Brush.ToolbarBackground"] = !string.IsNullOrEmpty(settings.ToolbarBackground)
            ? new SolidColorBrush(ParseColor(settings.ToolbarBackground, primaryColor))
            : new SolidColorBrush(primaryColor);

        // ToolbarForeground: custom color, or fall back to whatever MD computed for primary
        var autoToolbarFg = resources["MaterialDesign.Brush.Primary.Foreground"] as System.Windows.Media.Brush
                            ?? new SolidColorBrush(Colors.White);
        resources["EDAI.Brush.ToolbarForeground"] = !string.IsNullOrEmpty(settings.ToolbarForeground)
            ? new SolidColorBrush(ParseColor(settings.ToolbarForeground, Colors.White))
            : autoToolbarFg;

        // ButtonBackground: custom color or fall back to primary accent (same as MDIX default)
        resources["EDAI.Brush.ButtonBackground"] = !string.IsNullOrEmpty(settings.ButtonBackground)
            ? new SolidColorBrush(ParseColor(settings.ButtonBackground, primaryColor))
            : new SolidColorBrush(primaryColor);

        // ButtonForeground: custom color or fall back to the auto-computed foreground for
        // the primary color (the accessible text color MDIX uses on primary-background buttons)
        var autoButtonFg = resources["MaterialDesign.Brush.Primary.Foreground"] as System.Windows.Media.Brush
                           ?? new SolidColorBrush(Colors.White);
        resources["EDAI.Brush.ButtonForeground"] = !string.IsNullOrEmpty(settings.ButtonForeground)
            ? new SolidColorBrush(ParseColor(settings.ButtonForeground, Colors.White))
            : autoButtonFg;

        // ControlBackground: overrides the card/surface background used by form controls
        if (!string.IsNullOrEmpty(settings.ControlBackground))
        {
            var brush = new SolidColorBrush(ParseColor(settings.ControlBackground, Color.FromRgb(30, 30, 30)));
            resources["EDAI.Brush.ControlBackground"] = brush;
            resources["MaterialDesign.Brush.Card.Background"] = brush;
        }
        else
        {
            resources.Remove("EDAI.Brush.ControlBackground");
            resources.Remove("MaterialDesign.Brush.Card.Background");
        }

        // ── Control Border (TextBox / ComboBox / CheckBox outline at rest) ─────
        // When no custom color: fall back to MDIX's current inactive-border colour so
        // the override brush stays visually neutral until the user picks a value.
        var mdixBorderFallback = GetMdixBrushColor(resources, "MaterialDesign.Brush.TextBox.OutlineInactiveBorder",
                                                    Color.FromRgb(97, 97, 97));
        var controlBorderColor = !string.IsNullOrEmpty(settings.ControlBorderColor)
            ? ParseColor(settings.ControlBorderColor, mdixBorderFallback)
            : mdixBorderFallback;
        resources["EDAI.Brush.ControlBorder"] = new SolidColorBrush(controlBorderColor);

        // ── Control Hover (TextBox / ComboBox border on mouse-over) ─────────
        var mdixHoverFallback = GetMdixBrushColor(resources, "MaterialDesign.Brush.TextBox.HoverBorder",
                                                   Color.FromRgb(144, 144, 144));
        var controlHoverColor = !string.IsNullOrEmpty(settings.ControlHoverBackground)
            ? ParseColor(settings.ControlHoverBackground, mdixHoverFallback)
            : mdixHoverFallback;
        resources["EDAI.Brush.ControlHover"] = new SolidColorBrush(controlHoverColor);

        // ── Font ─────────────────────────────────────────────────────────────
        _currentFontFamily = string.IsNullOrWhiteSpace(settings.FontFamily) ? null : settings.FontFamily;
        _currentFontSize   = settings.FontSize > 0 ? settings.FontSize : 14.0;

        foreach (Window w in Current.Windows)
            ApplyFontToWindow(w);

        // ── Notification overlay brushes ─────────────────────────────────────
        // Background uses the custom color if set; otherwise falls back to a semi-transparent dark panel.
        resources["EDAI.Brush.NotificationBackground"] = !string.IsNullOrEmpty(settings.NotificationBackground)
            ? new SolidColorBrush(ParseColor(settings.NotificationBackground, Color.FromArgb(0xCC, 0x1E, 0x1E, 0x1E)))
            : new SolidColorBrush(Color.FromArgb(0xCC, 0x1E, 0x1E, 0x1E));

        resources["EDAI.Brush.NotificationTitle"] = !string.IsNullOrEmpty(settings.NotificationTitleColor)
            ? new SolidColorBrush(ParseColor(settings.NotificationTitleColor, Colors.White))
            : new SolidColorBrush(Colors.White);

        resources["EDAI.Brush.NotificationBody"] = !string.IsNullOrEmpty(settings.NotificationBodyColor)
            ? new SolidColorBrush(ParseColor(settings.NotificationBodyColor, Color.FromRgb(0xDD, 0xDD, 0xDD)))
            : new SolidColorBrush(Color.FromRgb(0xDD, 0xDD, 0xDD));

        resources["EDAI.Brush.NotificationBorder"] = !string.IsNullOrEmpty(settings.NotificationBorderColor)
            ? new SolidColorBrush(ParseColor(settings.NotificationBorderColor, Color.FromRgb(0x44, 0x44, 0x44)))
            : new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x44));

        resources["EDAI.Brush.NotificationAccentLow"] = !string.IsNullOrEmpty(settings.NotificationAccentLow)
            ? new SolidColorBrush(ParseColor(settings.NotificationAccentLow, Color.FromRgb(0x4C, 0xAF, 0x50)))
            : new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50));

        resources["EDAI.Brush.NotificationAccentMedium"] = !string.IsNullOrEmpty(settings.NotificationAccentMedium)
            ? new SolidColorBrush(ParseColor(settings.NotificationAccentMedium, Color.FromRgb(0x21, 0x96, 0xF3)))
            : new SolidColorBrush(Color.FromRgb(0x21, 0x96, 0xF3));

        resources["EDAI.Brush.NotificationAccentHigh"] = !string.IsNullOrEmpty(settings.NotificationAccentHigh)
            ? new SolidColorBrush(ParseColor(settings.NotificationAccentHigh, Color.FromRgb(0xFF, 0x98, 0x00)))
            : new SolidColorBrush(Color.FromRgb(0xFF, 0x98, 0x00));

        resources["EDAI.Brush.NotificationAccentCritical"] = !string.IsNullOrEmpty(settings.NotificationAccentCritical)
            ? new SolidColorBrush(ParseColor(settings.NotificationAccentCritical, Color.FromRgb(0xF4, 0x43, 0x36)))
            : new SolidColorBrush(Color.FromRgb(0xF4, 0x43, 0x36));

        // ── Voice overlay brushes ─────────────────────────────────────────────
        resources["EDAI.Brush.VoiceOverlayListening"] = !string.IsNullOrEmpty(settings.VoiceOverlayListeningColor)
            ? new SolidColorBrush(ParseColor(settings.VoiceOverlayListeningColor, Color.FromRgb(0xF4, 0x43, 0x36)))
            : new SolidColorBrush(Color.FromRgb(0xF4, 0x43, 0x36));

        resources["EDAI.Brush.VoiceOverlayProcessing"] = !string.IsNullOrEmpty(settings.VoiceOverlayProcessingColor)
            ? new SolidColorBrush(ParseColor(settings.VoiceOverlayProcessingColor, primaryColor))
            : new SolidColorBrush(primaryColor);

        // ── Script editor syntax colors ───────────────────────────────────────
        EDAI.UI.Services.ScriptEditorHighlighting.Apply(settings);
    }

    // Called by NavigationService when opening any new window.
    internal static void ApplyFontToWindow(Window w)
    {
        if (_currentFontFamily != null)
            TextElement.SetFontFamily(w, new FontFamily(_currentFontFamily));
        else
            w.ClearValue(TextElement.FontFamilyProperty);
        TextElement.SetFontSize(w, _currentFontSize);
    }

    // Looks up a brush colour from MDIX's merged ResourceDictionaries, ignoring
    // any override we may have placed directly in Application.Resources.
    private static Color GetMdixBrushColor(ResourceDictionary resources, string key, Color fallback)
    {
        foreach (ResourceDictionary rd in resources.MergedDictionaries)
        {
            if (rd[key] is SolidColorBrush b) return b.Color;
        }
        return fallback;
    }

    private static Color ParseColor(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        try { return (Color)ColorConverter.ConvertFromString(hex)!; }
        catch { return fallback; }
    }

    private async Task ImportPresetsAsync(
        IConfigExportService exportService,
        IEventConfigurationRepository configRepo,
        ICategoryRepository categoryRepo)
    {
        var presetsDir = Path.Combine(AppContext.BaseDirectory, "Presets");
        if (!Directory.Exists(presetsDir)) return;

        foreach (var file in Directory.GetFiles(presetsDir, "*.edai.json"))
        {
            try
            {
                var json = await File.ReadAllTextAsync(file);
                var (valid, error, payload) = exportService.Deserialize(json);
                if (!valid || payload is null) continue;

                var categories = await categoryRepo.GetAllAsync();
                var category = categories.FirstOrDefault(c =>
                    string.Equals(c.Name, payload.CategoryName, StringComparison.OrdinalIgnoreCase));
                int? categoryId = category?.Id;
                if (categoryId is null && !string.IsNullOrWhiteSpace(payload.CategoryName))
                    categoryId = (await categoryRepo.AddAsync(payload.CategoryName)).Id;

                var model = new EventConfigurationModel
                {
                    Title                  = payload.Title,
                    Description            = payload.Description,
                    CategoryId             = categoryId,
                    CategoryName           = payload.CategoryName,
                    IsEnabled              = payload.IsEnabled,
                    TriggerEvent           = payload.TriggerEvent,
                    TriggerConditionScript = payload.TriggerConditionScript,
                    TriggerTimeoutMs       = payload.TriggerTimeoutMs,
                    ProcessingType         = payload.ProcessingType,
                    ProcessScript          = payload.ProcessScript,
                    Prompt                 = payload.Prompt,
                    ModelOverride          = payload.ModelOverride,
                    DisplayTitle           = payload.DisplayTitle,
                    AnnounceTitle          = payload.AnnounceTitle,
                    ShowOverlayNotification   = payload.ShowOverlayNotification,
                    TtsVoiceMode           = payload.TtsVoiceMode,
                    TtsVoiceOverride       = payload.TtsVoiceOverride,
                    TtsRateBase            = payload.TtsRateBase,
                    TtsRateVariability     = payload.TtsRateVariability,
                    TtsPitchBase           = payload.TtsPitchBase,
                    TtsPitchVariability    = payload.TtsPitchVariability,
                    AiIncludeStatus        = payload.AiIncludeStatus,
                    AiIncludeNavRoute      = payload.AiIncludeNavRoute,
                    AiIncludeMarket        = payload.AiIncludeMarket,
                    AiIncludeOutfitting    = payload.AiIncludeOutfitting,
                    AiIncludeShipyard      = payload.AiIncludeShipyard,
                    AiIncludeShipLocker    = payload.AiIncludeShipLocker,
                    AiIncludeModulesInfo   = payload.AiIncludeModulesInfo,
                    AiSessionKeys          = [.. payload.AiSessionKeys],
                    Priority               = payload.Priority,
                };
                await configRepo.AddAsync(model);
            }
            catch
            {
                // Silently skip preset files that fail to parse — startup should never be blocked
            }
        }
    }

    private static async Task ImportGlobalScriptPresetsAsync(
        IGlobalScriptExportService exportService,
        IGlobalScriptRepository scriptRepo)
    {
        var globalsDir = Path.Combine(AppContext.BaseDirectory, "Presets", "globals");
        if (!Directory.Exists(globalsDir)) return;

        foreach (var file in Directory.GetFiles(globalsDir, "*.edai-global.json"))
        {
            try
            {
                var json = await File.ReadAllTextAsync(file);
                var (valid, _, payload) = exportService.Deserialize(json);
                if (!valid || payload is null) continue;

                // Skip if a script with this name already exists (idempotent)
                if (await scriptRepo.GetByNameAsync(payload.Name) is not null) continue;

                await scriptRepo.AddAsync(new GlobalScriptModel
                {
                    Name      = payload.Name,
                    Script    = payload.Source,
                    IsEnabled = payload.IsEnabled,
                    UpdatedAt = payload.LastModified,
                });
            }
            catch
            {
                // Silently skip preset files that fail to parse — startup should never be blocked
            }
        }
    }

    internal ServiceProvider Services => _services
        ?? throw new InvalidOperationException("ServiceProvider not yet initialised.");
}
