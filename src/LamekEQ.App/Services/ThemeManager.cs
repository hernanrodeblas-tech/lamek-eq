using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.Services;

/// <summary>Every colour the interface uses, for one theme and accent.</summary>
public sealed record Palette
{
    public required bool IsLight { get; init; }
    public required Color Bg, Panel, Card, CardHover, Stroke, Inset, Track, Text, SubText, Muted, Accent, Warn, Danger;
    public required Color GraphGrid, GraphZero, GraphLabel;

    public Color AccentSoft => ThemeManager.Mix(Card, Accent, IsLight ? 0.14 : 0.18);
    /// <summary>Text drawn on the accent colour: dark on bright accents, white on deep ones.</summary>
    public Color OnAccent => ThemeManager.Luminance(Accent) > 0.4 ? ThemeManager.Mix(Accent, Colors.Black, 0.85) : Colors.White;
    public Color InfoSoft => ThemeManager.Mix(Card, Accent, 0.08);
    public Color InfoSoftStroke => ThemeManager.Mix(Card, Accent, 0.30);
    public Color WarnSoft => ThemeManager.Mix(Card, Warn, 0.10);
    public Color WarnSoftStroke => ThemeManager.Mix(Card, Warn, 0.35);
    public Color WarnBadge => ThemeManager.Mix(Card, Warn, 0.18);
}

/// <summary>
/// Applies the chosen theme (dark, light, pure black, or following Windows) and accent colour to the whole interface,
/// live: it replaces the brushes that every window refers to with DynamicResource, colours the title bars to match,
/// and raises <see cref="Changed"/> for what is drawn in code (graph, tray menu).
/// </summary>
public static class ThemeManager
{
    public static AppTheme Theme { get; private set; } = AppTheme.Dark;
    public static AccentColor AccentChoice { get; private set; } = AccentColor.Teal;
    public static Palette Current { get; private set; } = Build(AppTheme.Dark, AccentColor.Teal);

    /// <summary>Raised on the UI thread after the colours changed.</summary>
    public static event Action? Changed;

    private static bool _hooked;

    /// <summary>Accent colours offered in Settings: the dark-theme shade and the deeper one used on light backgrounds.</summary>
    public static (Color Dark, Color Light) AccentShades(AccentColor accent) => accent switch
    {
        AccentColor.Blue => (Rgb(0x60A5FA), Rgb(0x2563EB)),
        AccentColor.Violet => (Rgb(0xA78BFA), Rgb(0x7C3AED)),
        AccentColor.Green => (Rgb(0x4ADE80), Rgb(0x16A34A)),
        AccentColor.Amber => (Rgb(0xFBBF24), Rgb(0xD97706)),
        AccentColor.Pink => (Rgb(0xF472B6), Rgb(0xDB2777)),
        AccentColor.Red => (Rgb(0xF87171), Rgb(0xDC2626)),
        AccentColor.Windows => (WindowsAccent(), WindowsAccent()),
        _ => (Rgb(0x2DD4BF), Rgb(0x0D9488)),
    };

