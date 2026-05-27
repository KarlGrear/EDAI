using System.Reflection;
using System.Windows;

namespace EDAI.UI.Views;

public partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();

        var raw = Assembly.GetEntryAssembly()
            ?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion ?? string.Empty;
        var plusIndex = raw.IndexOf('+');
        var version = plusIndex >= 0 ? raw[..plusIndex] : raw;
        if (!string.IsNullOrEmpty(version))
            VersionText.Text = $"v{version}";
    }
}
