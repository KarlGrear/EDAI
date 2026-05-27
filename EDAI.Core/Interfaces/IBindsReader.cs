using EDAI.Core.Input;

namespace EDAI.Core.Interfaces;

/// <summary>
/// Read-only access to the active Elite Dangerous keyboard bindings.
/// Backed by the parsed .binds file; automatically reloads when the preset or file changes.
/// Does NOT require the Allow Game Input permission — bindings are read-only.
/// </summary>
public interface IBindsReader
{
    /// <summary>Returns the keyboard binding for the given action, or null if unbound or keyboard-only not set.</summary>
    KeyBinding? this[string actionName] { get; }

    /// <summary>Returns true if the action has at least one keyboard binding (Primary or Secondary).</summary>
    bool HasKeyboard(string actionName);

    /// <summary>Returns true if the action has a Hold modifier in the binds file.</summary>
    bool IsHold(string actionName);
}
