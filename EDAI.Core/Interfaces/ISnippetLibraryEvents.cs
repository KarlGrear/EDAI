namespace EDAI.Core.Interfaces;

/// <summary>
/// Event broker for cross-window snippet library change notifications.
/// </summary>
public interface ISnippetLibraryEvents
{
    event EventHandler? GlobalScriptsChanged;
    event EventHandler? SnippetsChanged;

    void NotifyGlobalScriptsChanged();
    void NotifySnippetsChanged();
}
