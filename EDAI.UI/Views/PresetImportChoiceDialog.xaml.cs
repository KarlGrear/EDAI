using System.Windows;

namespace EDAI.UI.Views;

public enum PresetImportChoice { Yes, YesToAll, No, NoToAll }

public partial class PresetImportChoiceDialog : Window
{
    public PresetImportChoice Choice { get; private set; } = PresetImportChoice.No;

    public PresetImportChoiceDialog(
        string header,
        string configTitle,
        string? category,
        string? description,
        int remaining)
    {
        InitializeComponent();

        HeaderText.Text      = header;
        TitleText.Text       = configTitle;
        CategoryText.Text    = string.IsNullOrWhiteSpace(category) ? string.Empty : $"Category: {category}";
        DescriptionText.Text = description ?? string.Empty;
        DescriptionText.Visibility = string.IsNullOrWhiteSpace(description)
            ? Visibility.Collapsed : Visibility.Visible;

        RemainingText.Text = remaining > 1
            ? $"{remaining} remaining"
            : string.Empty;
    }

    private void BtnYes_Click(object sender, RoutedEventArgs e)
    {
        Choice = PresetImportChoice.Yes;
        DialogResult = true;
    }

    private void BtnYesToAll_Click(object sender, RoutedEventArgs e)
    {
        Choice = PresetImportChoice.YesToAll;
        DialogResult = true;
    }

    private void BtnNo_Click(object sender, RoutedEventArgs e)
    {
        Choice = PresetImportChoice.No;
        DialogResult = true;
    }

    private void BtnNoToAll_Click(object sender, RoutedEventArgs e)
    {
        Choice = PresetImportChoice.NoToAll;
        DialogResult = true;
    }
}
