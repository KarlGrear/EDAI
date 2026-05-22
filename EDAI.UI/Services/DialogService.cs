using EDAI.Core.Interfaces;
using EDAI.UI.Views;
using System.Windows;

namespace EDAI.UI.Services;

public class DialogService : IDialogService
{
    public bool Confirm(string title, string message) =>
        AppDialog.Confirm(GetActiveWindow(), title, message);

    public void ShowInfo(string title, string message) =>
        AppDialog.ShowInfo(GetActiveWindow(), title, message);

    public void ShowWarning(string title, string message) =>
        AppDialog.ShowWarning(GetActiveWindow(), title, message);

    public void ShowError(string title, string message) =>
        AppDialog.ShowError(GetActiveWindow(), title, message);

    private static Window? GetActiveWindow() =>
        Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
        ?? Application.Current.MainWindow;
}
