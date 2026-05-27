namespace EDAI.Core.Input;

/// <summary>
/// Maps Elite Dangerous key names (from .binds files) to PC keyboard scan codes (Set 1).
/// Extended keys require the KEYEVENTF_EXTENDEDKEY flag in SendInput.
/// </summary>
internal static class ScanCodeMap
{
    private static readonly Dictionary<string, (ushort ScanCode, bool Extended)> Map =
        new(StringComparer.OrdinalIgnoreCase)
        {
            // ── Control keys ─────────────────────────────────────────────────────
            ["Key_Escape"]     = (0x01, false),
            ["Key_BackSpace"]  = (0x0E, false),
            ["Key_Backspace"]  = (0x0E, false),
            ["Key_Tab"]        = (0x0F, false),
            ["Key_Return"]     = (0x1C, false),
            ["Key_Enter"]      = (0x1C, false),
            ["Key_Space"]      = (0x39, false),
            ["Key_CapsLock"]   = (0x3A, false),
            ["Key_NumLock"]    = (0x45, false),
            ["Key_ScrollLock"] = (0x46, false),

            // ── Number row ────────────────────────────────────────────────────────
            ["Key_1"] = (0x02, false), ["Key_2"] = (0x03, false),
            ["Key_3"] = (0x04, false), ["Key_4"] = (0x05, false),
            ["Key_5"] = (0x06, false), ["Key_6"] = (0x07, false),
            ["Key_7"] = (0x08, false), ["Key_8"] = (0x09, false),
            ["Key_9"] = (0x0A, false), ["Key_0"] = (0x0B, false),

            // ── Number row punctuation ────────────────────────────────────────────
            ["Key_Minus"]        = (0x0C, false),
            ["Key_Equals"]       = (0x0D, false),
            ["Key_LeftBracket"]  = (0x1A, false),
            ["Key_RightBracket"] = (0x1B, false),
            ["Key_BackSlash"]    = (0x2B, false),
            ["Key_SemiColon"]    = (0x27, false),
            ["Key_Apostrophe"]   = (0x28, false),
            ["Key_Grave"]        = (0x29, false),
            ["Key_BackTick"]     = (0x29, false),
            ["Key_Comma"]        = (0x33, false),
            ["Key_Period"]       = (0x34, false),
            ["Key_Slash"]        = (0x35, false),

            // ── Alphabet ──────────────────────────────────────────────────────────
            ["Key_A"] = (0x1E, false), ["Key_B"] = (0x30, false),
            ["Key_C"] = (0x2E, false), ["Key_D"] = (0x20, false),
            ["Key_E"] = (0x12, false), ["Key_F"] = (0x21, false),
            ["Key_G"] = (0x22, false), ["Key_H"] = (0x23, false),
            ["Key_I"] = (0x17, false), ["Key_J"] = (0x24, false),
            ["Key_K"] = (0x25, false), ["Key_L"] = (0x26, false),
            ["Key_M"] = (0x32, false), ["Key_N"] = (0x31, false),
            ["Key_O"] = (0x18, false), ["Key_P"] = (0x19, false),
            ["Key_Q"] = (0x10, false), ["Key_R"] = (0x13, false),
            ["Key_S"] = (0x1F, false), ["Key_T"] = (0x14, false),
            ["Key_U"] = (0x16, false), ["Key_V"] = (0x2F, false),
            ["Key_W"] = (0x11, false), ["Key_X"] = (0x2D, false),
            ["Key_Y"] = (0x15, false), ["Key_Z"] = (0x2C, false),

            // ── Function keys ─────────────────────────────────────────────────────
            ["Key_F1"]  = (0x3B, false), ["Key_F2"]  = (0x3C, false),
            ["Key_F3"]  = (0x3D, false), ["Key_F4"]  = (0x3E, false),
            ["Key_F5"]  = (0x3F, false), ["Key_F6"]  = (0x40, false),
            ["Key_F7"]  = (0x41, false), ["Key_F8"]  = (0x42, false),
            ["Key_F9"]  = (0x43, false), ["Key_F10"] = (0x44, false),
            ["Key_F11"] = (0x57, false), ["Key_F12"] = (0x58, false),
            ["Key_F13"] = (0x64, false), ["Key_F14"] = (0x65, false),
            ["Key_F15"] = (0x66, false),

            // ── Modifier keys ─────────────────────────────────────────────────────
            ["Key_LeftShift"]    = (0x2A, false),
            ["Key_RightShift"]   = (0x36, false),
            ["Key_LeftControl"]  = (0x1D, false),
            ["Key_RightControl"] = (0x1D, true),
            ["Key_LeftAlt"]      = (0x38, false),
            ["Key_RightAlt"]     = (0x38, true),
            ["Key_LeftWin"]      = (0x5B, true),
            ["Key_RightWin"]     = (0x5C, true),

            // ── Numpad (non-extended = numpad interpretation) ─────────────────────
            ["Key_Numpad0"]      = (0x52, false),
            ["Key_Numpad1"]      = (0x4F, false),
            ["Key_Numpad2"]      = (0x50, false),
            ["Key_Numpad3"]      = (0x51, false),
            ["Key_Numpad4"]      = (0x4B, false),
            ["Key_Numpad5"]      = (0x4C, false),
            ["Key_Numpad6"]      = (0x4D, false),
            ["Key_Numpad7"]      = (0x47, false),
            ["Key_Numpad8"]      = (0x48, false),
            ["Key_Numpad9"]      = (0x49, false),
            ["Key_NumpadPeriod"] = (0x53, false),
            ["Key_NumpadEnter"]  = (0x1C, true),
            ["Key_NumpadPlus"]   = (0x4E, false),
            ["Key_NumpadMinus"]  = (0x4A, false),
            ["Key_NumpadMul"]    = (0x37, false),
            ["Key_NumpadDivide"] = (0x35, true),
            ["Key_NumpadDiv"]    = (0x35, true),

            // ── Navigation (extended) ─────────────────────────────────────────────
            ["Key_Insert"]    = (0x52, true),
            ["Key_Delete"]    = (0x53, true),
            ["Key_Home"]      = (0x47, true),
            ["Key_End"]       = (0x4F, true),
            ["Key_PageUp"]    = (0x49, true),
            ["Key_PageDown"]  = (0x51, true),
            ["Key_UpArrow"]   = (0x48, true),
            ["Key_DownArrow"] = (0x50, true),
            ["Key_LeftArrow"] = (0x4B, true),
            ["Key_RightArrow"]= (0x4D, true),
        };

    public static bool TryGet(string keyName, out ushort scanCode, out bool extended)
    {
        if (Map.TryGetValue(keyName, out var pair))
        {
            scanCode = pair.ScanCode;
            extended = pair.Extended;
            return true;
        }
        scanCode = 0;
        extended = false;
        return false;
    }

    public static IReadOnlyCollection<string> AllKeyNames => Map.Keys;
}
