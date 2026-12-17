using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using LamekEQ.App.Services;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.Controls;

/// <summary>
/// The vibration range on a 15–150 Hz log axis: the boost curve the plugin applies (HapticBand), with three handles to
/// drag — where the range starts, the peak, and where it ends. Low ≤ peak ≤ high always holds: moving the peak past
/// an edge pushes that edge along. Arrow keys move the handle last used (Shift: in bigger steps).
/// </summary>
public sealed class VibrationRangeView : FrameworkElement
{
    public static readonly DependencyProperty LowProperty = Register(nameof(Low), 15);
    public static readonly DependencyProperty PeakProperty = Register(nameof(Peak), 48);
    public static readonly DependencyProperty HighProperty = Register(nameof(High), 80);
    public static readonly DependencyProperty AmountProperty = Register(nameof(Amount), 0.5);

    private static DependencyProperty Register(string name, double value) => DependencyProperty.Register(
        name, typeof(double), typeof(VibrationRangeView),
        new FrameworkPropertyMetadata(value, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public double Low { get => (double)GetValue(LowProperty); set => SetValue(LowProperty, value); }
    public double Peak { get => (double)GetValue(PeakProperty); set => SetValue(PeakProperty, value); }
    public double High { get => (double)GetValue(HighProperty); set => SetValue(HighProperty, value); }
    /// <summary>0..1 strength, only for the height of the drawn curve.</summary>
    public double Amount { get => (double)GetValue(AmountProperty); set => SetValue(AmountProperty, value); }

    private const double MinHz = HapticSettings.MinHz, MaxHz = HapticSettings.MaxHz;
    private const double Pad = 12, Bottom = 18, TopDb = 15;
    private static readonly double[] GridHz = [20, 30, 50, 80, 100, 150];
    private static readonly Typeface Face = new("Segoe UI");

    private enum Handle { None, Low, Peak, High }
    private Handle _drag, _hover, _last = Handle.Peak;

    public VibrationRangeView()
    {
        Focusable = true;
        Cursor = Cursors.Hand;
        Loaded += (_, _) => ThemeManager.Changed += InvalidateVisual;
        Unloaded += (_, _) => ThemeManager.Changed -= InvalidateVisual;
    }

    private double W => Math.Max(10, ActualWidth - 2 * Pad);
    private double H => Math.Max(10, ActualHeight - Bottom - 6);
    private double X(double hz) => Pad + W * Math.Log(Math.Clamp(hz, MinHz, MaxHz) / MinHz) / Math.Log(MaxHz / MinHz);
    private double Hz(double x) => Math.Round(MinHz * Math.Pow(MaxHz / MinHz, Math.Clamp((x - Pad) / W, 0, 1)));
    private double Y(double db) => 6 + H * (1 - Math.Clamp(db, 0, TopDb) / TopDb);

    protected override void OnRender(DrawingContext dc)
    {
        var p = ThemeManager.Current;
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var bg = new SolidColorBrush(p.Inset);
        dc.DrawRoundedRectangle(bg, null, new Rect(0, 0, ActualWidth, ActualHeight), 8, 8);
        var grid = new Pen(new SolidColorBrush(p.GraphGrid), 1);
        var label = new SolidColorBrush(p.GraphLabel);
        foreach (var hz in GridHz)
        {
            dc.DrawLine(grid, new Point(X(hz), 6), new Point(X(hz), 6 + H));
            var t = new FormattedText($"{hz:0}", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Face, 10, label, dpi);
            dc.DrawText(t, new Point(X(hz) - t.Width / 2, 6 + H + 2));
        }

        // The boost curve (drawn at least at 60 % strength so its shape is readable when the strength is low).
        var (low, peak, high) = (Math.Min(Low, Peak), Peak, Math.Max(High, Peak));
        double amount = Math.Max(Amount, 0.6);
        var curve = new StreamGeometry();
        using (var g = curve.Open())
        {
            g.BeginFigure(new Point(X(MinHz), Y(0)), true, true);
            for (double x = Pad; x <= Pad + W + 0.5; x += 2)
                g.LineTo(new Point(x, Y(HapticBand.GainDb(MinHz * Math.Pow(MaxHz / MinHz, (x - Pad) / W), low, peak, high, amount))), true, true);
            g.LineTo(new Point(X(MaxHz), Y(0)), true, true);
        }
        curve.Freeze();
        var fill = new LinearGradientBrush(ThemeManager.WithAlpha(p.Accent, 150), ThemeManager.WithAlpha(p.Accent, 25), 90);
        dc.DrawGeometry(fill, new Pen(new SolidColorBrush(p.Accent), 1.5), curve);

        // Range shading and handles.
        dc.DrawRectangle(new SolidColorBrush(ThemeManager.WithAlpha(p.Accent, 22)), null, new Rect(X(low), 6, Math.Max(1, X(high) - X(low)), H));
        DrawHandle(dc, Handle.Low, X(low), p, dpi, $"{low:0}");
        DrawHandle(dc, Handle.High, X(high), p, dpi, $"{high:0}");
        DrawHandle(dc, Handle.Peak, X(peak), p, dpi, $"{peak:0} Hz");
    }

    private void DrawHandle(DrawingContext dc, Handle h, double x, Palette p, double dpi, string text)
    {
        bool hot = _drag == h || _hover == h || (IsKeyboardFocused && _last == h);
        var color = h == Handle.Peak ? p.Accent : p.Text;
        dc.DrawLine(new Pen(new SolidColorBrush(ThemeManager.WithAlpha(color, (byte)(hot ? 230 : 150))), h == Handle.Peak ? 2 : 1.5)
            { DashStyle = h == Handle.Peak ? null : DashStyles.Dash }, new Point(x, 6), new Point(x, 6 + H));
        double knobY = h == Handle.Peak ? 14 : 6 + H - 10;
        dc.DrawEllipse(new SolidColorBrush(color), new Pen(new SolidColorBrush(p.Card), 2), new Point(x, knobY), hot ? 7 : 6, hot ? 7 : 6);
        var t = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Face, 11, new SolidColorBrush(p.Text), dpi);
        // Labels go beside the knob, never under it: the start's to the left and the others to the right, each
        // switching sides when there is no room at the graph's edge (15 Hz used to show as "1" behind the knob).
        double left = x - t.Width - 9, right = x + 9;
        bool roomLeft = left >= 2, roomRight = right + t.Width <= ActualWidth - 2;
        double tx = h == Handle.Low ? (roomLeft ? left : right) : (roomRight ? right : left);
        dc.DrawText(t, new Point(tx, knobY - t.Height / 2));
    }

    private Handle HitTest(Point pt)
    {
        var (low, peak, high) = (Math.Min(Low, Peak), Peak, Math.Max(High, Peak));
        var options = new[] { (Handle.Peak, X(peak)), (Handle.Low, X(low)), (Handle.High, X(high)) };
        var best = options.MinBy(o => Math.Abs(o.Item2 - pt.X) + (o.Item1 == Handle.Peak && pt.Y < 6 + H / 2 ? -4 : 0));
        return Math.Abs(best.Item2 - pt.X) <= 14 ? best.Item1 : Handle.None;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Focus();
        _drag = HitTest(e.GetPosition(this));
        if (_drag == Handle.None) _drag = Handle.Peak; // a click elsewhere moves the peak there
        _last = _drag;
        CaptureMouse();
        Move(_drag, Hz(e.GetPosition(this).X));
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var pt = e.GetPosition(this);
        if (_drag != Handle.None) Move(_drag, Hz(pt.X));
        else
        {
            var h = HitTest(pt);
            if (h != _hover) { _hover = h; InvalidateVisual(); }
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        _drag = Handle.None;
        ReleaseMouseCapture();
        InvalidateVisual();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        if (_hover != Handle.None) { _hover = Handle.None; InvalidateVisual(); }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        double factor = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 1.12 : 1.03;
        double current = _last switch { Handle.Low => Low, Handle.High => High, _ => Peak };
        switch (e.Key)
        {
            case Key.Left: case Key.Down: Move(_last, Math.Round(current / factor)); break;
            case Key.Right: case Key.Up: Move(_last, Math.Round(current * factor)); break;
            case Key.Tab when !Keyboard.Modifiers.HasFlag(ModifierKeys.Control):
                // Tab inside the graph walks its three handles before leaving it.
                var next = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)
                    ? _last switch { Handle.High => Handle.Peak, Handle.Peak => Handle.Low, _ => Handle.None }
                    : _last switch { Handle.Low => Handle.Peak, Handle.Peak => Handle.High, _ => Handle.None };
                if (next == Handle.None) return;
                _last = next;
                InvalidateVisual();
                break;
            default: return;
        }
        e.Handled = true;
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) => InvalidateVisual();
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) => InvalidateVisual();

    /// <summary>Moves one handle, keeping low ≤ peak ≤ high (the peak pushes the edges; an edge stops at the peak).</summary>
    private void Move(Handle h, double hz)
    {
        hz = Math.Clamp(hz, MinHz, MaxHz);
        switch (h)
        {
            case Handle.Low: Low = Math.Min(hz, Peak); break;
            case Handle.High: High = Math.Max(hz, Peak); break;
            case Handle.Peak:
                Peak = hz;
                if (Low > hz) Low = hz;
                if (High < hz) High = hz;
                break;
        }
    }
}
