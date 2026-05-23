using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using EDAI.UI.Services;

namespace EDAI.UI.Controls;

public partial class JsonTextBox : UserControl
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(JsonTextBox),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty HintTextProperty =
        DependencyProperty.Register(nameof(HintText), typeof(string), typeof(JsonTextBox),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty AcceptsReturnProperty =
        DependencyProperty.Register(nameof(AcceptsReturn), typeof(bool), typeof(JsonTextBox),
            new PropertyMetadata(true));

    public static readonly DependencyProperty TextWrappingProperty =
        DependencyProperty.Register(nameof(TextWrapping), typeof(TextWrapping), typeof(JsonTextBox),
            new PropertyMetadata(TextWrapping.Wrap));

    public static readonly DependencyProperty VerticalScrollBarVisibilityProperty =
        DependencyProperty.Register(nameof(VerticalScrollBarVisibility), typeof(ScrollBarVisibility), typeof(JsonTextBox),
            new PropertyMetadata(ScrollBarVisibility.Auto));

    public static readonly DependencyProperty HorizontalScrollBarVisibilityProperty =
        DependencyProperty.Register(nameof(HorizontalScrollBarVisibility), typeof(ScrollBarVisibility), typeof(JsonTextBox),
            new PropertyMetadata(ScrollBarVisibility.Disabled));

    public static readonly RoutedCommand OpenFindBarCommand = new();

    private List<int> _matches = [];
    private int _currentMatch = -1;
    private bool _replaceVisible = false;
    private AdornerLayer? _adornerLayer;
    private MatchHighlightAdorner? _highlightAdorner;

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string HintText
    {
        get => (string)GetValue(HintTextProperty);
        set => SetValue(HintTextProperty, value);
    }

    public bool AcceptsReturn
    {
        get => (bool)GetValue(AcceptsReturnProperty);
        set => SetValue(AcceptsReturnProperty, value);
    }

    public TextWrapping TextWrapping
    {
        get => (TextWrapping)GetValue(TextWrappingProperty);
        set => SetValue(TextWrappingProperty, value);
    }

    public ScrollBarVisibility VerticalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(VerticalScrollBarVisibilityProperty);
        set => SetValue(VerticalScrollBarVisibilityProperty, value);
    }

    public ScrollBarVisibility HorizontalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(HorizontalScrollBarVisibilityProperty);
        set => SetValue(HorizontalScrollBarVisibilityProperty, value);
    }

    public JsonTextBox()
    {
        InitializeComponent();

        Validation.AddErrorHandler(this, (_, e) =>
        {
            var expr = PART_TextBox.GetBindingExpression(System.Windows.Controls.TextBox.TextProperty);
            if (expr is null) return;
            if (e.Action == ValidationErrorEventAction.Added)
                Validation.MarkInvalid(expr, e.Error);
            else
                Validation.ClearInvalid(expr);
        });

        CommandBindings.Add(new CommandBinding(OpenFindBarCommand, (_, _) => OpenFindBar()));
    }

    private void OnFormatJson(object sender, RoutedEventArgs e)
    {
        var f = JsonFormatHelper.TryFormat(Text);
        if (f is null) return;
        Text = f;
        GetBindingExpression(TextProperty)?.UpdateSource();
    }

    private void OnOpenFindReplace(object sender, RoutedEventArgs e) => OpenFindBar();

    private void OpenFindBar()
    {
        FindBar.Visibility = Visibility.Visible;
        FindBox.Focus();
        FindBox.SelectAll();
        UpdateSearch();
    }

    private void OnCloseFindBar(object sender, RoutedEventArgs e) => CloseFindBar();

    private void CloseFindBar()
    {
        FindBar.Visibility = Visibility.Collapsed;
        ReplaceRow.Visibility = Visibility.Collapsed;
        _replaceVisible = false;
        ToggleReplaceButton.Content = "⊕";
        RemoveHighlightAdorner();
        PART_TextBox.Focus();
        PART_TextBox.Select(0, 0); // Clear any selection highlights
    }

    private void RemoveHighlightAdorner()
    {
        if (_highlightAdorner != null && _adornerLayer != null)
        {
            _adornerLayer.Remove(_highlightAdorner);
            _highlightAdorner = null;
        }
    }

    private void UpdateHighlightAdorner()
    {
        RemoveHighlightAdorner();

        if (_matches.Count > 0 && !string.IsNullOrEmpty(FindBox.Text))
        {
            _adornerLayer = AdornerLayer.GetAdornerLayer(PART_TextBox);
            if (_adornerLayer != null)
            {
                _highlightAdorner = new MatchHighlightAdorner(PART_TextBox, _matches, _currentMatch, FindBox.Text);
                _adornerLayer.Add(_highlightAdorner);
            }
        }
    }

    private void OnToggleReplace(object sender, RoutedEventArgs e)
    {
        _replaceVisible = !_replaceVisible;
        ReplaceRow.Visibility = _replaceVisible ? Visibility.Visible : Visibility.Collapsed;
        ToggleReplaceButton.Content = _replaceVisible ? "⊖" : "⊕";
        if (_replaceVisible)
            ReplaceBox.Focus();
    }

    private void OnFindTextChanged(object sender, TextChangedEventArgs e) => UpdateSearch();

    private void OnSearchOptionsChanged(object sender, RoutedEventArgs e) => UpdateSearch();

    private void UpdateSearch()
    {
        _matches.Clear();
        _currentMatch = -1;
        var term = FindBox.Text;

        if (!string.IsNullOrEmpty(term))
        {
            var comparison = CaseSensitiveCheck.IsChecked == true
                ? StringComparison.Ordinal
                : StringComparison.OrdinalIgnoreCase;
            int pos = 0;
            while ((pos = PART_TextBox.Text.IndexOf(term, pos, comparison)) >= 0)
            {
                _matches.Add(pos);
                pos += term.Length;
            }

            if (_matches.Count > 0)
            {
                _currentMatch = 0;
                HighlightCurrent();
            }
        }
        else
        {
            // Clear selection when search term is empty
            PART_TextBox.Select(0, 0);
        }

        UpdateMatchLabel();
        UpdateHighlightAdorner();
    }

    private void UpdateMatchLabel()
    {
        if (_matches.Count == 0)
            MatchCount.Text = string.Empty;
        else
            MatchCount.Text = $"{_currentMatch + 1} of {_matches.Count}";
    }

    private void HighlightCurrent()
    {
        if (_currentMatch < 0 || _currentMatch >= _matches.Count)
            return;

        PART_TextBox.Select(_matches[_currentMatch], FindBox.Text.Length);

        int lineIndex = PART_TextBox.GetLineIndexFromCharacterIndex(_matches[_currentMatch]);
        PART_TextBox.ScrollToLine(lineIndex);

        // Keep focus on the Find box
        FindBox.Focus();
    }

    private void OnFindPrev(object? sender, RoutedEventArgs? e)
    {
        if (_matches.Count == 0) return;
        _currentMatch = (_currentMatch - 1 + _matches.Count) % _matches.Count;
        HighlightCurrent();
        UpdateMatchLabel();
        UpdateHighlightAdorner();
    }

    private void OnFindNext(object? sender, RoutedEventArgs? e)
    {
        if (_matches.Count == 0) return;
        _currentMatch = (_currentMatch + 1) % _matches.Count;
        HighlightCurrent();
        UpdateMatchLabel();
        UpdateHighlightAdorner();
    }

    private void OnTextBoxKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            OpenFindBar();
        }
    }

    private void OnFindBoxKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Return:
                e.Handled = true;
                if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
                    OnFindPrev(null, null);
                else
                    OnFindNext(null, null);
                break;
            case Key.Escape:
                e.Handled = true;
                CloseFindBar();
                break;
        }
    }

    private void OnReplace(object sender, RoutedEventArgs e)
    {
        if (_currentMatch < 0 || _currentMatch >= _matches.Count)
            return;

        var text = PART_TextBox.Text;
        int pos = _matches[_currentMatch];
        var newText = text.Remove(pos, FindBox.Text.Length).Insert(pos, ReplaceBox.Text);
        Text = newText;
        GetBindingExpression(TextProperty)?.UpdateSource();
        UpdateSearch();
    }

    private void OnReplaceAll(object sender, RoutedEventArgs e)
    {
        var comparison = CaseSensitiveCheck.IsChecked == true
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;

        var newText = PART_TextBox.Text.Replace(FindBox.Text, ReplaceBox.Text,
            comparison);

        if (newText != PART_TextBox.Text)
        {
            Text = newText;
            GetBindingExpression(TextProperty)?.UpdateSource();
        }

        UpdateSearch();
    }
}

