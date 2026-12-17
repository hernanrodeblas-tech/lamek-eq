using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LamekEQ.App.Services;
using LamekEQ.App.ViewModels;

namespace LamekEQ.App.Controls;

/// <summary>
/// Turns a read-only TextBox into a shortcut recorder: pressing a combination stores it in the item's
/// Gesture; Backspace or Delete clears it. While the box has focus the global shortcuts are suspended, so
/// pressing an existing one records it instead of triggering it.
/// </summary>
public static class HotkeyBox
{
    public static readonly DependencyProperty HotkeysProperty = DependencyProperty.RegisterAttached(
        "Hotkeys", typeof(HotkeysViewModel), typeof(HotkeyBox), new PropertyMetadata(null, OnAttached));

    public static HotkeysViewModel? GetHotkeys(DependencyObject o) => (HotkeysViewModel?)o.GetValue(HotkeysProperty);
    public static void SetHotkeys(DependencyObject o, HotkeysViewModel? value) => o.SetValue(HotkeysProperty, value);

    private static void OnAttached(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox box || e.OldValue is not null) return;
        box.IsReadOnly = true;
        box.IsReadOnlyCaretVisible = false;
        box.PreviewKeyDown += OnKeyDown;
        box.GotKeyboardFocus += (_, _) => GetHotkeys(box)?.Suspend();
        box.LostKeyboardFocus += (_, _) => GetHotkeys(box)?.Resume();
    }

    private static void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox { DataContext: HotkeyItemViewModel item }) return;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Tab) return; // keep keyboard navigation
        e.Handled = true;
        if (key is Key.Back or Key.Delete && Keyboard.Modifiers == ModifierKeys.None) { item.Gesture = ""; return; }
        if (HotkeyService.GestureFor(key, Keyboard.Modifiers) is { } gesture) item.Gesture = gesture;
    }
}
