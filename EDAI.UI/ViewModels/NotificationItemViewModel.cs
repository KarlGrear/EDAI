using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDAI.Core.Models;

namespace EDAI.UI.ViewModels;

public sealed partial class NotificationItemViewModel : ObservableObject
{
    private readonly System.Timers.Timer _timer;

    public string Title { get; }
    public string? Body { get; }
    public AnnouncementPriority Priority { get; }
    public bool HasBody => !string.IsNullOrEmpty(Body);

    [ObservableProperty] private bool _isFadingOut;

    public event Action<NotificationItemViewModel>? DismissRequested;

    public NotificationItemViewModel(string title, string? body, AnnouncementPriority priority, int displayMs)
    {
        Title    = title;
        Body     = body;
        Priority = priority;

        _timer = new System.Timers.Timer(displayMs) { AutoReset = false };
        _timer.Elapsed += (_, _) => DismissCommand.Execute(null);
        _timer.Start();
    }

    [RelayCommand]
    private void Dismiss()
    {
        _timer.Stop();
        DismissRequested?.Invoke(this);
    }

    public void Dispose() => _timer.Dispose();
}
