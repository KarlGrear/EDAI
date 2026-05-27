using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using EDAI.Core.Models;

namespace EDAI.UI.ViewModels;

public sealed partial class NotificationOverlayViewModel : ObservableObject
{
    public ObservableCollection<NotificationItemViewModel> Items { get; } = [];

    [ObservableProperty] private double _overlayOpacity = 0.85;

    public int FadeDurationMs { get; set; } = 600;

    // Must be called on the UI thread.
    public void Add(string title, string? body, AnnouncementPriority priority, int displayMs, int maxStack)
    {
        // Evict oldest immediately (no fade) to make room
        while (Items.Count >= maxStack && Items.Count > 0)
        {
            var oldest = Items[0];
            oldest.DismissRequested -= OnItemDismissRequested;
            oldest.Dispose();
            Items.RemoveAt(0);
        }

        var item = new NotificationItemViewModel(title, body, priority, displayMs);
        item.DismissRequested += OnItemDismissRequested;
        Items.Add(item);
    }

    private void OnItemDismissRequested(NotificationItemViewModel item)
    {
        // Set IsFadingOut on UI thread — triggers XAML DataTrigger animation
        Application.Current.Dispatcher.Invoke(() => item.IsFadingOut = true);

        // Remove after animation completes
        int delay = FadeDurationMs + 100;
        _ = Task.Delay(delay).ContinueWith(_ =>
            Application.Current.Dispatcher.Invoke(() => RemoveItem(item)));
    }

    public void ClearAll()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            foreach (var item in Items.ToList())
            {
                item.DismissRequested -= OnItemDismissRequested;
                item.Dispose();
            }
            Items.Clear();
        });
    }

    private void RemoveItem(NotificationItemViewModel item)
    {
        item.DismissRequested -= OnItemDismissRequested;
        item.Dispose();
        Items.Remove(item);
    }
}
