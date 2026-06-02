using EDAI.Core.Interfaces;

namespace EDAI.UI.Services;

public sealed class SnippetLibraryEvents : ISnippetLibraryEvents
{
    public event EventHandler? GlobalScriptsChanged;
    public event EventHandler? SnippetsChanged;

    public void NotifyGlobalScriptsChanged() => GlobalScriptsChanged?.Invoke(this, EventArgs.Empty);
    public void NotifySnippetsChanged()      => SnippetsChanged?.Invoke(this, EventArgs.Empty);
}
