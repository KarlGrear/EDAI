using System.Windows;
using EDAI.Core.Interfaces;

namespace EDAI.UI.Services;

/// <summary>
/// WPF clipboard adapter. All operations are marshalled to the STA dispatcher thread
/// because Win32 clipboard requires an STA thread and WPF controls don't own it.
/// </summary>
internal sealed class ClipboardService : IClipboardService
{
    public string? GetText()
    {
        string? result = null;
        Application.Current.Dispatcher.Invoke(() =>
        {
            result = System.Windows.Clipboard.ContainsText() ? System.Windows.Clipboard.GetText() : null;
        });
        return result;
    }

    public Task SetTextAsync(string text)
    {
        return Application.Current.Dispatcher.InvokeAsync(() =>
        {
            System.Windows.Clipboard.SetText(text);
        }).Task;
    }
}
