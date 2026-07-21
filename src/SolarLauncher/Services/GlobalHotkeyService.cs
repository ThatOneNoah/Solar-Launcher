using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using SolarLauncher.Interop;

namespace SolarLauncher.Services;

public sealed class GlobalHotkeyService : IDisposable
{
    private const int HotkeyId = 0x534F;
    private HwndSource? _source;
    private IntPtr _window;

    public event EventHandler? Pressed;

    public bool Register(Window owner, string gesture)
    {
        Unregister();
        if (!TryParse(gesture, out var modifiers, out var key))
            return false;

        _window = new WindowInteropHelper(owner).Handle;
        if (_window == IntPtr.Zero)
            return false;
        _source = HwndSource.FromHwnd(_window);
        _source?.AddHook(WindowMessageHook);
        if (NativeMethods.RegisterHotKey(_window, HotkeyId, modifiers, (uint)KeyInterop.VirtualKeyFromKey(key)))
            return true;

        _source?.RemoveHook(WindowMessageHook);
        _source = null;
        _window = IntPtr.Zero;
        return false;
    }

    public static bool TryFormat(Key key, ModifierKeys modifiers, out string gesture)
    {
        gesture = string.Empty;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or
            Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.System or Key.None)
            return false;

        var parts = new List<string>();
        if (modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (modifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        if (parts.Count == 0 && key is not (>= Key.F1 and <= Key.F24))
            return false;
        parts.Add(key.ToString());
        gesture = string.Join(" + ", parts);
        return true;
    }

    private static bool TryParse(string gesture, out uint modifiers, out Key key)
    {
        modifiers = 0;
        key = Key.None;
        foreach (var part in gesture.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            switch (part.ToLowerInvariant())
            {
                case "ctrl":
                case "control": modifiers |= 0x0002; break;
                case "alt": modifiers |= 0x0001; break;
                case "shift": modifiers |= 0x0004; break;
                case "win":
                case "windows": modifiers |= 0x0008; break;
                default:
                    if (!Enum.TryParse(part, true, out key))
                        return false;
                    break;
            }
        }
        return key != Key.None;
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == NativeMethods.WmHotKey && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            Pressed?.Invoke(this, EventArgs.Empty);
        }
        return IntPtr.Zero;
    }

    public void Unregister()
    {
        if (_window != IntPtr.Zero)
            NativeMethods.UnregisterHotKey(_window, HotkeyId);
        _source?.RemoveHook(WindowMessageHook);
        _source = null;
        _window = IntPtr.Zero;
    }

    public void Dispose() => Unregister();
}
