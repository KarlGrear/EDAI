using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Highlighting;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using EDAI.Core.Interfaces;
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
    private bool _snippetOverlayVisible = false;
    private bool _expandedEditorSyncing = false;

    public ScriptDesignerWindow(ScriptDesignerViewModel viewModel, CodeSnippetsViewModel snippetsViewModel, ISettingsRepository settingsRepo)
    {
        _viewModel           = viewModel;
        _snippetsViewModel   = snippetsViewModel;
        _settingsRepo        = settingsRepo;
        DataContext          = viewModel;
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        ScriptEditor.SyntaxHighlighting = HighlightingManager.Instance.GetDefinition("C#");
        ScriptEditorHighlighting.ApplyToEditor(ScriptEditor);

        ExpandedSnippetEditor.SyntaxHighlighting = HighlightingManager.Instance.GetDefinition("C#");
        ScriptEditorHighlighting.ApplyToEditor(ExpandedSnippetEditor);
        ExpandedSnippetEditor.TextChanged += OnExpandedSnippetEditorTextChanged;

        ScriptEditor.Text = _viewModel.ScriptText;

        var globalsRef = ScriptDesignerViewModel.BuildGlobalsReference();
        var headerOnly = ExtractGlobalsHeader(globalsRef);
        SnippetPanel.Initialize(_snippetsViewModel, headerOnly);
        SnippetPanel.EditorExpansionRequested += (_, _) => ShowSnippetOverlay();
        SnippetPanel.EditorCollapseRequested  += (_, _) => HideSnippetOverlay();

        ScriptEditor.TextChanged += (_, _) => _viewModel.ScriptText = ScriptEditor.Text;

        _viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ScriptDesignerViewModel.ScriptText)
                && ScriptEditor.Text != _viewModel.ScriptText)
            {
                ScriptEditor.Text = _viewModel.ScriptText;
            }
        };

        var settings = await _settingsRepo.GetAsync();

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

            bool onScreen = left + 100 <= vRight  && left + Width  >= vLeft
                         && top  + 50  <= vBottom && top  + Height >= vTop;

            if (onScreen)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = left;
                Top  = top;
            }
        }

        ScriptEditor.Focus();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        SavePositionAsync();
    }

    private async void SavePositionAsync()
    {
        var settings = await _settingsRepo.GetAsync();
        settings.ScriptDesignerLeft   = Left;
        settings.ScriptDesignerTop    = Top;
        settings.ScriptDesignerWidth  = ActualWidth;
        settings.ScriptDesignerHeight = ActualHeight;
        await _settingsRepo.SaveAsync(settings);
    }

    // ── Snippet editor overlay ───────────────────────────────────────────────

    private void ShowSnippetOverlay()
    {
        if (_snippetOverlayVisible) return;

        // Get the bottom of the small SnippetEditor in WindowRootGrid coordinates.
        var smallEditor = SnippetPanel.SnippetEditorElement;
        var transform = smallEditor.TransformToAncestor(WindowRootGrid);
        var editorBottom = transform.Transform(new System.Windows.Point(0, smallEditor.ActualHeight)).Y;

        // Overlay spans from window center (top-left) to editor bottom / grid right edge.
        double centerX = WindowRootGrid.ActualWidth  / 2;
        double centerY = WindowRootGrid.ActualHeight / 2;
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
        SnippetExpandedOverlay.Visibility = Visibility.Collapsed;
        _snippetOverlayVisible = false;
    }

    private void OnExpandedSnippetEditorTextChanged(object? sender, EventArgs e)
    {
        if (_expandedEditorSyncing) return;
        _expandedEditorSyncing = true;
        _snippetsViewModel.EditCode = ExpandedSnippetEditor.Text;
        _expandedEditorSyncing = false;
    }

    /// <summary>
    /// Prepares the window for standalone (non-dialog) use from the main toolbar.
    /// Must be called before Show() — not ShowDialog().
    /// </summary>
    public void SetupStandalone() => _viewModel.SetupStandalone();

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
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

    /// <summary>Returns the script text if OK was clicked; null if cancelled.</summary>
    public string? ResultScript => DialogResult == true ? _viewModel.ScriptText : null;

    /// <summary>Returns the test trigger JSON if OK was clicked; null if cancelled.</summary>
    public string? ResultTestJson => DialogResult == true ? _viewModel.TestTriggerJson : null;

    private void OnFormatCode(object sender, RoutedEventArgs e)
    {
        try
        {
            var tree = CSharpSyntaxTree.ParseText(ScriptEditor.Text);
            var root = tree.GetRoot();
            var formatted = root.NormalizeWhitespace().ToFullString();
            ScriptEditor.Text = formatted;
        }
        catch
        {
            // Silently fail if formatting doesn't work
        }
    }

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
        ScriptFindBar.Visibility = Visibility.Collapsed;
        ScriptReplaceRow.Visibility = Visibility.Collapsed;
        _scriptReplaceVisible = false;
        ScriptToggleReplaceButton.Content = "⊕";
        ScriptEditor.Focus();
        ScriptEditor.Select(0, 0); // Clear any selection highlights
    }

    private void OnScriptToggleReplace(object sender, RoutedEventArgs e)
    {
        _scriptReplaceVisible = !_scriptReplaceVisible;
        ScriptReplaceRow.Visibility = _scriptReplaceVisible ? Visibility.Visible : Visibility.Collapsed;
        ScriptToggleReplaceButton.Content = _scriptReplaceVisible ? "⊖" : "⊕";
        if (_scriptReplaceVisible)
            ScriptReplaceBox.Focus();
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
                ? StringComparison.Ordinal
                : StringComparison.OrdinalIgnoreCase;
            int pos = 0;
            while ((pos = ScriptEditor.Text.IndexOf(term, pos, comparison)) >= 0)
            {
                _scriptMatches.Add(pos);
                pos += term.Length;
            }

            if (_scriptMatches.Count > 0)
            {
                _scriptCurrentMatch = 0;
                HighlightScriptCurrent();
            }
        }
        else
        {
            // Clear selection when search term is empty
            ScriptEditor.Select(0, 0);
        }

        UpdateScriptMatchLabel();
    }

    private void UpdateScriptMatchLabel()
    {
        if (_scriptMatches.Count == 0)
            ScriptMatchCount.Text = string.Empty;
        else
            ScriptMatchCount.Text = $"{_scriptCurrentMatch + 1} of {_scriptMatches.Count}";
    }

    private void HighlightScriptCurrent()
    {
        if (_scriptCurrentMatch < 0 || _scriptCurrentMatch >= _scriptMatches.Count)
            return;

        var matchPos = _scriptMatches[_scriptCurrentMatch];
        var matchLen = ScriptFindBox.Text.Length;

        ScriptEditor.Select(matchPos, matchLen);
        ScriptEditor.ScrollToLine(ScriptEditor.Document.GetLineByOffset(matchPos).LineNumber);
        ScriptFindBox.Focus();
    }

    private void OnScriptFindPrev(object sender, RoutedEventArgs e)
    {
        if (_scriptMatches.Count == 0) return;
        _scriptCurrentMatch = (_scriptCurrentMatch - 1 + _scriptMatches.Count) % _scriptMatches.Count;
        HighlightScriptCurrent();
        UpdateScriptMatchLabel();
    }

    private void OnScriptFindNext(object sender, RoutedEventArgs e)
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
                if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
                    OnScriptFindPrev(null, null);
                else
                    OnScriptFindNext(null, null);
                break;
            case Key.Escape:
                e.Handled = true;
                CloseScriptFindBar();
                break;
        }
    }

    private void OnScriptReplace(object sender, RoutedEventArgs e)
    {
        if (_scriptCurrentMatch < 0 || _scriptCurrentMatch >= _scriptMatches.Count)
            return;

        var text = ScriptEditor.Text;
        int pos = _scriptMatches[_scriptCurrentMatch];
        var newText = text.Remove(pos, ScriptFindBox.Text.Length).Insert(pos, ScriptReplaceBox.Text);
        ScriptEditor.Text = newText;
        UpdateScriptSearch();
    }

    private void OnScriptReplaceAll(object sender, RoutedEventArgs e)
    {
        var comparison = ScriptCaseSensitiveCheck.IsChecked == true
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;

        var newText = ScriptEditor.Text.Replace(ScriptFindBox.Text, ScriptReplaceBox.Text, comparison);
        if (newText != ScriptEditor.Text)
            ScriptEditor.Text = newText;

        UpdateScriptSearch();
    }

    private static string ExtractGlobalsHeader(string globalsRef)
    {
        var lines = globalsRef.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
        var result = new System.Text.StringBuilder();

        foreach (var line in lines)
        {
            if (line.Contains("Process scripts only"))
                break;
            result.AppendLine(line);
        }

        return result.ToString().TrimEnd();
    }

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
        if (offset >= 0)
        {
            ScriptEditor.CaretOffset = offset;
            ScriptEditor.Focus();
        }
        e.Effects = System.Windows.DragDropEffects.Copy;
        e.Handled = true;
    }

    private int GetOffsetFromPoint(System.Windows.Point point)
    {
        var line = ScriptEditor.Document.GetLineByNumber(1);
        if (line == null) return 0;

        var textViewPosition = ScriptEditor.GetPositionFromPoint(point);
        if (!textViewPosition.HasValue) return ScriptEditor.CaretOffset;

        try
        {
            var offset = ScriptEditor.Document.GetOffset(textViewPosition.Value.Line, textViewPosition.Value.Column);
            return Math.Max(0, Math.Min(offset, ScriptEditor.Document.TextLength));
        }
        catch
        {
            return ScriptEditor.CaretOffset;
        }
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
}
