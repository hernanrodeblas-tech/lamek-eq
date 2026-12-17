using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.Services;

/// <summary>
/// System-wide keyboard shortcuts (RegisterHotKey) on a hidden message-only window, so they work while the
/// app sits in the notification area.
/// </summary>
public sealed class HotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const uint ModAlt = 0x1, ModControl = 0x2, ModShift = 0x4, ModWin = 0x8, ModNoRepeat = 0x4000;

    [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private readonly HwndSource _window;
    private readonly Dictionary<int, HotkeyAction> _registered = [];

    public event Action<HotkeyAction>? Pressed;

    public HotkeyService()
    {
        _window = new HwndSource(new HwndSourceParameters("LamekEQ.Hotkeys") { ParentWindow = new IntPtr(-3) }); // HWND_MESSAGE
        _window.AddHook(WndProc);
    }

    /// <summary>Registers the bindings; returns the actions whose shortcut is invalid or already taken by another program.</summary>
    public IReadOnlySet<HotkeyAction> Apply(HotkeySettings settings)
    {
        foreach (var id in _registered.Keys) UnregisterHotKey(_window.Handle, id);
        _registered.Clear();
        var failed = new HashSet<HotkeyAction>();
        if (!settings.Enabled) return failed;

        int nextId = 1;
        foreach (var b in settings.Bindings)
        {
            if (string.IsNullOrWhiteSpace(b.Gesture)) continue;
            if (!HotkeyGesture.TryParse(b.Gesture, out var g) || VirtualKey(g!.Key) is not { } vk) { failed.Add(b.Action); continue; }
            uint mods = ModNoRepeat | (g.Ctrl ? ModControl : 0) | (g.Alt ? ModAlt : 0) | (g.Shift ? ModShift : 0) | (g.Win ? ModWin : 0);
            int id = nextId++;
            if (RegisterHotKey(_window.Handle, id, mods, vk)) _registered[id] = b.Action;
            else failed.Add(b.Action);
        }
        return failed;
    }

    /// <summary>Virtual-key code for a WPF key name ("E", "F12", "1" → D1…).</summary>
    public static uint? VirtualKey(string keyName)
    {
        var name = keyName.Length == 1 && char.IsDigit(keyName[0]) ? "D" + keyName : keyName;
        return Enum.TryParse<Key>(name, ignoreCase: true, out var key) && key != Key.None
            ? (uint)KeyInterop.VirtualKeyFromKey(key)
            : null;
    }

    /// <summary>Gesture text for a key press in a shortcut box; null while only modifiers are held.</summary>
    public static string? GestureFor(Key key, ModifierKeys modifiers)
    {
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin or Key.System or Key.None) return null;
        var name = key is >= Key.D0 and <= Key.D9 ? ((int)(key - Key.D0)).ToString() : key.ToString();
        var text = string.Join('+', new[]
        {
            modifiers.HasFlag(ModifierKeys.Control) ? "Ctrl" : null,
            modifiers.HasFlag(ModifierKeys.Alt) ? "Alt" : null,
            modifiers.HasFlag(ModifierKeys.Shift) ? "Shift" : null,
            modifiers.HasFlag(ModifierKeys.Windows) ? "Win" : null,
            name,
        }.Where(s => s is not null));
        return HotkeyGesture.TryParse(text, out var g) ? g!.ToString() : null;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && _registered.TryGetValue(wParam.ToInt32(), out var action))
        {
            handled = true;
            Pressed?.Invoke(action);
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        foreach (var id in _registered.Keys) UnregisterHotKey(_window.Handle, id);
        _registered.Clear();
        _window.RemoveHook(WndProc);
        _window.Dispose();
    }
}
