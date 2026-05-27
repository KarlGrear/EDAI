namespace EDAI.Core.Input;

/// <summary>
/// The keyboard binding for a single Elite Dangerous action.
/// Prefers Primary keyboard binding; joystick bindings are stored but not used for SendInput.
/// </summary>
public sealed class KeyBinding
{
    public string? PrimaryKey { get; init; }
    public string? PrimaryModifier { get; init; }
    public string? SecondaryKey { get; init; }
    public string? SecondaryModifier { get; init; }
    public bool IsHold { get; init; }
}
