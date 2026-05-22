using System.Windows;
using System.Windows.Threading;
using EDAI.UI.ViewModels;

namespace EDAI.UI.Views;

public partial class HistoryWindow : Window
{
    private readonly HistoryViewModel _vm;

    public HistoryWindow(HistoryViewModel vm)
    {
        _vm = vm;
        DataContext = vm;
        InitializeComponent();
        Closed += (_, _) => _vm.Dispose();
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
