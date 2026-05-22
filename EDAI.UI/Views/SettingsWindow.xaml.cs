using System.Windows;
using System.Windows.Controls;
using EDAI.UI.Services;
using EDAI.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EDAI.UI.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _viewModel;

    public SettingsWindow(SettingsViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            await _viewModel.LoadAsync();
            OpenAiApiKeyBox.Password  = _viewModel.OpenAiApiKey;
            ClaudeApiKeyBox.Password  = _viewModel.ClaudeApiKey;
        };
        _viewModel.CloseRequested += (_, _) => Close();
        _viewModel.ShowConfirmation = (message, title) =>
            AppDialog.Confirm(this, title, message);
        _viewModel.OpenThemeRequested = () =>
            ((App)Application.Current).Services.GetRequiredService<INavigationService>().ShowTheme();
        _viewModel.ResetWindowsRequested = () =>
        {
            var main = Application.Current.MainWindow;
            if (main != null)
            {
                main.WindowState = WindowState.Normal;
                main.Width  = 900;
                main.Height = 600;
                main.Left   = (SystemParameters.PrimaryScreenWidth  - 900) / 2;
                main.Top    = (SystemParameters.PrimaryScreenHeight - 600) / 2;
            }

            var testWin = Application.Current.Windows.OfType<TestWindow>().FirstOrDefault();
            if (testWin != null)
            {
                testWin.WindowState = WindowState.Normal;
                testWin.Width  = 900;
                testWin.Height = 680;
                testWin.Left   = (SystemParameters.PrimaryScreenWidth  - 900) / 2;
                testWin.Top    = (SystemParameters.PrimaryScreenHeight - 680) / 2;
            }

            var scriptWin = Application.Current.Windows.OfType<ScriptDesignerWindow>().FirstOrDefault();
            if (scriptWin != null)
            {
                scriptWin.WindowState = WindowState.Normal;
                scriptWin.Width  = 960;
                scriptWin.Height = 700;
                scriptWin.Left   = (SystemParameters.PrimaryScreenWidth  - 960) / 2;
                scriptWin.Top    = (SystemParameters.PrimaryScreenHeight - 700) / 2;
            }
        };
    }

    private void OpenAiApiKeyBox_PasswordChanged(object sender, RoutedEventArgs e)
        => _viewModel.OpenAiApiKey = OpenAiApiKeyBox.Password;

    private void ClaudeApiKeyBox_PasswordChanged(object sender, RoutedEventArgs e)
        => _viewModel.ClaudeApiKey = ClaudeApiKeyBox.Password;
}
