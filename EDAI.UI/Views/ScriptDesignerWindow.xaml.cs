using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Highlighting;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using EDAI.Core.Interfaces;
using EDAI.Core.Scripting;
using EDAI.UI.Services;
using EDAI.UI.ViewModels;

namespace EDAI.UI.Views;

public partial class ScriptDesignerWindow : Window
{
    private readonly ScriptDesignerViewModel _viewModel;
    private readonly CodeSnippetsViewModel _snippetsViewModel;
    private readonly ISettingsRepository _settingsRepo;
    private List<int> _scriptMatches = [];
    private int _scriptCurrentMatch = -1;
    private bool _scriptReplaceVisible = false;
    private List<int> _snippetMatches = [];
    private int _snippetCurrentMatch = -1;
    private bool _snippetReplaceVisible = false;
    private bool _snippetOverlayVisible = false;
    private bool _expandedEditorSyncing = false;

    // Prevents re-entrant ComboBox selection change handling
    private bool _switchingScript = false;

    public ScriptDesignerWindow(
        ScriptDesignerViewModel viewModel,
        CodeSnippetsViewModel snippetsViewModel,
        ISettingsRepository settingsRepo)
    {
        _viewModel         = viewModel;
        _snippetsViewModel = snippetsViewModel;
        _settingsRepo      = settingsRepo;
        DataContext        = viewModel;
        InitializeComponent();

        // Wire ViewModel delegates
        _viewModel.ShowConfirmation = (title, msg) =>
        {
            var r = MessageBox.Show(msg, title, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            return r == MessageBoxResult.Yes ? (bool?)true : r == MessageBoxResult.No ? false : null;
        };

        _viewModel.RequestScriptName = prompt =>
        {
            var dialog = new TextInputDialog(prompt) { Owner = this };
            return dialog.ShowDialog() == true ? dialog.InputText : null;
        };

        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var settings = Task.Run(() => _settingsRepo.GetAsync()).GetAwaiter().GetResult();
        Width  = settings.ScriptDesignerWidth  > 0 ? settings.ScriptDesignerWidth  : 960;
        Height = settings.ScriptDesignerHeight > 0 ? settings.ScriptDesignerHeight : 700;

        if (settings.ScriptDesignerLeft.HasValue && settings.ScriptDesignerTop.HasValue)
        {
            double left = settings.ScriptDesignerLeft.Value;
            double top  = settings.ScriptDesignerTop.Value;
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

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        ScriptEditor.SyntaxHighlighting = HighlightingManager.Instance.GetDefinition("C#");
        ScriptEditorHighlighting.ApplyToEditor(ScriptEditor);

        ExpandedSnippetEditor.SyntaxHighlighting = HighlightingManager.Instance.GetDefinition("C#");
        ScriptEditorHighlighting.ApplyToEditor(ExpandedSnippetEditor);
        ExpandedSnippetEditor.TextChanged += OnExpandedSnippetEditorTextChanged;

        var globalsRef = ScriptDesignerViewModel.BuildGlobalsReference();
        var headerOnly = ExtractGlobalsHeader(globalsRef);
        SnippetPanel.Initialize(_snippetsViewModel, headerOnly);
        SnippetPanel.EditorExpansionRequested += (_, _) => ShowSnippetOverlay();
        SnippetPanel.EditorCollapseRequested  += (_, _) => HideSnippetOverlay();
        SnippetPanel.EditorFindRequested      += (_, _) => OpenSnippetFindBar();

        WindowRootGrid.PreviewMouseDown += OnRootGridPreviewMouseDown;

        // Two-way sync between editor and ViewModel
        ScriptEditor.TextChanged += (_, _) =>
        {
            if (_viewModel.ScriptText != ScriptEditor.Text)
                _viewModel.ScriptText = ScriptEditor.Text;
        };

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        await _viewModel.InitialiseAsync();

        // Populate editor after init
        ScriptEditor.Text = _viewModel.ScriptText;

        // Sync ComboBox to current selection
        SyncScriptSelector();
        ScriptEditor.Focus();
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(ScriptDesignerViewModel.ScriptText)
            && ScriptEditor.Text != _viewModel.ScriptText)
        {
            ScriptEditor.Text = _viewModel.ScriptText;
        }
        if (args.PropertyName == nameof(ScriptDesignerViewModel.CurrentScript))
        {
            SyncScriptSelector();
        }
    }

    private void SyncScriptSelector()
    {
        _switchingScript = true;
        ScriptSelectorCombo.SelectedItem = _viewModel.CurrentScript;
        _switchingScript = false;
    }

    // ── Script selector ComboBox ─────────────────────────────────────────────

    private async void OnScriptSelectorChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_switchingScript) return;
        if (ScriptSelectorCombo.SelectedItem is not ScriptSelectorItem target) return;
        if (target == _viewModel.CurrentScript) return;

