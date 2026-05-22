using MaterialDesignThemes.Wpf;
using System.Windows;

namespace EDAI.UI.Views;

public enum AppDialogType { Confirm, Info, Warning, Error }

public partial class AppDialog : Window
{
    public bool Confirmed { get; private set; }

    private AppDialog(string title, string message, AppDialogType type)
    {
        InitializeComponent();
        Title           = title;
        HeaderText.Text = title;
        MessageText.Text = message;

        var (iconKind, colorKey) = type switch
        {
            AppDialogType.Error   => (PackIconKind.AlertCircleOutline, "MaterialDesign.Brush.ValidationError"),
            AppDialogType.Warning => (PackIconKind.AlertOutline,       "EDAI.Brush.ButtonBackground"),
            AppDialogType.Confirm => (PackIconKind.HelpCircleOutline,  "EDAI.Brush.ButtonBackground"),
            _                     => (PackIconKind.InformationOutline,  "EDAI.Brush.ButtonBackground"),
        };

        HeaderIcon.Kind = iconKind;
        HeaderIcon.SetResourceReference(ForegroundProperty, colorKey);
        HeaderText.SetResourceReference(ForegroundProperty, colorKey);

        if (type == AppDialogType.Confirm)
            ConfirmButtons.Visibility = Visibility.Visible;
        else
            OkButton.Visibility = Visibility.Visible;
    }

    private void BtnYes_Click(object sender, RoutedEventArgs e)
    {
        Confirmed    = true;
        DialogResult = true;
    }

    private void BtnNo_Click(object sender, RoutedEventArgs e)
    {
        Confirmed    = false;
        DialogResult = false;
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e) =>
        DialogResult = true;

    // ── Static factory helpers ────────────────────────────────────────────────

    public static bool Confirm(Window? owner, string title, string message)
    {
        var dlg = new AppDialog(title, message, AppDialogType.Confirm) { Owner = ResolveOwner(owner) };
        dlg.ShowDialog();
        return dlg.Confirmed;
    }

    public static void ShowInfo(Window? owner, string title, string message) =>
        new AppDialog(title, message, AppDialogType.Info) { Owner = ResolveOwner(owner) }.ShowDialog();

    public static void ShowWarning(Window? owner, string title, string message) =>
        new AppDialog(title, message, AppDialogType.Warning) { Owner = ResolveOwner(owner) }.ShowDialog();

    public static void ShowError(Window? owner, string title, string message) =>
        new AppDialog(title, message, AppDialogType.Error) { Owner = ResolveOwner(owner) }.ShowDialog();

    private static Window? ResolveOwner(Window? owner) =>
        owner
        ?? Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
        ?? Application.Current.MainWindow;
}
