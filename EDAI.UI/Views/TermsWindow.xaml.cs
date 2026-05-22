using System.Windows;

namespace EDAI.UI.Views;

public partial class TermsWindow : Window
{
    public bool IsReadOnly { get; set; }
    public bool Accepted { get; private set; }

    public TermsWindow() => InitializeComponent();

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (IsReadOnly)
        {
            CheckBoxSection.Visibility = Visibility.Collapsed;
            DeclineButton.Visibility   = Visibility.Collapsed;
            AcceptButton.Visibility    = Visibility.Collapsed;
            CloseButton.Visibility     = Visibility.Visible;
        }
    }

    private void AcceptCheckBox_Changed(object sender, RoutedEventArgs e)
        => AcceptButton.IsEnabled = AcceptCheckBox.IsChecked == true;

    private void AcceptButton_Click(object sender, RoutedEventArgs e)
    {
        Accepted = true;
        Close();
    }

    private void DeclineButton_Click(object sender, RoutedEventArgs e) => Close();

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
