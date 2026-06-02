using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
    private readonly SnippetBrowserWindow    _browser;
    private readonly SnippetManagerWindow    _manager;
    private readonly ISettingsRepository     _settingsRepo;

    private bool      _isStandalone         = false;
    private List<int> _scriptMatches        = [];
    private int       _scriptCurrentMatch   = -1;
    private bool      _scriptReplaceVisible = false;
    private int       _lastKnownCaretOffset = 0;

    public ScriptDesignerWindow(
        ScriptDesignerViewModel viewModel,
        SnippetBrowserWindow    browser,
        SnippetManagerWindow    manager,
        ISettingsRepository     settingsRepo)
    {
        _viewModel    = viewModel;
        _browser      = browser;
        _manager      = manager;
        _settingsRepo = settingsRepo;
        DataContext   = viewModel;
        InitializeComponent();

        // Wire browser callbacks
        _browser.ViewModel.InsertAtCursor = InsertCodeAtCaret;
        _browser.ViewModel.OpenManagerRequested = () =>
        {
            if (!_manager.IsVisible)
                _ = _manager.ShowAndLoadAsync();
            else
                _manager.Activate();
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

        // Track caret position so browser knows where to insert
        ScriptEditor.TextArea.Caret.PositionChanged += (_, _) =>
            _lastKnownCaretOffset = ScriptEditor.CaretOffset;

        // Two-way sync between editor and ViewModel
        ScriptEditor.TextChanged += (_, _) =>
        {
            if (_viewModel.ScriptText != ScriptEditor.Text)
                _viewModel.ScriptText = ScriptEditor.Text;
        };

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        await _viewModel.InitialiseAsync();

        ScriptEditor.Text = _viewModel.ScriptText;
        ScriptEditor.Focus();
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(ScriptDesignerViewModel.ScriptText)
            && ScriptEditor.Text != _viewModel.ScriptText)
        {
            ScriptEditor.Text = _viewModel.ScriptText;
        }
    }

    // ── Window setup helpers ──────────────────────────────────────────────────

    public void SetupStandalone() => _isStandalone = true;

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

    // ── OK / Cancel ───────────────────────────────────────────────────────────

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.CommitEventScript();
        if (_isStandalone) Close();
        else DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isStandalone) Close();
        else DialogResult = false;
    }

    public string? ResultScript   => DialogResult == true ? _viewModel.ResultScript   : null;
    public string? ResultTestJson => DialogResult == true ? _viewModel.ResultTestJson : null;

    // ── Browse Snippets / Open Manager ───────────────────────────────────────

    private async void OnBrowseSnippets(object sender, RoutedEventArgs e)
    {
        if (_browser.IsVisible)
        {
            _browser.Activate();
            return;
        }
        await _browser.ShowAndLoadAsync();
    }

    private async void OnOpenManager(object sender, RoutedEventArgs e)
    {
        if (_manager.IsVisible)
        {
            _manager.Activate();
            return;
        }
        await _manager.ShowAndLoadAsync();
    }

    private async void OnSaveAsSnippet(object sender, RoutedEventArgs e)
    {
        var code = ScriptEditor.SelectedText;
        if (string.IsNullOrWhiteSpace(code))
            code = ScriptEditor.Text;

        await _manager.OpenWithNewSnippetAsync(code);
    }

    // ── Insert code at caret (called by browser) ──────────────────────────────

    private void InsertCodeAtCaret(string code, string? className)
    {
        var targetOffset = Math.Max(0, Math.Min(_lastKnownCaretOffset, ScriptEditor.Document.TextLength));

        if (className is not null)
        {
            var before = ScriptEditor.Text;
            var after  = GlobalScriptInjector.InsertUsingStatic(before, className);
            if (after != before)
            {
                var addedChars = after.Length - before.Length;
                ScriptEditor.Text = after;
                targetOffset = Math.Max(0, Math.Min(targetOffset + addedChars, ScriptEditor.Document.TextLength));
            }
        }

        targetOffset = Math.Max(0, Math.Min(targetOffset, ScriptEditor.Document.TextLength));
        ScriptEditor.Document.Insert(targetOffset, code);
        ScriptEditor.CaretOffset = targetOffset + code.Length;
        ScriptEditor.Focus();
    }

    // ── Code formatting ───────────────────────────────────────────────────────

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

    // ── Script Find / Replace ─────────────────────────────────────────────────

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
    private void OnScriptSearchOptionsChanged(object sender, RoutedEventArgs e)  => UpdateScriptSearch();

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
}
