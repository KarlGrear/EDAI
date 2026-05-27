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

            // Add item first so UpdateLayout measures the real content height.
            _viewModel.Add(
                title,
                body,
                priority,
                settings.NotificationDisplayDuration * 1000,
                settings.NotificationMaxStack);

            if (!_window.IsVisible)
            {
                // Force a layout pass before positioning so ActualHeight reflects the
                // new item. Without this, the window snaps to the wrong position on
                // first show (ActualHeight=0) or after being hidden (stale height).
                _window.UpdateLayout();
                PositionWindow(_window, settings);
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
                _viewModel.Add(
                    "EDAI Notification Preview",
                    "Drag this overlay to reposition it. Your position will be saved.",
                    AnnouncementPriority.Medium,
                    300_000, // 5-minute preview duration
                    5);
                if (!_window.IsVisible)
                {
                    _window.UpdateLayout();
                    PositionWindow(_window, settings);
                    _window.Show();
                }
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

        if (settings.NotificationOverlayLeft.HasValue && settings.NotificationOverlayTop.HasValue)
        {
            anchorRight  = settings.NotificationOverlayLeft.Value;
            anchorBottom = settings.NotificationOverlayTop.Value;

            // Validate against the virtual desktop (all monitors combined) — same approach
            // used by every other window in the app. Checking against a single screen
            // was rejecting valid positions on any monitor other than NotificationScreen.
            double estimatedLeft = anchorRight  - 380;
            double estimatedTop  = anchorBottom - 60;
            double vLeft   = SystemParameters.VirtualScreenLeft;
            double vTop    = SystemParameters.VirtualScreenTop;
            double vRight  = vLeft + SystemParameters.VirtualScreenWidth;
            double vBottom = vTop  + SystemParameters.VirtualScreenHeight;
            double xVisible = Math.Min(anchorRight,  vRight)  - Math.Max(estimatedLeft, vLeft);
            double yVisible = Math.Min(anchorBottom, vBottom) - Math.Max(estimatedTop,  vTop);
            bool onScreen = xVisible >= 20 && yVisible >= 20;

            if (!onScreen)
            {
                // Saved position is completely off all monitors — reset to default.
                anchorRight  = vRight  - 20;
                anchorBottom = vBottom - 20;
            }
        }
        else
        {
            // Default first-run: lower-right of the primary monitor's working area.
            var primary  = GetPrimaryWorkArea();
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
}