    public static void Apply(AppTheme theme, AccentColor accent)
    {
        Theme = theme;
        AccentChoice = accent;
        Current = Build(theme, accent);
        var app = Application.Current;
        if (app is null) return;

        var p = Current;
        void Set(string key, Color c) { var b = new SolidColorBrush(c); b.Freeze(); app.Resources[key] = b; }
        Set("Bg", p.Bg); Set("Panel", p.Panel); Set("Card", p.Card); Set("CardHover", p.CardHover); Set("Stroke", p.Stroke);
        Set("Inset", p.Inset); Set("Track", p.Track); Set("Text", p.Text); Set("SubText", p.SubText); Set("Muted", p.Muted);
        Set("Accent", p.Accent); Set("AccentSoft", p.AccentSoft); Set("OnAccent", p.OnAccent);
        Set("InfoSoft", p.InfoSoft); Set("InfoSoftStroke", p.InfoSoftStroke);
        Set("Warn", p.Warn); Set("WarnSoft", p.WarnSoft); Set("WarnSoftStroke", p.WarnSoftStroke); Set("WarnBadge", p.WarnBadge);
        Set("Danger", p.Danger);
        Set("GraphGrid", p.GraphGrid); Set("GraphZero", p.GraphZero); Set("GraphLabel", p.GraphLabel);

        if (!_hooked)
        {
            _hooked = true;
            // Every window gets a title bar in the theme's colours as soon as it has a handle.
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((s, _) => StyleTitleBar((Window)s)));
            // "Follow Windows" and the Windows accent track the system settings while the app runs.
            SystemEvents.UserPreferenceChanged += (_, e) =>
            {
                if (e.Category is not (UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.VisualStyle)) return;
                if (Theme != AppTheme.System && AccentChoice != AccentColor.Windows) return;
                app.Dispatcher.BeginInvoke(() =>
                {
                    var next = Build(Theme, AccentChoice);
                    if (next != Current) Apply(Theme, AccentChoice);
                });
            };
        }
        foreach (Window w in app.Windows) StyleTitleBar(w);
        Changed?.Invoke();
    }

    public static Palette Build(AppTheme theme, AccentColor accent)
    {
        bool light = theme == AppTheme.Light || (theme == AppTheme.System && WindowsUsesLightTheme());
        var (darkAccent, lightAccent) = AccentShades(accent);
        Color a = light ? lightAccent : darkAccent;
        if (accent == AccentColor.Windows)
        {
            // The system accent may be anything: keep it readable on this background.
            double lum = Luminance(a);
            if (!light && lum < 0.30) a = Mix(a, Colors.White, Math.Min(0.6, (0.30 - lum) * 2.2));
            if (light && lum > 0.35) a = Mix(a, Colors.Black, Math.Min(0.6, (lum - 0.35) * 1.6));
        }

        if (light)
            return new Palette
            {
                IsLight = true,
                Bg = Rgb(0xF3F5F9), Panel = Rgb(0xE9EDF3), Card = Rgb(0xFFFFFF), CardHover = Rgb(0xEEF1F6), Stroke = Rgb(0xD8DDE6),
                Inset = Rgb(0xF1F3F7), Track = Rgb(0xCBD2DD), Text = Rgb(0x161A23), SubText = Rgb(0x5B6475), Muted = Rgb(0x64748B),
                Accent = a, Warn = Rgb(0xB45309), Danger = Rgb(0xDC2626),
                GraphGrid = Color.FromArgb(22, 0, 0, 0), GraphZero = Color.FromArgb(70, 0, 0, 0), GraphLabel = Color.FromArgb(160, 0x40, 0x48, 0x58),
            };
        // Following Windows means light or pure black: the plain dark theme is a choice of its own.
        if (theme == AppTheme.Oled || theme == AppTheme.System)
            return new Palette
            {
                IsLight = false,
                Bg = Rgb(0x000000), Panel = Rgb(0x060607), Card = Rgb(0x0F0F12), CardHover = Rgb(0x1A1A1F), Stroke = Rgb(0x222228),
                Inset = Rgb(0x060607), Track = Rgb(0x33333B), Text = Rgb(0xEDEDF0), SubText = Rgb(0x8E8E99), Muted = Rgb(0x9A9AA6),
                Accent = a, Warn = Rgb(0xF59E0B), Danger = Rgb(0xF87171),
                GraphGrid = Color.FromArgb(28, 255, 255, 255), GraphZero = Color.FromArgb(70, 255, 255, 255), GraphLabel = Color.FromArgb(130, 220, 220, 228),
            };
        return new Palette
        {
            IsLight = false,
            Bg = Rgb(0x0F1117), Panel = Rgb(0x171A22), Card = Rgb(0x1D212B), CardHover = Rgb(0x252A36), Stroke = Rgb(0x2A2F3C),
            Inset = Rgb(0x12151C), Track = Rgb(0x3A4050), Text = Rgb(0xE6E9F0), SubText = Rgb(0x8B93A7), Muted = Rgb(0x94A3B8),
            Accent = a, Warn = Rgb(0xF59E0B), Danger = Rgb(0xF87171),
            GraphGrid = Color.FromArgb(28, 255, 255, 255), GraphZero = Color.FromArgb(70, 255, 255, 255), GraphLabel = Color.FromArgb(130, 220, 225, 235),
        };
    }

    // ---- colour helpers ----

    public static Color Rgb(int rgb) => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);

    public static Color Mix(Color from, Color to, double t) => Color.FromArgb(
        (byte)Math.Round(from.A + (to.A - from.A) * t), (byte)Math.Round(from.R + (to.R - from.R) * t),
        (byte)Math.Round(from.G + (to.G - from.G) * t), (byte)Math.Round(from.B + (to.B - from.B) * t));

    /// <summary>Relative luminance (sRGB, 0..1).</summary>
    public static double Luminance(Color c)
    {
        static double Lin(byte v) { double s = v / 255.0; return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    }

    public static Color WithAlpha(Color c, byte alpha) => Color.FromArgb(alpha, c.R, c.G, c.B);

    public static System.Drawing.Color ToDrawing(Color c) => System.Drawing.Color.FromArgb(c.A, c.R, c.G, c.B);

    // ---- Windows settings ----

    public static bool WindowsUsesLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v != 0;
        }
        catch { return false; }
    }

    /// <summary>The Windows accent colour (Settings › Personalisation › Colours), or the default teal.</summary>
    public static Color WindowsAccent()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            if (key?.GetValue("AccentColor") is int abgr)
                return Color.FromRgb((byte)abgr, (byte)(abgr >> 8), (byte)(abgr >> 16));
        }
        catch { /* fall through */ }
        return Rgb(0x2DD4BF);
    }

    // ---- title bar ----

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    private const int DwmUseImmersiveDarkMode = 20, DwmCaptionColor = 35, DwmTextColor = 36;

    /// <summary>Dark or light title bar, coloured like the window background on Windows 11.</summary>
    public static void StyleTitleBar(Window w)
    {
        var hwnd = new WindowInteropHelper(w).Handle;
        if (hwnd == IntPtr.Zero) return;
        var p = Current;
        int dark = p.IsLight ? 0 : 1;
        DwmSetWindowAttribute(hwnd, DwmUseImmersiveDarkMode, ref dark, sizeof(int));
        int caption = p.Bg.R | p.Bg.G << 8 | p.Bg.B << 16; // COLORREF
        int text = p.Text.R | p.Text.G << 8 | p.Text.B << 16;
        DwmSetWindowAttribute(hwnd, DwmCaptionColor, ref caption, sizeof(int)); // ignored before Windows 11
        DwmSetWindowAttribute(hwnd, DwmTextColor, ref text, sizeof(int));
    }
}
