using System.Collections.Specialized;
using System.Windows;
using System.Windows.Input;
using EDAI.UI.ViewModels;

namespace EDAI.UI.Views;

public partial class NotificationOverlayWindow : Window
{
    // Bottom-right anchor point — window grows upward/leftward from here.
    private double _anchorRight;
    private double _anchorBottom;

    public event EventHandler? AnchorMoved;

    // Computed from actual position — only valid after window is shown and laid out.
    public double AnchorRight  => Left + ActualWidth;
    public double AnchorBottom => Top  + ActualHeight;

    public NotificationOverlayWindow(NotificationOverlayViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        viewModel.Items.CollectionChanged += OnItemsChanged;
    }

    public void SetAnchor(double anchorRight, double anchorBottom)
    {
        _anchorRight  = anchorRight;
        _anchorBottom = anchorBottom;
        UpdatePosition();
    }

    private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e) => UpdatePosition();

    private void OnDragHandleMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        try { DragMove(); } catch { }
        // Update stored anchor to reflect dragged position so UpdatePosition doesn't revert it.
        _anchorRight  = Left + ActualWidth;
        _anchorBottom = Top  + ActualHeight;
        AnchorMoved?.Invoke(this, EventArgs.Empty);
    }

    private void UpdatePosition()
    {
        if (_anchorRight == 0 && _anchorBottom == 0) return;
        Left = _anchorRight  - ActualWidth;
        Top  = _anchorBottom - ActualHeight;
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        var vm = (NotificationOverlayViewModel)DataContext;
        if (vm.Items.Count == 0)
            Hide();
        // Show() is called by NotificationOverlayService after layout and positioning.
    }
}
