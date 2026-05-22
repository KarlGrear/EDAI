using System.Windows;
using EDAI.UI.Services;

namespace EDAI.UI.Views;

public partial class AboutWindow : Window
{
    private readonly INavigationService _nav;

    public AboutWindow(INavigationService nav)
    {
        InitializeComponent();
        _nav = nav;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void ViewTermsButton_Click(object sender, RoutedEventArgs e) => _nav.ShowTerms();
}
