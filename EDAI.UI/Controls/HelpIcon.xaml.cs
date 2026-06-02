using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using EDAI.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace EDAI.UI.Controls;

public partial class HelpIcon : UserControl
{
    public static readonly DependencyProperty HelpTextProperty =
        DependencyProperty.Register(
            nameof(HelpText),
            typeof(string),
            typeof(HelpIcon),
            new PropertyMetadata(string.Empty, OnHelpTextChanged));

    public static readonly DependencyProperty WikiPageProperty =
        DependencyProperty.Register(
            nameof(WikiPage),
            typeof(string),
            typeof(HelpIcon),
            new PropertyMetadata(null, OnWikiPageChanged));

    public static readonly DependencyProperty WikiAnchorProperty =
        DependencyProperty.Register(
            nameof(WikiAnchor),
            typeof(string),
            typeof(HelpIcon),
            new PropertyMetadata(null));

    public string HelpText
    {
        get => (string)GetValue(HelpTextProperty);
        set => SetValue(HelpTextProperty, value);
    }

    public string? WikiPage
    {
        get => (string?)GetValue(WikiPageProperty);
        set => SetValue(WikiPageProperty, value);
    }

    public string? WikiAnchor
    {
        get => (string?)GetValue(WikiAnchorProperty);
        set => SetValue(WikiAnchorProperty, value);
    }

    public HelpIcon()
    {
        InitializeComponent();
    }

    private static void OnHelpTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is HelpIcon icon)
            icon.HelpTextBlock.Text = (string)(e.NewValue ?? string.Empty);
    }

    private static void OnWikiPageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is HelpIcon icon)
            icon.WikiLinkBlock.Visibility = e.NewValue is string s && s.Length > 0
                ? Visibility.Visible : Visibility.Collapsed;
    }

    private void TriggerButton_Click(object sender, RoutedEventArgs e)
    {
        if (!HelpPopup.IsOpen && HelpPopup.Child is FrameworkElement popupRoot)
        {
            // Popup lives in a separate HwndHost visual tree.  DynamicResource bindings
            // on the Border handle background/border/foreground from Application resources,
            // but inherited font properties never cross the HwndHost boundary — push them
            // in explicitly each time the popup opens.
            TextElement.SetFontFamily(popupRoot, FontFamily);
            TextElement.SetFontSize(popupRoot, FontSize);
        }
        HelpPopup.IsOpen = !HelpPopup.IsOpen;
        e.Handled = true;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        HelpPopup.IsOpen = false;
        e.Handled = true;
    }

    private void WikiLink_Click(object sender, RoutedEventArgs e)
    {
        HelpPopup.IsOpen = false;
        var svc = ((App)Application.Current).Services.GetRequiredService<IHelpService>();
        svc.Open(WikiPage!, WikiAnchor);
    }
}
