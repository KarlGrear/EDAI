using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Highlighting;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using EDAI.UI.Services;
using EDAI.UI.ViewModels;
using EDAI.UI.Views;
using WpfBrush = System.Windows.Media.Brush;
using WpfDragEventArgs = System.Windows.DragEventArgs;
using WpfMouseEventArgs = System.Windows.Input.MouseEventArgs;
using WpfListBox = System.Windows.Controls.ListBox;
using WpfPoint = System.Windows.Point;
using WpfPen = System.Windows.Media.Pen;
using WpfDataObject = System.Windows.DataObject;
using WpfDataFormats = System.Windows.DataFormats;
using WpfDragDropEffects = System.Windows.DragDropEffects;

namespace EDAI.UI.Controls;

public class SnippetTemplateSelector : DataTemplateSelector
{
    public static readonly SnippetTemplateSelector Instance = new();

    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        if (item is not CodeSnippetItemViewModel vm) return null;
        if (container is not FrameworkElement fe) return null;

        var key = vm.IsSeparator ? "SeparatorTemplate" : "SnippetTemplate";
        return fe.FindResource(key) as DataTemplate;
    }
}

public class InsertionLineAdorner : Adorner
{
    private readonly bool _isAfter;
    private readonly WpfBrush _lineBrush;

    public InsertionLineAdorner(UIElement adornedElement, bool isAfter, WpfBrush lineBrush) : base(adornedElement)
    {
        _isAfter = isAfter;
        _lineBrush = lineBrush;
        IsHitTestVisible = false;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var width = AdornedElement.RenderSize.Width;
        var height = AdornedElement.RenderSize.Height;
        var y = _isAfter ? height : 0;
        var pen = new WpfPen(_lineBrush, 2.0) { DashStyle = DashStyles.Solid };
        drawingContext.DrawLine(pen, new WpfPoint(0, y), new WpfPoint(width, y));
    }
}

public partial class CodeSnippetPanel : UserControl
{
    private CodeSnippetsViewModel? _vm;
    private bool _syncing = false;
    private InsertionLineAdorner? _insertionAdorner;
    private CodeSnippetItemViewModel? _draggedItem;
    private bool _dragIsAfter = false;

    /// <summary>Fired when the small code editor receives focus — caller should show the expanded overlay.</summary>
    public event EventHandler? EditorExpansionRequested;

    /// <summary>Fired when Save / Cancel / Delete is clicked, or selection changes — caller should hide the expanded overlay.</summary>
    public event EventHandler? EditorCollapseRequested;

    /// <summary>Fired when Find/Replace is requested from the small editor — caller should expand and open the find bar.</summary>
    public event EventHandler? EditorFindRequested;

    /// <summary>Exposes the small AvalonEdit instance so the window can get its position for overlay placement.</summary>
    public TextEditor SnippetEditorElement => SnippetEditor;

    public CodeSnippetPanel()
    {
        InitializeComponent();
    }

    public async void Initialize(CodeSnippetsViewModel vm, string globalsText)
    {
        _vm = vm;
        DataContext = vm;
        GlobalsTextBox.Text = globalsText;

        SnippetEditor.SyntaxHighlighting = HighlightingManager.Instance.GetDefinition("C#");
        ScriptEditorHighlighting.ApplyToEditor(SnippetEditor);

        SnippetEditor.TextChanged += OnSnippetEditorTextChanged;
        vm.PropertyChanged += OnViewModelPropertyChanged;
        vm.ConfirmDelete      = msg => AppDialog.Confirm(Window.GetWindow(this), "Confirm Delete", msg);
        vm.ConfirmSaveChanges = msg => AppDialog.Confirm(Window.GetWindow(this), "Unsaved Changes", msg);

        SnippetList.PreviewMouseLeftButtonDown += OnSnippetListPreviewMouseDown;
        SnippetList.PreviewMouseMove += OnSnippetListMouseMove;
        SnippetList.DragOver += OnSnippetListDragOver;
        SnippetList.DragLeave += OnSnippetListDragLeave;

        await vm.LoadAsync();
    }

    // ── Expansion events ─────────────────────────────────────────────────────

    private void OnSnippetEditorGotFocus(object sender, RoutedEventArgs e)
    {
        EditorExpansionRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnSnippetEditorKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            EditorExpansionRequested?.Invoke(this, EventArgs.Empty);
            EditorFindRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnSnippetFormatCode(object sender, RoutedEventArgs e)
    {
        try
        {
            var tree      = CSharpSyntaxTree.ParseText(SnippetEditor.Text);
            var formatted = tree.GetRoot().NormalizeWhitespace().ToFullString();
            SnippetEditor.Text = formatted;
        }
        catch { }
    }

    private void OnSnippetOpenFind(object sender, RoutedEventArgs e)
    {
        EditorExpansionRequested?.Invoke(this, EventArgs.Empty);
        EditorFindRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnEditZoneButtonClick(object sender, RoutedEventArgs e)
    {
        EditorCollapseRequested?.Invoke(this, EventArgs.Empty);
    }

    // ── Editor sync ──────────────────────────────────────────────────────────

    private void OnSnippetEditorTextChanged(object? sender, EventArgs e)
    {
        if (_syncing || _vm == null) return;
        _syncing = true;
        _vm.EditCode = SnippetEditor.Text;
        _syncing = false;
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CodeSnippetsViewModel.SelectedSnippet))
        {
            EditorCollapseRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (e.PropertyName == nameof(CodeSnippetsViewModel.EditCode) && !_syncing && _vm != null)
        {
            _syncing = true;
            SnippetEditor.Text = _vm.EditCode;
            _syncing = false;
        }
    }

    // ── Click to edit ─────────────────────────────────────────────────────────

    private async void OnSnippetListPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_vm == null) return;

