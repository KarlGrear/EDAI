using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using EDAI.Core.Interfaces;
using EDAI.UI.ViewModels;

namespace EDAI.UI.Views;

public partial class HistoryWindow : Window
{
    private readonly HistoryViewModel _vm;
    private readonly ISettingsRepository _settingsRepo;

    public HistoryWindow(HistoryViewModel vm, ISettingsRepository settingsRepo)
    {
        _vm = vm;
        _settingsRepo = settingsRepo;
        DataContext = vm;
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
        Closed += (_, _) => _vm.Dispose();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var settings = Task.Run(() => _settingsRepo.GetAsync()).GetAwaiter().GetResult();
        Width  = settings.HistoryWindowWidth  > 0 ? settings.HistoryWindowWidth  : 700;
        Height = settings.HistoryWindowHeight > 0 ? settings.HistoryWindowHeight : 640;

        if (settings.HistoryWindowLeft.HasValue && settings.HistoryWindowTop.HasValue)
        {
            double left = settings.HistoryWindowLeft.Value;
            double top  = settings.HistoryWindowTop.Value;
            double vLeft   = SystemParameters.VirtualScreenLeft;
            double vTop    = SystemParameters.VirtualScreenTop;
            double vRight  = vLeft + SystemParameters.VirtualScreenWidth;
            double vBottom = vTop  + SystemParameters.VirtualScreenHeight;
            double xVisible = Math.Min(left + Width,  vRight)  - Math.Max(left, vLeft);
            double yVisible = Math.Min(top  + Height, vBottom) - Math.Max(top,  vTop);
            if (xVisible >= 100 && yVisible >= 50)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = left;
                Top  = top;
            }
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        double left, top, width, height;
        if (WindowState == WindowState.Normal)
        {
            left   = Left;
            top    = Top;
            width  = ActualWidth;
            height = ActualHeight;
        }
        else
        {
            left   = RestoreBounds.Left;
            top    = RestoreBounds.Top;
            width  = RestoreBounds.Width  > 0 ? RestoreBounds.Width  : ActualWidth;
            height = RestoreBounds.Height > 0 ? RestoreBounds.Height : ActualHeight;
        }
        SavePositionAsync(left, top, width, height);
    }

    private async void SavePositionAsync(double left, double top, double width, double height)
    {
        var settings = await _settingsRepo.GetAsync();
        settings.HistoryWindowLeft   = left;
        settings.HistoryWindowTop    = top;
        settings.HistoryWindowWidth  = width;
        settings.HistoryWindowHeight = height;
        await _settingsRepo.SaveAsync(settings);
    }

    public async Task LoadAsync(DateTime? scrollToTimestamp = null, string? scrollToEventType = null)
    {
        await _vm.LoadAsync();
        if (scrollToTimestamp.HasValue)
            await ScrollToTimestampAsync(scrollToTimestamp.Value, scrollToEventType ?? string.Empty);
    }

    public async Task ScrollToTimestampAsync(DateTime timestamp, string eventType)
    {
        var targets = _vm.FindMatchingItems(timestamp, eventType);
        if (targets.Count == 0) return;

        _vm.ApplyFilter(targets);
        targets[0].IsExpanded = true;

        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Loaded);
        var container = HistoryItemsControl.ItemContainerGenerator.ContainerFromItem(targets[0]) as FrameworkElement;
        container?.BringIntoView();
    }
}
