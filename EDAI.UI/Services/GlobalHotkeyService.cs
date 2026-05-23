using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using EDAI.Core.Interfaces;

namespace EDAI.UI.Services;

/// <summary>
/// Uses Win32 RegisterHotKey/UnregisterHotKey via a hidden WPF window's
/// message hook. The hotkey fires on the thread that owns the message pump
/// (the UI thread), so HotkeyPressed is always raised on the UI thread.
/// A WH_KEYBOARD_LL hook additionally fires HotkeyReleased on key-up for hold-to-talk.
/// </summary>
public sealed class GlobalHotkeyService : IGlobalHotkeyService
{
    private const int WM_HOTKEY    = 0x0312;
    private const int HOTKEY_ID    = 0x3001;
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYUP     = 0x0101;
    private const int WM_SYSKEYUP  = 0x0105;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    public event EventHandler? HotkeyPressed;
    public event EventHandler? HotkeyReleased;

    private Window?    _msgWindow;
    private HwndSource? _hwndSource;
    private bool       _registered;
    private uint       _registeredVk;
    private IntPtr     _hookHandle = IntPtr.Zero;
    private LowLevelKeyboardProc? _hookProc; // keep reference to prevent GC

    public void Register(HotkeyModifiers modifiers, string keyName)
    {
        Unregister();

        if (string.IsNullOrWhiteSpace(keyName)) return;

        var key = ParseKey(keyName);
        if (key == Key.None) return;

        uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);
        uint mods = ToWin32Modifiers(modifiers);

        EnsureMessageWindow();

        var hwnd = new WindowInteropHelper(_msgWindow!).Handle;
        if (RegisterHotKey(hwnd, HOTKEY_ID, mods, vk))
        {
            _registered = true;
            _registeredVk = vk;
            InstallLowLevelHook();
        }
    }

    public void Unregister()
    {
        if (!_registered || _msgWindow == null) return;
        var hwnd = new WindowInteropHelper(_msgWindow).Handle;
        UnregisterHotKey(hwnd, HOTKEY_ID);
        _registered = false;
        RemoveLowLevelHook();
    }

    private void InstallLowLevelHook()
    {
        if (_hookHandle != IntPtr.Zero) return;
        _hookProc = LowLevelHookCallback;
        using var module = System.Diagnostics.Process.GetCurrentProcess().MainModule!;
        _hookHandle = SetWindowsHookEx(WH_KEYBOARD_LL, _hookProc, GetModuleHandle(module.ModuleName), 0);
    }

    private void RemoveLowLevelHook()
    {
        if (_hookHandle == IntPtr.Zero) return;
        UnhookWindowsHookEx(_hookHandle);
        _hookHandle = IntPtr.Zero;
        _hookProc   = null;
    }

    private IntPtr LowLevelHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (wParam.ToInt32() == WM_KEYUP || wParam.ToInt32() == WM_SYSKEYUP))
        {
            uint vk = (uint)Marshal.ReadInt32(lParam); // vkCode is first field of KBDLLHOOKSTRUCT
            if (vk == _registeredVk)
                HotkeyReleased?.Invoke(this, EventArgs.Empty);
        }
        return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private void EnsureMessageWindow()
    {
        if (_msgWindow != null) return;

        Application.Current.Dispatcher.Invoke(() =>
        {
            // Invisible helper window solely for Win32 message routing
            _msgWindow = new Window
            {
                Width = 0, Height = 0,
                WindowStyle = WindowStyle.None,
                ShowInTaskbar = false,
                Visibility = Visibility.Hidden,
            };
            _msgWindow.Show();

            var helper = new WindowInteropHelper(_msgWindow);
            helper.EnsureHandle();

            _hwndSource = HwndSource.FromHwnd(helper.Handle);
            _hwndSource.AddHook(WndProc);
        });
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
        {
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
            handled = true;
        }
        return IntPtr.Zero;
    }

    private static Key ParseKey(string name)
    {
        // Support "Left"/"Right" suffix variants: e.g. "LeftCtrl" → Key.LeftCtrl
        return Enum.TryParse<Key>(name, ignoreCase: true, out var key) ? key : Key.None;
    }

    private static uint ToWin32Modifiers(HotkeyModifiers mods)
    {
        uint result = 0;
        if (mods.HasFlag(HotkeyModifiers.Alt))   result |= 0x0001;
        if (mods.HasFlag(HotkeyModifiers.Ctrl))  result |= 0x0002;
        if (mods.HasFlag(HotkeyModifiers.Shift)) result |= 0x0004;
        // MOD_NOREPEAT (0x4000) suppresses repeat while key is held
        result |= 0x4000;
        return result;
    }

    public void Dispose()
    {
        Unregister();
        RemoveLowLevelHook();
        _hwndSource?.Dispose();
        _msgWindow?.Close();
    }
}
