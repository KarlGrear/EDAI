using System.Windows;

namespace EDAI.UI.Views;

public partial class TextInputDialog : Window
{
    public string InputText => InputBox.Text.Trim();

    public TextInputDialog(string prompt)
    {
        InitializeComponent();
        PromptText.Text = prompt;
        Loaded += (_, _) => InputBox.Focus();
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(InputBox.Text))
            DialogResult = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;

    private void OnKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Return && !string.IsNullOrWhiteSpace(InputBox.Text))
            DialogResult = true;
    }
}
