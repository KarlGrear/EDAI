using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using EDAI.UI.ViewModels;

namespace EDAI.UI.Views;

public partial class VoiceOverlayWindow : Window
{
    private readonly VoiceOverlayViewModel _viewModel;
    private bool _isFadingOut;

    public Action<double, double>? PositionChanged;

    public VoiceOverlayWindow(VoiceOverlayViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        LocationChanged += (_, _) => PositionChanged?.Invoke(Left, Top);
    }

    public void SetPosition(double left, double top)
    {
        Left = left;
        Top  = top;
    }

    private void OnOverlayMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        try { DragMove(); } catch { }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Start all looping animations now so they run continuously regardless
        // of which state is active — visibility handles whether they're seen.
        ((Storyboard)FindResource("SpinAnimation")).Begin(this);
        ((Storyboard)FindResource("Dot1Pulse")).Begin(this);
        ((Storyboard)FindResource("Dot2Pulse")).Begin(this);
        ((Storyboard)FindResource("Dot3Pulse")).Begin(this);
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(VoiceOverlayViewModel.State)) return;

        if (_viewModel.State == VoiceOverlayState.Idle)
            BeginFadeOut();
        else
            BeginFadeIn();
    }

    private void BeginFadeIn()
    {
        _isFadingOut = false;
        if (!IsVisible)
            Show();

        ((Storyboard)FindResource("FadeIn")).Begin(this);
    }

    private void BeginFadeOut()
    {
        if (!IsVisible) return;
        _isFadingOut = true;

        var fadeOut = (Storyboard)FindResource("FadeOut");
        fadeOut.Completed -= OnFadeOutCompleted;
        fadeOut.Completed += OnFadeOutCompleted;
        fadeOut.Begin(this);
    }

    private void OnFadeOutCompleted(object? sender, EventArgs e)
    {
        ((Storyboard)FindResource("FadeOut")).Completed -= OnFadeOutCompleted;
        if (_isFadingOut)
            Hide();
    }
}
