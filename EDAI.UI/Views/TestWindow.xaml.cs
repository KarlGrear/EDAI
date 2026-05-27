using System.ComponentModel;
using System.Windows;
using EDAI.Core.Interfaces;
using EDAI.UI.ViewModels;

namespace EDAI.UI.Views;

public partial class TestWindow : Window
{
    private readonly TestViewModel _viewModel;
    private readonly ISettingsRepository _settingsRepo;

    public TestWindow(TestViewModel viewModel, ISettingsRepository settingsRepo)
    {
        _viewModel   = viewModel;
        _settingsRepo = settingsRepo;
        DataContext  = viewModel;
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
    }

    public async Task LoadAsync(int? configId = null)
    {
        await _viewModel.LoadAsync(configId);
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var settings = Task.Run(() => _settingsRepo.GetAsync()).GetAwaiter().GetResult();

        Width  = settings.TestWindowWidth  > 0 ? settings.TestWindowWidth  : 900;
        Height = settings.TestWindowHeight > 0 ? settings.TestWindowHeight : 680;

        if (settings.TestWindowLeft.HasValue && settings.TestWindowTop.HasValue)
        {
            double left = settings.TestWindowLeft.Value;
            double top  = settings.TestWindowTop.Value;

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
        settings.TestWindowLeft   = left;
        settings.TestWindowTop    = top;
        settings.TestWindowWidth  = width;
        settings.TestWindowHeight = height;
        await _settingsRepo.SaveAsync(settings);
    }
}
