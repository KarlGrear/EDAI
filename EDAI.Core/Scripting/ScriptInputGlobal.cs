using EDAI.Core.Input;
using EDAI.Core.Interfaces;

namespace EDAI.Core.Scripting;

/// <summary>
/// Script global exposed as <c>Input</c> in all scripts.
/// Most methods require both process-script context and the Allow Game Input permission.
/// <c>GetClipboard()</c> is the only method available everywhere without a permission gate.
/// </summary>
public sealed class ScriptInputGlobal
{
    private readonly bool _isConditionScript;
    private readonly bool _gameInputAllowed;
    private readonly double _waitMultiplier;
    private readonly IBindsReader _binds;
    private readonly IClipboardService _clipboard;

    /// <summary>Default instance used when no live binds/clipboard service is wired (condition globals default).</summary>
    internal static ScriptInputGlobal Disabled { get; } = new(
        NullBindsReader.Instance, NullClipboardService.Instance,
        waitMultiplier: 1.0, isConditionScript: true, gameInputAllowed: false);

    public ScriptInputGlobal(
        IBindsReader binds,
        IClipboardService clipboard,
        double waitMultiplier,
        bool isConditionScript,
        bool gameInputAllowed)
    {
        _binds             = binds;
        _clipboard         = clipboard;
        _waitMultiplier    = waitMultiplier;
        _isConditionScript = isConditionScript;
        _gameInputAllowed  = gameInputAllowed;
    }

    // ── Guard helpers ────────────────────────────────────────────────────────

    private void RequireProcess()
    {
        if (_isConditionScript)
            throw new InvalidOperationException(
                "Input methods are not available in condition scripts. Use Input.GetClipboard() for read-only clipboard access.");
    }

    private void RequirePermission()
    {
        if (!_gameInputAllowed)
            throw new InvalidOperationException(
                "Input requires the 'Allow Game Input' permission (App Settings → Scripting).");
    }

    // ── Key press methods ────────────────────────────────────────────────────

    /// <summary>
    /// Presses a key by its Elite Dangerous key name (e.g. "Key_Space").
    /// Returns false if the key name is not recognized.
    /// </summary>
    public Task<bool> Press(string edKeyName, int holdMs = 50)
    {
        RequireProcess();
        RequirePermission();

        if (!Input.ScanCodeMap.TryGet(edKeyName, out var scan, out var ext))
            return Task.FromResult(false);

        return PressAsync(scan, ext, holdMs);
    }

    /// <summary>
    /// Looks up the keyboard binding for <paramref name="actionName"/> and presses it.
    /// Returns false if no keyboard binding exists for the action.
    /// </summary>
    public async Task<bool> PressBinding(string actionName, int holdMs = 50)
    {
        RequireProcess();
        RequirePermission();

        var binding = _binds[actionName];
        if (string.IsNullOrEmpty(binding?.PrimaryKey)) return false;
        if (!Input.ScanCodeMap.TryGet(binding.PrimaryKey, out var scan, out var ext)) return false;

        ushort? modScan = null;
        bool    modExt  = false;
        if (!string.IsNullOrEmpty(binding.PrimaryModifier) &&
            Input.ScanCodeMap.TryGet(binding.PrimaryModifier, out var ms, out var me))
        {
            modScan = ms;
            modExt  = me;
        }

        if (modScan.HasValue) Input.SendInputHelper.KeyDown(modScan.Value, modExt);
        await PressAsync(scan, ext, holdMs).ConfigureAwait(false);
        if (modScan.HasValue) Input.SendInputHelper.KeyUp(modScan.Value, modExt);
        return true;
    }

    /// <summary>Holds a key by its Elite Dangerous key name for the specified duration.</summary>
    public Task<bool> Hold(string edKeyName, int durationMs)
    {
        RequireProcess();
        RequirePermission();

        if (!Input.ScanCodeMap.TryGet(edKeyName, out var scan, out var ext))
            return Task.FromResult(false);

        return PressAsync(scan, ext, durationMs);
    }

    /// <summary>
    /// Holds the keyboard binding for <paramref name="actionName"/>.
    /// Automatically uses the binding's IsHold behavior when durationMs > 0.
    /// </summary>
    public Task<bool> HoldBinding(string actionName, int durationMs)
        => PressBinding(actionName, durationMs);

    /// <summary>Sends a key-down event only. Pair with KeyUp to release.</summary>
    public Task KeyDown(string edKeyName)
    {
        RequireProcess();
        RequirePermission();

        if (Input.ScanCodeMap.TryGet(edKeyName, out var scan, out var ext))
            Input.SendInputHelper.KeyDown(scan, ext);
        return Task.CompletedTask;
    }

    /// <summary>Sends a key-up event only.</summary>
    public Task KeyUp(string edKeyName)
    {
        RequireProcess();
        RequirePermission();

        if (Input.ScanCodeMap.TryGet(edKeyName, out var scan, out var ext))
            Input.SendInputHelper.KeyUp(scan, ext);
        return Task.CompletedTask;
    }

    /// <summary>Waits for the specified number of milliseconds, scaled by the Wait Multiplier setting.</summary>
    public Task Wait(int ms)
    {
        RequireProcess();
        RequirePermission();
        return Task.Delay(Math.Max(1, (int)(ms * _waitMultiplier)));
    }

    // ── Clipboard methods ────────────────────────────────────────────────────

    /// <summary>Writes text to the Windows clipboard. Replaces current clipboard content.</summary>
    public Task SetClipboard(string text)
    {
        RequireProcess();
        RequirePermission();
        return _clipboard.SetTextAsync(text);
    }

    /// <summary>Sends Ctrl+V to paste clipboard content into the focused window.</summary>
    public async Task Paste()
    {
        RequireProcess();
        RequirePermission();

        // Left Ctrl + V
        Input.SendInputHelper.KeyDown(0x1D, false);
        await Task.Delay(30).ConfigureAwait(false);
        Input.SendInputHelper.KeyDown(0x2F, false);
        await Task.Delay(30).ConfigureAwait(false);
        Input.SendInputHelper.KeyUp(0x2F, false);
        await Task.Delay(30).ConfigureAwait(false);
        Input.SendInputHelper.KeyUp(0x1D, false);
    }

    /// <summary>
    /// Reads the current clipboard text. Available in all scripts — no permission gate.
    /// </summary>
    public string? GetClipboard() => _clipboard.GetText();

    // ── Internal ─────────────────────────────────────────────────────────────

    private async Task<bool> PressAsync(ushort scan, bool extended, int holdMs)
    {
        Input.SendInputHelper.KeyDown(scan, extended);
        await Task.Delay(Math.Max(1, (int)(holdMs * _waitMultiplier))).ConfigureAwait(false);
        Input.SendInputHelper.KeyUp(scan, extended);
        return true;
    }
}
