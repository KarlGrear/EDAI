using EDAI.Core.Models;

namespace EDAI.UI.ViewModels;

public sealed class ScriptSelectorItem
{
    public static readonly ScriptSelectorItem EventScript = new("Current Event Script", null);

    public string DisplayName { get; }
    public GlobalScriptModel? GlobalScript { get; }
    public bool IsGlobalScript => GlobalScript is not null;

    public ScriptSelectorItem(string displayName, GlobalScriptModel? global)
    {
        DisplayName  = displayName;
        GlobalScript = global;
    }

    public override string ToString() => DisplayName;
}
