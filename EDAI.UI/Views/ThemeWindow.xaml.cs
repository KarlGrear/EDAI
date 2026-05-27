using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using ICSharpCode.AvalonEdit.Highlighting;
using EDAI.Core.Interfaces;
using EDAI.UI.Services;
using EDAI.UI.ViewModels;

namespace EDAI.UI.Views;

public partial class ThemeWindow : Window
{
    private readonly ThemeViewModel _viewModel;
    private readonly ISettingsRepository _settingsRepo;

    public ThemeWindow(ThemeViewModel viewModel, ISettingsRepository settingsRepo)
    {
        _viewModel = viewModel;
        _settingsRepo = settingsRepo;
        DataContext = viewModel;
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        _viewModel.CloseRequested     += (_, _) => Close();
        _viewModel.SyntaxColorUpdated += (_, _) => RefreshCodePreview();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var settings = Task.Run(() => _settingsRepo.GetAsync()).GetAwaiter().GetResult();
        Width  = settings.ThemeWindowWidth  > 0 ? settings.ThemeWindowWidth  : 900;
        Height = settings.ThemeWindowHeight > 0 ? settings.ThemeWindowHeight : 700;

        if (settings.ThemeWindowLeft.HasValue && settings.ThemeWindowTop.HasValue)
        {
            double left = settings.ThemeWindowLeft.Value;
            double top  = settings.ThemeWindowTop.Value;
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
        await _viewModel.LoadAsync();
        SetupCodePreview();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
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
        settings.ThemeWindowLeft   = left;
        settings.ThemeWindowTop    = top;
        settings.ThemeWindowWidth  = width;
        settings.ThemeWindowHeight = height;
        await _settingsRepo.SaveAsync(settings);
    }

    private void OnPreviewTabSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.Source is System.Windows.Controls.TabControl tc)
            _viewModel.SelectedTabIndex = tc.SelectedIndex;
    }

    private void RefreshCodePreview()
    {
        // Re-apply per-editor colors (foreground, line numbers)
        ScriptEditorHighlighting.ApplyToEditor(CodePreviewEditor);
        // Cycle the definition to flush AvalonEdit's per-line highlight cache
        var def = CodePreviewEditor.SyntaxHighlighting;
        CodePreviewEditor.SyntaxHighlighting = null;
        CodePreviewEditor.SyntaxHighlighting = def;
    }

    private void SetupCodePreview()
    {
        CodePreviewEditor.SyntaxHighlighting = HighlightingManager.Instance.GetDefinition("C#");
        ScriptEditorHighlighting.ApplyToEditor(CodePreviewEditor);

        CodePreviewEditor.Text =
            """
            // Navigate to the next waypoint in route
            using System;
            using System.Linq;

            #region FlightComputer

            public class FlightComputer
            {
                private int    _jumpCount   = 0;
                private string _destination = "Colonia";

                public bool PlanJump(string starSystem)
                {
                    if (starSystem == null)
                        return false;

                    var remaining = NavRoute.GetRemainingJumps();
                    Console.WriteLine($"Jumping to {starSystem}");
                    _jumpCount += 1;
                    return remaining > 0;
                }

                public string FormatStatus()
                {
                    return $"Jumps: {_jumpCount} / Destination: {_destination}";
                }
            }

            #endregion
            """;
    }
}
