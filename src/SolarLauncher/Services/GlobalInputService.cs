using System.Diagnostics;
using System.Runtime.InteropServices;
using SolarLauncher.Interop;

namespace SolarLauncher.Services;

public sealed class GlobalInputService : IDisposable
{
    private readonly NativeMethods.HookProc _keyboardCallback;
    private readonly NativeMethods.HookProc _mouseCallback;
    private IntPtr _keyboardHook;
    private IntPtr _mouseHook;
    private readonly HashSet<int> _pressed = [];
    private bool _leftMouse;
    private bool _rightMouse;

    public event EventHandler<InputSnapshot>? Changed;

    public GlobalInputService()
    {
        _keyboardCallback = KeyboardHook;
        _mouseCallback = MouseHook;
    }

    public void Start()
    {
        if (_keyboardHook != IntPtr.Zero)
            return;

        using var process = Process.GetCurrentProcess();
        using var module = process.MainModule;
        var handle = NativeMethods.GetModuleHandle(module?.ModuleName);
        _keyboardHook = NativeMethods.SetWindowsHookEx(NativeMethods.WhKeyboardLl, _keyboardCallback, handle, 0);
        _mouseHook = NativeMethods.SetWindowsHookEx(NativeMethods.WhMouseLl, _mouseCallback, handle, 0);
    }

    public void Stop()
    {
        if (_keyboardHook != IntPtr.Zero)
            NativeMethods.UnhookWindowsHookEx(_keyboardHook);
        if (_mouseHook != IntPtr.Zero)
            NativeMethods.UnhookWindowsHookEx(_mouseHook);
        _keyboardHook = IntPtr.Zero;
        _mouseHook = IntPtr.Zero;
        _pressed.Clear();
        _leftMouse = false;
        _rightMouse = false;
        RaiseChanged();
    }

    private IntPtr KeyboardHook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            var data = Marshal.PtrToStructure<NativeMethods.KeyboardHookData>(lParam);
            var message = wParam.ToInt32();
            if (message is NativeMethods.WmKeyDown or NativeMethods.WmSysKeyDown)
                _pressed.Add((int)data.VirtualKeyCode);
            else if (message is NativeMethods.WmKeyUp or NativeMethods.WmSysKeyUp)
                _pressed.Remove((int)data.VirtualKeyCode);
            RaiseChanged();
        }
        return NativeMethods.CallNextHookEx(_keyboardHook, code, wParam, lParam);
    }

    private IntPtr MouseHook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            switch (wParam.ToInt32())
            {
                case NativeMethods.WmLButtonDown: _leftMouse = true; break;
                case NativeMethods.WmLButtonUp: _leftMouse = false; break;
                case NativeMethods.WmRButtonDown: _rightMouse = true; break;
                case NativeMethods.WmRButtonUp: _rightMouse = false; break;
            }
            RaiseChanged();
        }
        return NativeMethods.CallNextHookEx(_mouseHook, code, wParam, lParam);
    }

    private void RaiseChanged() => Changed?.Invoke(this, new InputSnapshot(
        _pressed.Contains(0x57),
        _pressed.Contains(0x41),
        _pressed.Contains(0x53),
        _pressed.Contains(0x44),
        _pressed.Contains(0x20),
        _pressed.Contains(0x10) || _pressed.Contains(0xA0) || _pressed.Contains(0xA1),
        _leftMouse,
        _rightMouse));

    public void Dispose() => Stop();
}

public sealed record InputSnapshot(bool W, bool A, bool S, bool D, bool Space, bool Shift, bool LeftMouse, bool RightMouse)
{
    public static InputSnapshot Empty { get; } = new(false, false, false, false, false, false, false, false);
}