        _switchingScript = true;
        var ok = await _viewModel.TrySwitchToAsync(target);
        if (!ok)
            ScriptSelectorCombo.SelectedItem = _viewModel.CurrentScript; // revert
        _switchingScript = false;
    }

    // ── Window setup helpers ─────────────────────────────────────────────────

    public void SetupStandalone() => _viewModel.SetupStandalone();

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        _viewModel.CommitEventScript();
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
        settings.ScriptDesignerLeft   = left;
        settings.ScriptDesignerTop    = top;
        settings.ScriptDesignerWidth  = width;
        settings.ScriptDesignerHeight = height;
        await _settingsRepo.SaveAsync(settings);
    }

    // ── OK / Cancel ──────────────────────────────────────────────────────────

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.CommitEventScript();
        if (_viewModel.IsStandalone)
            Close();
        else
            DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.IsStandalone)
            Close();
        else
            DialogResult = false;
    }

    public string? ResultScript  => DialogResult == true ? _viewModel.ResultScript  : null;
    public string? ResultTestJson => DialogResult == true ? _viewModel.ResultTestJson : null;

    // ── Snippet editor overlay ───────────────────────────────────────────────

    private void ShowSnippetOverlay()
    {
        if (_snippetOverlayVisible) return;
        var smallEditor  = SnippetPanel.SnippetEditorElement;
        var transform    = smallEditor.TransformToAncestor(WindowRootGrid);
        var editorBottom = transform.Transform(new System.Windows.Point(0, smallEditor.ActualHeight)).Y;
        double centerX     = WindowRootGrid.ActualWidth  / 2;
        double centerY     = WindowRootGrid.ActualHeight / 2;
        double bottomMargin = Math.Max(0, WindowRootGrid.ActualHeight - editorBottom);
        SnippetExpandedOverlay.Margin = new Thickness(centerX, centerY, 0, bottomMargin);
        _expandedEditorSyncing = true;
        ExpandedSnippetEditor.Text = _snippetsViewModel.EditCode;
        _expandedEditorSyncing = false;
        SnippetExpandedOverlay.Visibility = Visibility.Visible;
        _snippetOverlayVisible = true;
        ExpandedSnippetEditor.Focus();
    }

    private void HideSnippetOverlay()
    {
        if (!_snippetOverlayVisible) return;
        CloseSnippetFindBar();
        SnippetExpandedOverlay.Visibility = Visibility.Collapsed;
        _snippetOverlayVisible = false;
    }

    private void OnRootGridPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!_snippetOverlayVisible) return;
        if (e.OriginalSource is DependencyObject src && !IsDescendantOf(src, SnippetExpandedOverlay))
            HideSnippetOverlay();
    }

    private static bool IsDescendantOf(DependencyObject child, DependencyObject parent)
    {
        var current = child;
        while (current != null)
        {
            if (current == parent) return true;
            current = VisualTreeHelper.GetParent(current);
        }
        return false;
    }

    private void OnExpandedSnippetEditorTextChanged(object? sender, EventArgs e)
    {
        if (_expandedEditorSyncing) return;
        _expandedEditorSyncing = true;
        _snippetsViewModel.EditCode = ExpandedSnippetEditor.Text;
        _expandedEditorSyncing = false;
    }

    // ── Code formatting ──────────────────────────────────────────────────────

    private void OnFormatCode(object sender, RoutedEventArgs e)
    {
        try
        {
            var tree      = CSharpSyntaxTree.ParseText(ScriptEditor.Text);
            var formatted = tree.GetRoot().NormalizeWhitespace().ToFullString();
            ScriptEditor.Text = formatted;
        }
        catch { }
    }

    private void OnFormatExpandedSnippet(object sender, RoutedEventArgs e)
    {
        try
        {
            var tree      = CSharpSyntaxTree.ParseText(ExpandedSnippetEditor.Text);
            var formatted = tree.GetRoot().NormalizeWhitespace().ToFullString();
            ExpandedSnippetEditor.Text = formatted;
        }
        catch { }
    }

    // ── Snippet Find / Replace ───────────────────────────────────────────────

    private void OnExpandedSnippetKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            OpenSnippetFindBar();
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            HideSnippetOverlay();
        }
    }

    private void OnOpenSnippetFindBar(object sender, RoutedEventArgs e) => OpenSnippetFindBar();

    private void OpenSnippetFindBar()
    {
        SnippetFindBar.Visibility = Visibility.Visible;
        SnippetFindBox.Focus();
        SnippetFindBox.SelectAll();
        UpdateSnippetSearch();
    }

    private void OnCloseSnippetFindBar(object sender, RoutedEventArgs e) => CloseSnippetFindBar();

    private void CloseSnippetFindBar()
    {
        SnippetFindBar.Visibility    = Visibility.Collapsed;
        SnippetReplaceRow.Visibility = Visibility.Collapsed;
        _snippetReplaceVisible = false;
        SnippetToggleReplaceButton.Content = "⊕";
        ExpandedSnippetEditor.Focus();
        ExpandedSnippetEditor.Select(0, 0);
    }

    private void OnSnippetToggleReplace(object sender, RoutedEventArgs e)
    {
        _snippetReplaceVisible = !_snippetReplaceVisible;
        SnippetReplaceRow.Visibility = _snippetReplaceVisible ? Visibility.Visible : Visibility.Collapsed;
        SnippetToggleReplaceButton.Content = _snippetReplaceVisible ? "⊖" : "⊕";
        if (_snippetReplaceVisible) SnippetReplaceBox.Focus();
    }

    private void OnSnippetFindTextChanged(object sender, TextChangedEventArgs e) => UpdateSnippetSearch();
    private void OnSnippetSearchOptionsChanged(object sender, RoutedEventArgs e) => UpdateSnippetSearch();

    private void UpdateSnippetSearch()
    {
        _snippetMatches.Clear();
        _snippetCurrentMatch = -1;
        var term = SnippetFindBox.Text;
        if (!string.IsNullOrEmpty(term))
        {
            var comparison = SnippetCaseSensitiveCheck.IsChecked == true
                ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            int pos = 0;
            while ((pos = ExpandedSnippetEditor.Text.IndexOf(term, pos, comparison)) >= 0)
            {
                _snippetMatches.Add(pos);
                pos += term.Length;
            }
            if (_snippetMatches.Count > 0) { _snippetCurrentMatch = 0; HighlightSnippetCurrent(); }
        }
        else
        {
            ExpandedSnippetEditor.Select(0, 0);
        }
        UpdateSnippetMatchLabel();
    }

    private void UpdateSnippetMatchLabel()
    {
        SnippetMatchCount.Text = _snippetMatches.Count == 0
            ? string.Empty
            : $"{_snippetCurrentMatch + 1} of {_snippetMatches.Count}";
    }

    private void HighlightSnippetCurrent()
    {
        if (_snippetCurrentMatch < 0 || _snippetCurrentMatch >= _snippetMatches.Count) return;
        var pos = _snippetMatches[_snippetCurrentMatch];
        ExpandedSnippetEditor.Select(pos, SnippetFindBox.Text.Length);
        ExpandedSnippetEditor.ScrollToLine(ExpandedSnippetEditor.Document.GetLineByOffset(pos).LineNumber);
        SnippetFindBox.Focus();
    }

    private void OnSnippetFindPrev(object? sender, RoutedEventArgs? e)
    {
        if (_snippetMatches.Count == 0) return;
        _snippetCurrentMatch = (_snippetCurrentMatch - 1 + _snippetMatches.Count) % _snippetMatches.Count;
        HighlightSnippetCurrent();
        UpdateSnippetMatchLabel();
    }

    private void OnSnippetFindNext(object? sender, RoutedEventArgs? e)
    {
        if (_snippetMatches.Count == 0) return;
        _snippetCurrentMatch = (_snippetCurrentMatch + 1) % _snippetMatches.Count;
        HighlightSnippetCurrent();
        UpdateSnippetMatchLabel();
    }

    private void OnSnippetFindBoxKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Return:
                e.Handled = true;
                if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) OnSnippetFindPrev(null, null);
                else OnSnippetFindNext(null, null);
                break;
            case Key.Escape:
                e.Handled = true;
                CloseSnippetFindBar();
                break;
        }
    }

    private void OnSnippetReplace(object sender, RoutedEventArgs e)
    {
        if (_snippetCurrentMatch < 0 || _snippetCurrentMatch >= _snippetMatches.Count) return;
        var text    = ExpandedSnippetEditor.Text;
        int pos     = _snippetMatches[_snippetCurrentMatch];
        var newText = text.Remove(pos, SnippetFindBox.Text.Length).Insert(pos, SnippetReplaceBox.Text);
        ExpandedSnippetEditor.Text = newText;
        UpdateSnippetSearch();
    }

    private void OnSnippetReplaceAll(object sender, RoutedEventArgs e)
    {
        var comparison = SnippetCaseSensitiveCheck.IsChecked == true
            ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var newText = ExpandedSnippetEditor.Text.Replace(SnippetFindBox.Text, SnippetReplaceBox.Text, comparison);
        if (newText != ExpandedSnippetEditor.Text) ExpandedSnippetEditor.Text = newText;
        UpdateSnippetSearch();
    }

    // ── Find / Replace ───────────────────────────────────────────────────────

    private void OnScriptEditorKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            OpenScriptFindBar();
        }
    }

    private void OnOpenScriptFindBar(object sender, RoutedEventArgs e) => OpenScriptFindBar();

    private void OpenScriptFindBar()
    {
        ScriptFindBar.Visibility = Visibility.Visible;
        ScriptFindBox.Focus();
        ScriptFindBox.SelectAll();
        UpdateScriptSearch();
    }

    private void OnCloseScriptFindBar(object sender, RoutedEventArgs e) => CloseScriptFindBar();

    private void CloseScriptFindBar()
    {
        ScriptFindBar.Visibility    = Visibility.Collapsed;
        ScriptReplaceRow.Visibility = Visibility.Collapsed;
        _scriptReplaceVisible = false;
        ScriptToggleReplaceButton.Content = "⊕";
        ScriptEditor.Focus();
        ScriptEditor.Select(0, 0);
    }

    private void OnScriptToggleReplace(object sender, RoutedEventArgs e)
    {
        _scriptReplaceVisible = !_scriptReplaceVisible;
        ScriptReplaceRow.Visibility = _scriptReplaceVisible ? Visibility.Visible : Visibility.Collapsed;
        ScriptToggleReplaceButton.Content = _scriptReplaceVisible ? "⊖" : "⊕";
        if (_scriptReplaceVisible) ScriptReplaceBox.Focus();
    }

    private void OnScriptFindTextChanged(object sender, TextChangedEventArgs e) => UpdateScriptSearch();
    private void OnScriptSearchOptionsChanged(object sender, RoutedEventArgs e) => UpdateScriptSearch();

    private void UpdateScriptSearch()
    {
        _scriptMatches.Clear();
        _scriptCurrentMatch = -1;
        var term = ScriptFindBox.Text;
        if (!string.IsNullOrEmpty(term))
        {
            var comparison = ScriptCaseSensitiveCheck.IsChecked == true
                ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            int pos = 0;
            while ((pos = ScriptEditor.Text.IndexOf(term, pos, comparison)) >= 0)
            {
                _scriptMatches.Add(pos);
                pos += term.Length;
            }
            if (_scriptMatches.Count > 0) { _scriptCurrentMatch = 0; HighlightScriptCurrent(); }
        }
        else
        {
            ScriptEditor.Select(0, 0);
        }
        UpdateScriptMatchLabel();
    }

    private void UpdateScriptMatchLabel()
    {
        ScriptMatchCount.Text = _scriptMatches.Count == 0
            ? string.Empty
            : $"{_scriptCurrentMatch + 1} of {_scriptMatches.Count}";
    }

    private void HighlightScriptCurrent()
    {
        if (_scriptCurrentMatch < 0 || _scriptCurrentMatch >= _scriptMatches.Count) return;
        var pos = _scriptMatches[_scriptCurrentMatch];
        ScriptEditor.Select(pos, ScriptFindBox.Text.Length);
        ScriptEditor.ScrollToLine(ScriptEditor.Document.GetLineByOffset(pos).LineNumber);
        ScriptFindBox.Focus();
    }

    private void OnScriptFindPrev(object? sender, RoutedEventArgs? e)
    {
        if (_scriptMatches.Count == 0) return;
        _scriptCurrentMatch = (_scriptCurrentMatch - 1 + _scriptMatches.Count) % _scriptMatches.Count;
        HighlightScriptCurrent();
        UpdateScriptMatchLabel();
    }

    private void OnScriptFindNext(object? sender, RoutedEventArgs? e)
    {
        if (_scriptMatches.Count == 0) return;
        _scriptCurrentMatch = (_scriptCurrentMatch + 1) % _scriptMatches.Count;
        HighlightScriptCurrent();
        UpdateScriptMatchLabel();
    }

    private void OnScriptFindBoxKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Return:
                e.Handled = true;
                if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) OnScriptFindPrev(null, null);
                else OnScriptFindNext(null, null);
                break;
            case Key.Escape:
                e.Handled = true;
                CloseScriptFindBar();
                break;
        }
    }

    private void OnScriptReplace(object sender, RoutedEventArgs e)
    {
        if (_scriptCurrentMatch < 0 || _scriptCurrentMatch >= _scriptMatches.Count) return;
        var text    = ScriptEditor.Text;
        int pos     = _scriptMatches[_scriptCurrentMatch];
        var newText = text.Remove(pos, ScriptFindBox.Text.Length).Insert(pos, ScriptReplaceBox.Text);
        ScriptEditor.Text = newText;
        UpdateScriptSearch();
    }

    private void OnScriptReplaceAll(object sender, RoutedEventArgs e)
    {
        var comparison = ScriptCaseSensitiveCheck.IsChecked == true
            ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var newText = ScriptEditor.Text.Replace(ScriptFindBox.Text, ScriptReplaceBox.Text, comparison);
        if (newText != ScriptEditor.Text) ScriptEditor.Text = newText;
        UpdateScriptSearch();
    }

    // ── Drag-drop from snippets ──────────────────────────────────────────────

    private void OnScriptEditorDragOver(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetData(typeof(CodeSnippetItemViewModel)) is CodeSnippetItemViewModel s && s.IsSeparator)
        {
            e.Effects = System.Windows.DragDropEffects.None;
            e.Handled = true;
            return;
        }
        var pos = e.GetPosition(ScriptEditor);
        var offset = GetOffsetFromPoint(pos);
        if (offset >= 0) { ScriptEditor.CaretOffset = offset; ScriptEditor.Focus(); }
        e.Effects = System.Windows.DragDropEffects.Copy;
        e.Handled = true;
    }

    private int GetOffsetFromPoint(System.Windows.Point point)
    {
        var textViewPosition = ScriptEditor.GetPositionFromPoint(point);
        if (!textViewPosition.HasValue) return ScriptEditor.CaretOffset;
        try
        {
            var offset = ScriptEditor.Document.GetOffset(textViewPosition.Value.Line, textViewPosition.Value.Column);
            return Math.Max(0, Math.Min(offset, ScriptEditor.Document.TextLength));
        }
        catch { return ScriptEditor.CaretOffset; }
    }

    private void OnSnippetDropped(object sender, System.Windows.DragEventArgs e)
    {
        string? code = null;

        if (e.Data.GetData(typeof(CodeSnippetItemViewModel)) is CodeSnippetItemViewModel snippet)
        {
            if (snippet.IsSeparator) return;
            code = snippet.Code;
        }
        else if (e.Data.GetDataPresent(System.Windows.DataFormats.Text))
        {
            code = (string)e.Data.GetData(System.Windows.DataFormats.Text);
        }

        if (string.IsNullOrEmpty(code)) return;

        ScriptEditor.Document.Insert(ScriptEditor.CaretOffset, code);
        e.Handled = true;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static string ExtractGlobalsHeader(string globalsRef)
    {
        var lines  = globalsRef.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
        var result = new System.Text.StringBuilder();
        foreach (var line in lines)
        {
            if (line.Contains("Process scripts only")) break;
            result.AppendLine(line);
        }
        return result.ToString().TrimEnd();
    }
}
