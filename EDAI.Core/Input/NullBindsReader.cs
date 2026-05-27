using EDAI.Core.Interfaces;

namespace EDAI.Core.Input;

/// <summary>Null-object IBindsReader used as the default in ScriptGlobals (no .binds file loaded).</summary>
internal sealed class NullBindsReader : IBindsReader
{
    public static readonly NullBindsReader Instance = new();

    private NullBindsReader() { }

    public KeyBinding? this[string actionName] => null;
    public bool HasKeyboard(string actionName) => false;
    public bool IsHold(string actionName) => false;
}
