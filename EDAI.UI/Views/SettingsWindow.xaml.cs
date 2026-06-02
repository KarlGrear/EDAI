using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using EDAI.Core.Interfaces;
using EDAI.UI.Services;
using EDAI.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EDAI.UI.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _viewModel;
    private readonly ISettingsRepository _settingsRepo;

    public SettingsWindow(SettingsViewModel viewModel, ISettingsRepository settingsRepo)
    {
        _viewModel = viewModel;
        _settingsRepo = settingsRepo;
        DataContext = viewModel;
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
        Loaded += async (_, _) =>
        {
            await _viewModel.LoadAsync();
            OpenAiApiKeyBox.Password  = _viewModel.OpenAiApiKey;
            ClaudeApiKeyBox.Password  = _viewModel.ClaudeApiKey;
            GeminiApiKeyBox.Password  = _viewModel.GeminiApiKey;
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

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var settings = Task.Run(() => _settingsRepo.GetAsync()).GetAwaiter().GetResult();
        Width  = settings.SettingsWindowWidth  > 0 ? settings.SettingsWindowWidth  : 960;
        Height = settings.SettingsWindowHeight > 0 ? settings.SettingsWindowHeight : 840;

        if (settings.SettingsWindowLeft.HasValue && settings.SettingsWindowTop.HasValue)
        {
            double left = settings.SettingsWindowLeft.Value;
            double top  = settings.SettingsWindowTop.Value;
            double vLeft   = SystemParameters.VirtualScreenLeft;
            double vTop    = SystemParameters.VirtualScreenTop;
            double vRight  = vLeft + SystemParameters.VirtualScreenWidth;
            double vBottom = vTop  + SystemParameters.VirtualScreenHeight;
            double xVisible = Math.Min(left + Width,  vRight)  - Math.Max(left, vLeft);
            double yVisible = Math.Min(top  + Height, vBottom) - Math.Max(top,  vTop);
            if (xVisible >= 100 && yVisible >= 50)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = left;
                Top  = top;
            }
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        double left, top, width, height;
        if (WindowState == WindowState.Normal)
        {
            left   = Left;
            top    = Top;
            width  = ActualWidth;
            height = ActualHeight;
        }
        else
        {
            left   = RestoreBounds.Left;
            top    = RestoreBounds.Top;
            width  = RestoreBounds.Width  > 0 ? RestoreBounds.Width  : ActualWidth;
            height = RestoreBounds.Height > 0 ? RestoreBounds.Height : ActualHeight;
        }
        SavePositionAsync(left, top, width, height);
    }

    private async void SavePositionAsync(double left, double top, double width, double height)
    {
        var settings = await _settingsRepo.GetAsync();
        settings.SettingsWindowLeft   = left;
        settings.SettingsWindowTop    = top;
        settings.SettingsWindowWidth  = width;
        settings.SettingsWindowHeight = height;
        await _settingsRepo.SaveAsync(settings);
    }

    private void OpenAiApiKeyBox_PasswordChanged(object sender, RoutedEventArgs e)
        => _viewModel.OpenAiApiKey = OpenAiApiKeyBox.Password;

    private void ClaudeApiKeyBox_PasswordChanged(object sender, RoutedEventArgs e)
        => _viewModel.ClaudeApiKey = ClaudeApiKeyBox.Password;

    private void GeminiApiKeyBox_PasswordChanged(object sender, RoutedEventArgs e)
        => _viewModel.GeminiApiKey = GeminiApiKeyBox.Password;
}
