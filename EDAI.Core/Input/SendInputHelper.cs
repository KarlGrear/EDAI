using System.Runtime.InteropServices;

namespace EDAI.Core.Input;

/// <summary>
/// Sends keyboard input via Win32 SendInput using hardware scan codes.
/// Scan codes are required for DirectInput-based games like Elite Dangerous.
/// Extended keys (arrows, nav cluster, numpad enter/divide) need the KEYEVENTF_EXTENDEDKEY flag.
/// </summary>
internal static class SendInputHelper
{
    private const uint InputKeyboard      = 1;
    private const uint KeyeventfScancode  = 0x0008;
    private const uint KeyeventfKeyup     = 0x0002;
    private const uint KeyeventfExtended  = 0x0001;

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public nint dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx, dy;
        public uint mouseData, dwFlags, time;
        public nint dwExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUT_UNION
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public INPUT_UNION u;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    public static void KeyDown(ushort scanCode, bool extended = false)
    {
        var flags = KeyeventfScancode;
        if (extended) flags |= KeyeventfExtended;
        Send(scanCode, flags);
    }

    public static void KeyUp(ushort scanCode, bool extended = false)
    {
        var flags = KeyeventfScancode | KeyeventfKeyup;
        if (extended) flags |= KeyeventfExtended;
        Send(scanCode, flags);
    }

    private static void Send(ushort scanCode, uint flags)
    {
        var input = new INPUT
        {
            type = InputKeyboard,
            u    = new INPUT_UNION
            {
                ki = new KEYBDINPUT
                {
                    wVk        = 0,
                    wScan      = scanCode,
                    dwFlags    = flags,
                    time       = 0,
                    dwExtraInfo = nint.Zero,
                },
            },
        };
        SendInput(1, [input], Marshal.SizeOf<INPUT>());
    }
}
