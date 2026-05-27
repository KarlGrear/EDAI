using System.ComponentModel;
using System.Windows;
using EDAI.Core.Interfaces;
using EDAI.UI.ViewModels;

namespace EDAI.UI.Views;

public partial class EventConfigSelectionWindow : Window
{
    private readonly EventConfigSelectionViewModel _viewModel;
    private readonly ISettingsRepository _settingsRepo;

    public EventConfigSelectionWindow(EventConfigSelectionViewModel viewModel, ISettingsRepository settingsRepo)
    {
        _viewModel = viewModel;
        _settingsRepo = settingsRepo;
        DataContext = viewModel;
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
        Loaded += async (_, _) => await _viewModel.LoadAsync();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var settings = Task.Run(() => _settingsRepo.GetAsync()).GetAwaiter().GetResult();
        Width  = settings.EventConfigSelectionWindowWidth  > 0 ? settings.EventConfigSelectionWindowWidth  : 1200;
        Height = settings.EventConfigSelectionWindowHeight > 0 ? settings.EventConfigSelectionWindowHeight : 620;

        if (settings.EventConfigSelectionWindowLeft.HasValue && settings.EventConfigSelectionWindowTop.HasValue)
        {
            double left = settings.EventConfigSelectionWindowLeft.Value;
            double top  = settings.EventConfigSelectionWindowTop.Value;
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
        settings.EventConfigSelectionWindowLeft   = left;
        settings.EventConfigSelectionWindowTop    = top;
        settings.EventConfigSelectionWindowWidth  = width;
        settings.EventConfigSelectionWindowHeight = height;
        await _settingsRepo.SaveAsync(settings);
    }
}