/// <summary>
/// Adorner that highlights all matches in a TextBox, with the current match in a different color.
/// </summary>
internal class MatchHighlightAdorner : Adorner
{
    private readonly List<int> _matches;
    private readonly int _currentMatchIndex;
    private readonly string _matchText;
    private readonly System.Windows.Controls.TextBox _textBox;

    // Colors: light orange for non-current, bright orange for current
    private static readonly SolidColorBrush NonCurrentBrush = new(System.Windows.Media.Color.FromArgb(80, 255, 165, 0));
    private static readonly SolidColorBrush CurrentBrush = new(System.Windows.Media.Color.FromArgb(180, 255, 140, 0));

    public MatchHighlightAdorner(System.Windows.Controls.TextBox adornedElement, List<int> matches, int currentMatchIndex, string matchText)
        : base(adornedElement)
    {
        _textBox = adornedElement;
        _matches = new List<int>(matches);
        _currentMatchIndex = currentMatchIndex;
        _matchText = matchText;
        IsHitTestVisible = false;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (_matches.Count == 0) return;

        try
        {
            foreach (var (idx, matchPos) in _matches.Select((pos, i) => (i, pos)))
            {
                var startRect = _textBox.GetRectFromCharacterIndex(matchPos, false);
                if (startRect.IsEmpty) continue;

                var endPos = Math.Min(matchPos + _matchText.Length, _textBox.Text.Length);
                var endRect = _textBox.GetRectFromCharacterIndex(endPos, false);

                var highlightWidth = endRect.IsEmpty ? _matchText.Length * (startRect.Width / Math.Max(1, _matchText.Length)) : endRect.Left - startRect.Left;
                if (highlightWidth <= 0) continue;

                var highlightRect = new Rect(startRect.Left, startRect.Top, highlightWidth, startRect.Height);
                var brush = idx == _currentMatchIndex ? CurrentBrush : NonCurrentBrush;
                drawingContext.DrawRectangle(brush, null, highlightRect);
            }
        }
        catch
        {
            // Silently handle any drawing errors
        }
    }
}
