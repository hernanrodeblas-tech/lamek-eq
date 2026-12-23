using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Lab;

namespace LamekEQ.App.Controls;

/// <summary>
/// The 3D stage seen from above: the listener's head in the middle and a circle around it. Drag the source along the
/// circle (or use the arrow keys); in the challenge the source is hidden and a click points at where it seems to be.
/// </summary>
public sealed class StageView : FrameworkElement
{
    private static DependencyProperty Register<T>(string name, T value) => DependencyProperty.Register(
        name, typeof(T), typeof(StageView), new FrameworkPropertyMetadata(value, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty AzimuthProperty = Register(nameof(Azimuth), 0.0);
    public static readonly DependencyProperty ShowSourceProperty = Register(nameof(ShowSource), true);
    public static readonly DependencyProperty IsPlayingProperty = Register(nameof(IsPlaying), false);
    public static readonly DependencyProperty GuessProperty = Register<double?>(nameof(Guess), null);
    public static readonly DependencyProperty TruthProperty = Register<double?>(nameof(Truth), null);

    /// <summary>Degrees: 0 in front (up), 90 to the right.</summary>
    public double Azimuth { get => (double)GetValue(AzimuthProperty); set => SetValue(AzimuthProperty, value); }
    public bool ShowSource { get => (bool)GetValue(ShowSourceProperty); set => SetValue(ShowSourceProperty, value); }
    public bool IsPlaying { get => (bool)GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }
    public double? Guess { get => (double?)GetValue(GuessProperty); set => SetValue(GuessProperty, value); }
    public double? Truth { get => (double?)GetValue(TruthProperty); set => SetValue(TruthProperty, value); }

    /// <summary>The user pointed at a direction (dragging repeats it; in the challenge only the click counts).</summary>
    public event Action<double>? Pointed;

    private double? _hover;
    private static readonly Typeface Face = new("Segoe UI");

    public StageView()
    {
        Focusable = true;
        Cursor = Cursors.Hand;
        Loaded += (_, _) => { ThemeManager.Changed += InvalidateVisual; Loc.Instance.LanguageChanged += InvalidateVisual; };
        Unloaded += (_, _) => { ThemeManager.Changed -= InvalidateVisual; Loc.Instance.LanguageChanged -= InvalidateVisual; };
    }

    private Point Centre => new(ActualWidth / 2, ActualHeight / 2);
    private double Radius => Math.Max(20, Math.Min(ActualWidth, ActualHeight) / 2 - 34);

    private Point At(double azimuth, double radius)
    {
        double a = azimuth * Math.PI / 180;
        return new(Centre.X + radius * Math.Sin(a), Centre.Y - radius * Math.Cos(a));
    }

    protected override void OnRender(DrawingContext dc)
    {
        var p = ThemeManager.Current;
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip, r = Radius;
        var c = Centre;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight)); // clickable everywhere
        SolidColorBrush B(Color color, byte alpha = 255) => new(ThemeManager.WithAlpha(color, alpha));

        // The floor: a soft light from the middle, three rings, a tick every 15°.
        var glow = new RadialGradientBrush(ThemeManager.WithAlpha(p.Accent, 34), ThemeManager.WithAlpha(p.Accent, 0));
        dc.DrawEllipse(glow, null, c, r, r);
        foreach (var (k, a) in new[] { (0.38, 40), (0.69, 55), (1.0, 130) })
            dc.DrawEllipse(null, new Pen(B(p.Muted, (byte)a), k == 1 ? 1.6 : 1), c, r * k, r * k);
        for (int d = 0; d < 360; d += 15)
            dc.DrawLine(new Pen(B(p.Muted, 110), d % 90 == 0 ? 2 : 1), At(d, r - (d % 90 == 0 ? 9 : 5)), At(d, r));

        void Label(string key, double azimuth)
        {
            var text = new FormattedText(Loc.T(key), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Face, 13, B(p.SubText), dpi);
            var at = At(azimuth, r + 17);
            // Sideways labels grow away from the circle, so they never run into it.
            double x = azimuth == 90 ? at.X - 9 : azimuth == -90 ? at.X + 9 - text.Width : at.X - text.Width / 2;
            dc.DrawText(text, new Point(x, at.Y - text.Height / 2));
        }
        Label("StageFront", 0); Label("StageBack", 180); Label("StageRight", 90); Label("StageLeft", -90);

        // The head from above, looking up: ears, nose, hair line.
        double h = Math.Max(16, r * 0.17);
        var skin = B(p.Card);
        var line = new Pen(B(p.Text, 210), 1.8) { LineJoin = PenLineJoin.Round };
        dc.DrawEllipse(skin, line, new Point(c.X - h * 1.08, c.Y + h * 0.05), h * 0.2, h * 0.34);
        dc.DrawEllipse(skin, line, new Point(c.X + h * 1.08, c.Y + h * 0.05), h * 0.2, h * 0.34);
        var nose = new StreamGeometry();
        using (var g = nose.Open())
        {
            g.BeginFigure(new Point(c.X - h * 0.22, c.Y - h * 1.05), true, false);
            g.LineTo(new Point(c.X, c.Y - h * 1.42), true, true);
            g.LineTo(new Point(c.X + h * 0.22, c.Y - h * 1.05), true, true);
        }
        dc.DrawGeometry(skin, line, nose);
        dc.DrawEllipse(skin, line, c, h * 1.05, h * 1.05);

        if (ShowSource) Speaker(Azimuth, p.Accent, IsPlaying);
        else if (Guess is null && _hover is { } hover) dc.DrawEllipse(B(p.Accent, 90), null, At(hover, r), 9, 9);
        if (Guess is { } guess)
        {
            if (Truth is { } truth)
            {
                // The arc between the guess and the truth.
                double turn = LocalizationGame.Normalize(truth - guess);
                var arc = new StreamGeometry();
                using (var g = arc.Open())
                {
                    g.BeginFigure(At(guess, r), false, false);
                    g.ArcTo(At(truth, r), new Size(r, r), 0, Math.Abs(turn) > 180, turn > 0 ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, false);
                }
                dc.DrawGeometry(null, new Pen(B(p.Warn, 200), 4), arc);
                Speaker(truth, p.Accent, true);
            }
            dc.DrawEllipse(B(p.Bg), new Pen(B(p.Warn), 3), At(guess, r), 8, 8);
        }

        void Speaker(double azimuth, Color color, bool sounding)
        {
            var at = At(azimuth, r);
            dc.DrawLine(new Pen(B(color, 90), 1.5) { DashStyle = DashStyles.Dash }, At(azimuth, h * 1.7), At(azimuth, r - 16));
            if (sounding) foreach (var (size, a) in new[] { (28, 34), (21, 60) }) dc.DrawEllipse(B(color, (byte)a), null, at, size, size);
            dc.DrawEllipse(B(color), null, at, 14, 14);
            // A little loudspeaker facing the head.
            dc.PushTransform(new RotateTransform(azimuth, at.X, at.Y));
            dc.DrawRoundedRectangle(B(p.Bg), null, new Rect(at.X - 5, at.Y - 6.5, 10, 13), 2, 2);
            dc.DrawEllipse(B(color), null, new Point(at.X, at.Y + 2.2), 2.8, 2.8);
            dc.DrawEllipse(B(color), null, new Point(at.X, at.Y - 3.4), 1.3, 1.3);
            dc.Pop();
        }
    }

    private double AzimuthOf(MouseEventArgs e)
    {
        var d = e.GetPosition(this) - Centre;
        return Math.Atan2(d.X, -d.Y) * 180 / Math.PI;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Focus();
        if ((e.GetPosition(this) - Centre).Length < 6) return; // no direction in the very middle
        if (ShowSource) CaptureMouse();
        Pointed?.Invoke(AzimuthOf(e));
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (IsMouseCaptured) Pointed?.Invoke(AzimuthOf(e));
        else if (!ShowSource) { _hover = AzimuthOf(e); InvalidateVisual(); }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) => ReleaseMouseCapture();
    protected override void OnMouseLeave(MouseEventArgs e) { _hover = null; InvalidateVisual(); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        int step = e.Key switch { Key.Right or Key.Down => 5, Key.Left or Key.Up => -5, _ => 0 };
        if (step == 0 || !ShowSource) return;
        Pointed?.Invoke(LocalizationGame.Normalize(Azimuth + step));
        e.Handled = true;
    }
}
