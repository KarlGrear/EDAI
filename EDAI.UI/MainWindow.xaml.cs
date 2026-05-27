using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.UI.ViewModels;
using EDAI.UI.Views;

namespace EDAI.UI;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel    _viewModel;
    private readonly ISettingsRepository    _settingsRepo;
    private readonly IPresetImportService   _presetImportService;
    private readonly IGlobalScriptPresetService _globalScriptPresetService;

    public MainWindow(
        MainWindowViewModel viewModel,
        ISettingsRepository settingsRepo,
        IPresetImportService presetImportService,
        IGlobalScriptPresetService globalScriptPresetService)
    {
        _viewModel                 = viewModel;
        _settingsRepo              = settingsRepo;
        _presetImportService       = presetImportService;
        _globalScriptPresetService = globalScriptPresetService;
        DataContext = viewModel;
        InitializeComponent();
        Loaded += OnLoaded;
        ImportPresetsButton.Click += async (_, _) => await RunPresetImportAsync(checkEnabled: false);
    }

    private void EventLog_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count > 0 && e.AddedItems[0] is EventLogItem item)
        {
            ((System.Windows.Controls.ListView)sender).SelectedItem = null;
            _viewModel.ShowHistoryForEventCommand.Execute(item);
        }
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.LoadSettingsAsync();
        await RunPresetImportAsync(checkEnabled: true);
    }

    // ── Preset import ─────────────────────────────────────────────────────────

    private async Task RunPresetImportAsync(bool checkEnabled)
    {
        var settings = await _settingsRepo.GetAsync();

        if (checkEnabled && !settings.PresetAutoImportEnabled)
            return;

        var (newConfigs, updatedConfigs) = await _presetImportService.ScanAsync();

        await ProcessCandidatesAsync(
            newConfigs,
            settings.PresetNewConfigBehavior,
            isUpdate: false);

        await ProcessCandidatesAsync(
            updatedConfigs,
            settings.PresetUpdatedConfigBehavior,
            isUpdate: true);

        var (newScripts, updatedScripts) = await _globalScriptPresetService.ScanAsync();

        await ProcessGlobalCandidatesAsync(
            newScripts,
            settings.PresetNewConfigBehavior,
            isUpdate: false);

        await ProcessGlobalCandidatesAsync(
            updatedScripts,
            settings.PresetUpdatedConfigBehavior,
            isUpdate: true);
    }

    private async Task ProcessCandidatesAsync(
        List<PresetCandidate> candidates,
        PresetImportBehavior behavior,
        bool isUpdate)
    {
        if (candidates.Count == 0 || behavior == PresetImportBehavior.Never)
            return;

        if (behavior == PresetImportBehavior.Automatic)
        {
            foreach (var candidate in candidates)
                await _presetImportService.ApplyAsync(candidate.Payload, candidate.ExistingId);
            return;
        }

        // Prompt mode — iterate with Yes / Yes to All / No / No to All
        bool importAll = false;
        bool skipAll   = false;

        for (int i = 0; i < candidates.Count; i++)
        {
            if (skipAll) break;

            var candidate = candidates[i];

            if (importAll)
            {
                await _presetImportService.ApplyAsync(candidate.Payload, candidate.ExistingId);
                continue;
            }

            string header = isUpdate
                ? "Updated Preset Available"
                : "New Preset Available";

            int remaining = candidates.Count - i;

            var dialog = new PresetImportChoiceDialog(
                header,
                candidate.Payload.Title,
                candidate.Payload.CategoryName,
                candidate.Payload.Description,
                remaining)
            {
                Owner = this
            };

            App.ApplyFontToWindow(dialog);
            dialog.ShowDialog();

            switch (dialog.Choice)
            {
                case PresetImportChoice.Yes:
                    await _presetImportService.ApplyAsync(candidate.Payload, candidate.ExistingId);
                    break;

                case PresetImportChoice.YesToAll:
                    importAll = true;
                    await _presetImportService.ApplyAsync(candidate.Payload, candidate.ExistingId);
                    break;

                case PresetImportChoice.No:
                    break;

                case PresetImportChoice.NoToAll:
                    skipAll = true;
                    break;
            }
        }
    }

    private async Task ProcessGlobalCandidatesAsync(
        List<GlobalScriptPresetCandidate> candidates,
        PresetImportBehavior behavior,
        bool isUpdate)
    {
        if (candidates.Count == 0 || behavior == PresetImportBehavior.Never)
            return;

        if (behavior == PresetImportBehavior.Automatic)
        {
            foreach (var candidate in candidates)
                await _globalScriptPresetService.ApplyAsync(candidate.Payload, candidate.ExistingId);
            return;
        }

        // Prompt mode — iterate with Yes / Yes to All / No / No to All
        bool importAll = false;
        bool skipAll   = false;

        for (int i = 0; i < candidates.Count; i++)
        {
            if (skipAll) break;

            var candidate = candidates[i];

            if (importAll)
            {
                await _globalScriptPresetService.ApplyAsync(candidate.Payload, candidate.ExistingId);
                continue;
            }

            string header = isUpdate
                ? "Updated Global Script Available"
                : "New Global Script Available";

            int remaining = candidates.Count - i;

            var dialog = new PresetImportChoiceDialog(
                header,
                candidate.Payload.Name,
                category: null,
                description: null,
                remaining)
            {
                Owner = this
            };

            App.ApplyFontToWindow(dialog);
            dialog.ShowDialog();

            switch (dialog.Choice)
            {
                case PresetImportChoice.Yes:
                    await _globalScriptPresetService.ApplyAsync(candidate.Payload, candidate.ExistingId);
                    break;

                case PresetImportChoice.YesToAll:
                    importAll = true;
                    await _globalScriptPresetService.ApplyAsync(candidate.Payload, candidate.ExistingId);
                    break;

                case PresetImportChoice.No:
                    break;

                case PresetImportChoice.NoToAll:
                    skipAll = true;
                    break;
            }
        }
    }

    // ── Window state / close ──────────────────────────────────────────────────

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowState == WindowState.Minimized && _viewModel.MinimizeToTray)
            HideToTray();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (Application.Current is App { IsShuttingDown: true })
        {
            base.OnClosing(e);
            return;
        }

        bool shiftHeld = Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift);

        if (shiftHeld || !_viewModel.MinimizeToTray)
        {
            e.Cancel = true;
            base.OnClosing(e);
            _ = SaveThenExitAsync();
            return;
        }

        e.Cancel = true;
        base.OnClosing(e);
        HideToTray();
    }

    private async Task SaveThenExitAsync()
    {
        CaptureWindowState(out var w, out var h, out var l, out var t, out var maximized);
        await SaveWindowStateAsync(w, h, l, t, maximized, Topmost);
        (Application.Current as App)?.BeginShutdown();
    }

    private void HideToTray()
    {
        CaptureWindowState(out var w, out var h, out var l, out var t, out var wasMaximized);
        _ = SaveWindowStateAsync(w, h, l, t, wasMaximized, Topmost);
        Hide();
    }

    private void CaptureWindowState(
        out double w, out double h, out double l, out double t, out bool wasMaximized)
    {
        wasMaximized = WindowState == WindowState.Maximized;

        if (WindowState == WindowState.Normal)
        {
            w = ActualWidth;
            h = ActualHeight;
            l = Left;
            t = Top;
        }
        else
        {
            w = RestoreBounds.Width  > 0 ? RestoreBounds.Width  : ActualWidth;
            h = RestoreBounds.Height > 0 ? RestoreBounds.Height : ActualHeight;
            l = RestoreBounds.Left;
            t = RestoreBounds.Top;
        }
    }

    private async Task SaveWindowStateAsync(
        double width, double height, double left, double top,
        bool isMaximized, bool alwaysOnTop)
    {
        var settings = await _settingsRepo.GetAsync();
        settings.WindowWidth  = width;
        settings.WindowHeight = height;
        settings.WindowLeft   = left;
        settings.WindowTop    = top;
        settings.IsMaximized  = isMaximized;
        settings.AlwaysOnTop  = alwaysOnTop;
        await _settingsRepo.SaveAsync(settings);
    }
}