        var hitItem = GetItemFromMousePosition(SnippetList, e.GetPosition(SnippetList));
        if (hitItem?.DataContext is not CodeSnippetItemViewModel clickedSnippet) return;

        // Button descendants (pencil icon) handle themselves via their Command.
        if (IsDescendantOfButton(e.OriginalSource as DependencyObject)) return;

        // Prompt to save unsaved changes before switching items.
        if (_vm.IsDirty && clickedSnippet != _vm.SelectedSnippet)
        {
            e.Handled = true;

            string itemName = _vm.SelectedSnippet?.Name ?? "this snippet";
            bool save = _vm.ConfirmSaveChanges?.Invoke(
                $"You have unsaved changes to \"{itemName}\". Save them?") ?? false;

            if (save)
                await _vm.SaveEditAsync();
            else
                _vm.CancelEdit();
        }

        // Open the edit zone for any click on a row — single click is enough.
        // Not marking Handled here so separator double-click toggle still fires.
        _vm.BeginEdit(clickedSnippet);
    }

    private static bool IsDescendantOfButton(DependencyObject? element)
    {
        while (element != null)
        {
            if (element is System.Windows.Controls.Button) return true;
            element = VisualTreeHelper.GetParent(element);
        }
        return false;
    }

    // ── Drag-drop ────────────────────────────────────────────────────────────

    private void OnSnippetListMouseMove(object sender, WpfMouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;

        var listBox = (WpfListBox)sender;
        var item = GetItemFromMousePosition(listBox, e.GetPosition(listBox));
        if (item == null) return;

        var snippet = item.DataContext as CodeSnippetItemViewModel;
        if (snippet == null) return;

        _draggedItem = snippet;
        var dataObject = new WpfDataObject();
        dataObject.SetData(typeof(CodeSnippetItemViewModel), snippet);
        // Separators have no droppable text — omitting WpfDataFormats.Text for them
        // prevents AvalonEdit from recognising the drag as a valid text drop,
        // which would otherwise show the wrong cursor and move the caret.
        if (!snippet.IsSeparator)
            dataObject.SetData(WpfDataFormats.Text, snippet.Code);
        DragDrop.DoDragDrop(listBox, dataObject, WpfDragDropEffects.Move);
        _draggedItem = null;
    }

    private async void OnListBoxDroppedItem(object sender, WpfDragEventArgs e)
    {
        RemoveInsertionAdorner();

        if (_draggedItem == null) return;
        if (e.Data.GetData(typeof(CodeSnippetItemViewModel)) is not CodeSnippetItemViewModel droppedSnippet) return;

        var listBox = (WpfListBox)sender;
        var targetItem = GetItemFromMousePosition(listBox, e.GetPosition(listBox));
        if (targetItem?.DataContext is not CodeSnippetItemViewModel targetSnippet) return;

        if (_vm == null || droppedSnippet == targetSnippet) return;

        await _vm.MoveItemAsync(droppedSnippet, targetSnippet, _dragIsAfter);
        e.Handled = true;
    }

    private ListBoxItem? GetItemFromMousePosition(WpfListBox listBox, WpfPoint position)
    {
        var element = listBox.InputHitTest(position) as UIElement;
        while (element != null && element is not ListBoxItem)
            element = VisualTreeHelper.GetParent(element) as UIElement;
        return element as ListBoxItem;
    }

    private void OnSnippetListDragOver(object sender, WpfDragEventArgs e)
    {
        if (_draggedItem == null) return;

        var listBox = (WpfListBox)sender;
        var targetItem = GetItemFromMousePosition(listBox, e.GetPosition(listBox));
        if (targetItem?.DataContext is not CodeSnippetItemViewModel targetSnippet) return;

        var position = e.GetPosition(targetItem);
        _dragIsAfter = position.Y > targetItem.ActualHeight / 2;

        RemoveInsertionAdorner();

        var lineBrush = TryFindResource("MaterialDesign.Brush.Primary") as WpfBrush
                     ?? TryFindResource("MaterialDesign.Brush.Accent") as WpfBrush
                     ?? new SolidColorBrush(Colors.CornflowerBlue);

        _insertionAdorner = new InsertionLineAdorner(targetItem, _dragIsAfter, lineBrush);
        AdornerLayer.GetAdornerLayer(targetItem)?.Add(_insertionAdorner);

        e.Effects = WpfDragDropEffects.Move;
        e.Handled = true;
    }

    private void OnSnippetListDragLeave(object sender, WpfDragEventArgs e)
    {
        RemoveInsertionAdorner();
        e.Handled = true;
    }

    private void RemoveInsertionAdorner()
    {
        if (_insertionAdorner != null)
        {
            AdornerLayer.GetAdornerLayer(_insertionAdorner.AdornedElement)?.Remove(_insertionAdorner);
            _insertionAdorner = null;
        }
    }
}
