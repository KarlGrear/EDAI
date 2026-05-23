namespace EDAI.Core.Interfaces;

[Flags]
public enum HotkeyModifiers
{
    None  = 0,
    Alt   = 1,
    Ctrl  = 2,
    Shift = 4,
}

public interface IGlobalHotkeyService : IDisposable
{
    /// <summary>Raised on the UI thread when the registered hotkey is pressed (key-down).</summary>
    event EventHandler? HotkeyPressed;

    /// <summary>Raised when the registered key is released (key-up). Used for hold-to-talk mode.</summary>
    event EventHandler? HotkeyReleased;

    /// <summary>
    /// Registers (or re-registers) the global hotkey. Pass an empty/null key string
    /// to unregister without registering a new one.
    /// </summary>
    void Register(HotkeyModifiers modifiers, string keyName);

    void Unregister();
}
