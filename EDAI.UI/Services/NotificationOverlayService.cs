using System.Threading;
using System.Windows;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.UI.ViewModels;
using EDAI.UI.Views;
using Microsoft.Extensions.Logging;

namespace EDAI.UI.Services;

public sealed class NotificationOverlayService : INotificationOverlayService
{
    private readonly ISettingsRepository _settingsRepo;
    private readonly ILogger<NotificationOverlayService> _logger;
    private NotificationOverlayWindow? _window;
    private NotificationOverlayViewModel? _viewModel;
    private CancellationTokenSource? _saveCts;

    public NotificationOverlayService(
        ISettingsRepository settingsRepo,
        ILogger<NotificationOverlayService> logger)
    {
        _settingsRepo = settingsRepo;
        _logger       = logger;
    }

    public void Initialize()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            try
            {
                _viewModel = new NotificationOverlayViewModel();
                _window    = new NotificationOverlayWindow(_viewModel);
                _window.AnchorMoved += OnAnchorMoved;
                _logger.LogInformation("[NotificationOverlay] Initialized successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[NotificationOverlay] Initialize failed");
            }
        });
    }

    public void Show(string title, string? body, AnnouncementPriority priority)
    {
        _ = ShowCoreAsync(title, body, priority);
    }

    public void ShowPreview() { _ = ShowPreviewAsync(); }

    public void ClearPreview()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            _viewModel?.ClearAll();
            _window?.Hide();
        });
    }

    public void UpdateOverlayOpacity(double opacity)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (_viewModel != null) _viewModel.OverlayOpacity = opacity;
        });
    }

    private async Task ShowCoreAsync(string title, string? body, AnnouncementPriority priority)
    {
        var settings = await _settingsRepo.GetAsync();
        if (!settings.NotificationOverlayEnabled) return;

        Application.Current.Dispatcher.Invoke(() =>
        {
            if (_viewModel == null || _window == null)
            {
                _logger.LogWarning("[NotificationOverlay] ShowCoreAsync: window not initialized");
                return;
            }

            _viewModel.FadeDurationMs = settings.NotificationFadeDuration;
            _viewModel.OverlayOpacity = settings.NotificationOpacity;

            if (!_window.IsVisible)
                PositionWindow(_window, settings);

            _viewModel.Add(
                title,
                body,
                priority,
                settings.NotificationDisplayDuration * 1000,
                settings.NotificationMaxStack);

            if (!_window.IsVisible)
            {
                _logger.LogInformation("[NotificationOverlay] Showing window at Left={Left} Top={Top}",
                    _window.Left, _window.Top);
                _window.Show();
            }
        });
    }

    private async Task ShowPreviewAsync()
    {
        try
        {
            var settings = await _settingsRepo.GetAsync();
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (_viewModel == null || _window == null) return;
                _viewModel.FadeDurationMs = settings.NotificationFadeDuration;
                _viewModel.OverlayOpacity = settings.NotificationOpacity;
                if (!_window.IsVisible)
                    PositionWindow(_window, settings);
                _viewModel.Add(
                    "EDAI Notification Preview",
                    "Drag this overlay to reposition it. Your position will be saved.",
                    AnnouncementPriority.Medium,
                    300_000, // 5-minute preview duration
                    5);
                if (!_window.IsVisible)
                    _window.Show();
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[NotificationOverlay] ShowPreviewAsync failed");
        }
    }

    private void OnAnchorMoved(object? sender, EventArgs e)
    {
        if (_window == null) return;
        double right  = _window.AnchorRight;
        double bottom = _window.AnchorBottom;

        _saveCts?.Cancel();
        _saveCts = new CancellationTokenSource();
        var cts = _saveCts;
        _ = Task.Delay(400, cts.Token).ContinueWith(async t =>
        {
            if (!t.IsCanceled)
                await SaveAnchorAsync(right, bottom);
        }, TaskScheduler.Default);
    }

    private async Task SaveAnchorAsync(double anchorRight, double anchorBottom)
    {
        var s = await _settingsRepo.GetAsync();
        s.NotificationOverlayLeft = anchorRight;
        s.NotificationOverlayTop  = anchorBottom;
        await _settingsRepo.SaveAsync(s);
    }

    private static void PositionWindow(NotificationOverlayWindow window, SettingsModel settings)
    {
        double anchorRight, anchorBottom;

        var workArea = GetWorkArea(settings.NotificationScreen);

        if (settings.NotificationOverlayLeft.HasValue && settings.NotificationOverlayTop.HasValue)
        {
            anchorRight  = settings.NotificationOverlayLeft.Value;
            anchorBottom = settings.NotificationOverlayTop.Value;

            // Validate: the top-left corner of the window must land somewhere on screen.
            // Use a conservative estimated size (380 wide, 60 tall) for the check.
            double estimatedLeft = anchorRight  - 380;
            double estimatedTop  = anchorBottom - 60;
            bool onScreen = estimatedLeft < workArea.Right  - 20
                         && estimatedTop  < workArea.Bottom - 20
                         && anchorRight   > workArea.Left   + 20
                         && anchorBottom  > workArea.Top    + 20;

            if (!onScreen)
            {
                // Corrupted saved position — fall back to default.
                anchorRight  = workArea.Right  - 20;
                anchorBottom = workArea.Bottom - 20;
            }
        }
        else
        {
            // Default first-run: lower-right of the primary monitor's working area.
            var primary   = GetPrimaryWorkArea();
            anchorRight  = primary.Right  - 20;
            anchorBottom = primary.Bottom - 20;
        }

        window.SetAnchor(anchorRight, anchorBottom);
    }

    private static Rect GetPrimaryWorkArea()
    {
        var primary = System.Windows.Forms.Screen.PrimaryScreen!;
        double scale = primary.Bounds.Width > 0
            ? SystemParameters.PrimaryScreenWidth / primary.Bounds.Width
            : 1.0;
        var wa = primary.WorkingArea;
        return new Rect(wa.Left * scale, wa.Top * scale, wa.Width * scale, wa.Height * scale);
    }

    private static Rect GetWorkArea(int screenIndex)
    {
        var screens = System.Windows.Forms.Screen.AllScreens;
        var screen  = screenIndex >= 0 && screenIndex < screens.Length
            ? screens[screenIndex]
            : System.Windows.Forms.Screen.PrimaryScreen!;

        // Derive the physical→WPF DIP scale from the primary screen, which
        // matches WPF's SystemParameters.PrimaryScreenWidth exactly.
        var primary = System.Windows.Forms.Screen.PrimaryScreen!;
        double scale = primary.Bounds.Width > 0
            ? SystemParameters.PrimaryScreenWidth / primary.Bounds.Width
            : 1.0;

        var wa = screen.WorkingArea;
        return new Rect(
            wa.Left   * scale,
            wa.Top    * scale,
            wa.Width  * scale,
            wa.Height * scale);
    }
}
