using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using EDAI.Core.Interfaces;
using EDAI.UI.ViewModels;
using TreeView = System.Windows.Controls.TreeView;
using TreeViewItem = System.Windows.Controls.TreeViewItem;

namespace EDAI.UI.Views;

public partial class SnippetBrowserWindow : Window
{
    private readonly SnippetBrowserViewModel _viewModel;
    private readonly ISettingsRepository     _settingsRepo;

    public SnippetBrowserViewModel ViewModel => _viewModel;

    public SnippetBrowserWindow(SnippetBrowserViewModel viewModel, ISettingsRepository settingsRepo)
    {
        _viewModel    = viewModel;
        _settingsRepo = settingsRepo;

        InitializeComponent();
        DataContext = _viewModel;
    }

    public async Task ShowAndLoadAsync()
    {
        await _viewModel.LoadAsync();
        await ApplyWindowPositionAsync();
        Show();
        Activate();
    }

    public async Task ReloadAsync() => await _viewModel.LoadAsync();

    // ── Window lifetime ───────────────────────────────────────────────────────

    private void Window_Closing(object sender, CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
        _ = SaveWindowPositionAsync();
    }

    // ── Tree selection handlers ───────────────────────────────────────────────

    private void GlobalTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        _viewModel.SelectedItem = e.NewValue;
        if (e.NewValue is not null)
            ClearTreeSelection(SnippetTree);
    }

    private void SnippetTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        _viewModel.SelectedItem = e.NewValue;
        if (e.NewValue is not null)
            ClearTreeSelection(GlobalTree);
    }

    // ── Position persistence ──────────────────────────────────────────────────

    private async Task ApplyWindowPositionAsync()
    {
        var s = await _settingsRepo.GetAsync();
        if (s.SnippetBrowserLeft.HasValue)   Left   = s.SnippetBrowserLeft.Value;
        if (s.SnippetBrowserTop.HasValue)    Top    = s.SnippetBrowserTop.Value;
        if (s.SnippetBrowserWidth  > 0)      Width  = s.SnippetBrowserWidth;
        if (s.SnippetBrowserHeight > 0)      Height = s.SnippetBrowserHeight;
    }

    private async Task SaveWindowPositionAsync()
    {
        var s = await _settingsRepo.GetAsync();
        s.SnippetBrowserLeft   = Left;
        s.SnippetBrowserTop    = Top;
        s.SnippetBrowserWidth  = Width;
        s.SnippetBrowserHeight = Height;
        await _settingsRepo.SaveAsync(s);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static void ClearTreeSelection(TreeView tree)
    {
        foreach (var item in tree.Items)
        {
            if (tree.ItemContainerGenerator.ContainerFromItem(item) is TreeViewItem tvi)
                ClearItemSelection(tvi);
        }
    }

    private static void ClearItemSelection(TreeViewItem item)
    {
        item.IsSelected = false;
        foreach (var child in item.Items)
        {
            if (item.ItemContainerGenerator.ContainerFromItem(child) is TreeViewItem childTvi)
                ClearItemSelection(childTvi);
        }
    }
}
