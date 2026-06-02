using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ICSharpCode.AvalonEdit.Highlighting;
using EDAI.Core.Interfaces;
using EDAI.UI.Services;
using EDAI.UI.ViewModels;
using TreeView = System.Windows.Controls.TreeView;
using TreeViewItem = System.Windows.Controls.TreeViewItem;

namespace EDAI.UI.Views;

public partial class SnippetManagerWindow : Window
{
    private readonly SnippetManagerViewModel _viewModel;
    private readonly ISettingsRepository     _settingsRepo;
    private bool _updatingEditor;

    public SnippetManagerViewModel ViewModel => _viewModel;

    public SnippetManagerWindow(SnippetManagerViewModel viewModel, ISettingsRepository settingsRepo)
    {
        _viewModel    = viewModel;
        _settingsRepo = settingsRepo;

        InitializeComponent();
        DataContext = _viewModel;

        _viewModel.ShowConfirmation = (title, msg) =>
        {
            var r = MessageBox.Show(msg, title, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            return r == MessageBoxResult.Yes ? (bool?)true : r == MessageBoxResult.No ? false : null;
        };

        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
    }

    public async Task ShowAndLoadAsync()
    {
        await _viewModel.LoadAsync();
        Show();
        Activate();
    }

    // Called from ScriptDesignerWindow — open manager focused on a new snippet.
    public async Task OpenWithNewSnippetAsync(string code)
    {
        await _viewModel.PrepareNewSnippetAsync(code);
        Show();
        Activate();
        SyncSnippetEditorFromVm();
        SnippetEditor.Focus();
    }

    // ── Window lifetime ───────────────────────────────────────────────────────

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var s = Task.Run(() => _settingsRepo.GetAsync()).GetAwaiter().GetResult();
        if (s.SnippetManagerWidth  > 0) Width  = s.SnippetManagerWidth;
        if (s.SnippetManagerHeight > 0) Height = s.SnippetManagerHeight;

        if (s.SnippetManagerLeft.HasValue && s.SnippetManagerTop.HasValue)
        {
            double left = s.SnippetManagerLeft.Value;
            double top  = s.SnippetManagerTop.Value;
            double vLeft  = SystemParameters.VirtualScreenLeft;
            double vTop   = SystemParameters.VirtualScreenTop;
            double vRight  = vLeft + SystemParameters.VirtualScreenWidth;
            double vBottom = vTop  + SystemParameters.VirtualScreenHeight;
            if (Math.Min(left + Width, vRight) - Math.Max(left, vLeft)  >= 100 &&
                Math.Min(top + Height, vBottom) - Math.Max(top, vTop)   >= 50)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = left;
                Top  = top;
            }
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var csharp = HighlightingManager.Instance.GetDefinition("C#");
        GlobalEditor.SyntaxHighlighting = csharp;
        SnippetEditor.SyntaxHighlighting = csharp;
        ScriptEditorHighlighting.ApplyToEditor(GlobalEditor);
        ScriptEditorHighlighting.ApplyToEditor(SnippetEditor);

        GlobalEditor.TextChanged  += GlobalEditor_TextChanged;
        SnippetEditor.TextChanged += SnippetEditor_TextChanged;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void Window_Closing(object sender, CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
        _ = SaveWindowPositionAsync();
    }

    // ── Editor ↔ ViewModel sync ───────────────────────────────────────────────

    private void GlobalEditor_TextChanged(object? sender, EventArgs e)
    {
        if (_updatingEditor) return;
        _viewModel.GlobalScript = GlobalEditor.Text;
    }

    private void SnippetEditor_TextChanged(object? sender, EventArgs e)
    {
        if (_updatingEditor) return;
        _viewModel.SnippetCode = SnippetEditor.Text;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SnippetManagerViewModel.GlobalScript))
            SyncGlobalEditorFromVm();
        if (e.PropertyName == nameof(SnippetManagerViewModel.SnippetCode))
            SyncSnippetEditorFromVm();
    }

    private void SyncGlobalEditorFromVm()
    {
        if (GlobalEditor.Text == _viewModel.GlobalScript) return;
        _updatingEditor = true;
        GlobalEditor.Text = _viewModel.GlobalScript;
        _updatingEditor = false;
    }

    private void SyncSnippetEditorFromVm()
    {
        if (SnippetEditor.Text == _viewModel.SnippetCode) return;
        _updatingEditor = true;
        SnippetEditor.Text = _viewModel.SnippetCode;
        _updatingEditor = false;
    }

    // ── Left panel selection handlers ─────────────────────────────────────────

    private async void GlobalList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count == 0) return;
        if (e.AddedItems[0] is not GlobalScriptManagerItem item) return;

        // Deselect snippet tree
        ClearTreeSelection(SnippetTree);

        await _viewModel.SelectGlobalAsync(item);
        SyncGlobalEditorFromVm();
        GlobalEditor.Focus();
    }

    private async void SnippetTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is not SnippetManagerLeafItem item) return;

        // Deselect global list
        GlobalList.SelectedItem = null;

        await _viewModel.SelectSnippetAsync(item);
        SyncSnippetEditorFromVm();
        SnippetEditor.Focus();
    }

    // ── Position persistence ──────────────────────────────────────────────────

    private async Task SaveWindowPositionAsync()
    {
        var s = await _settingsRepo.GetAsync();
        s.SnippetManagerLeft   = Left;
        s.SnippetManagerTop    = Top;
        s.SnippetManagerWidth  = Width;
        s.SnippetManagerHeight = Height;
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
