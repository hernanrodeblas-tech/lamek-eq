using System.Windows;
using System.Windows.Media;
using LamekEQ.App.Services;
using LamekEQ.App.ViewModels;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.Controls;

/// <summary>
/// A function's small drawing: what it does to the sound with its current values. Filters are drawn from their real
/// response; the others (space, level, vibration…) as a picture of what they do. Off: the same, in grey.
/// </summary>
public sealed class TileGraph : FrameworkElement
{
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source), typeof(TileGraphic), typeof(TileGraph),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public TileGraphic? Source { get => (TileGraphic?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }

    /// <summary>Space left free above, for the words.</summary>
    public double Top { get; set; }
    /// <summary>Of the lower corners, as those of the frame around it.</summary>
    public double Corner { get; set; } = 9;

    public TileGraph()
    {
        IsHitTestVisible = false;
        Loaded += (_, _) => ThemeManager.Changed += InvalidateVisual;
        Unloaded += (_, _) => ThemeManager.Changed -= InvalidateVisual;
    }

    private Brush _fill = null!, _solid = null!, _quiet = null!;
    private Pen _line = null!, _quietLine = null!;

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight - Top;
        if (Source is not { } s || w < 20 || h < 12) return;
        var c = ThemeManager.Current;
        var main = s.On ? c.Accent : c.Track;
        _solid = Frozen(new SolidColorBrush(main));
        _fill = Frozen(new SolidColorBrush(ThemeManager.WithAlpha(main, (byte)(s.On ? 44 : 60))));
        _quiet = Frozen(new SolidColorBrush(c.Track));
        _line = Frozen(new Pen(_solid, 2) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        _quietLine = Frozen(new Pen(_quiet, 1.4));

        dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, ActualHeight), Corner, Corner));
        dc.PushTransform(new TranslateTransform(0, Top));
        var p = s.Profile;
        switch (s.Id)
        {
            case "Headphones" when Empty(p): Icon(dc, w, h, "\uE7F6"); break;
            case "Headphones": Response(dc, w, h, p.AutoEq is { } a ? (p with { AutoEq = a with { Enabled = true } }).CorrectionFilters(Ear.Left) : p.CorrectionFilters(Ear.Left)); break;
            case "Bass" when p.VirtualBass.Enabled && !p.Bass.Enabled: Harmonics(dc, w, h, p.VirtualBass.Amount); break;
            case "Bass": Response(dc, w, h, [new EqFilter(FilterType.LowShelf, p.Bass.FrequencyHz, p.Bass.GainDb, 0.707)], 15); break;
            case "ParametricEq": Response(dc, w, h, p.CustomFilters.Where(f => f.Enabled)); break;
            case "Exciter": Response(dc, w, h, [new EqFilter(FilterType.HighShelf, p.Exciter.FrequencyHz * 1.4, 9 * p.Exciter.Amount, 0.6)]); break;
            case "Dialogue": Response(dc, w, h, [new EqFilter(FilterType.Peak, DialogueSettings.CenterHz, p.Dialogue.MidGainDb, DialogueSettings.Q)], 7); break;
            case "Loudness": Response(dc, w, h, [new EqFilter(FilterType.LowShelf, 120, 9 * p.Loudness.Amount, 0.6), new EqFilter(FilterType.HighShelf, 9000, 4 * p.Loudness.Amount, 0.6)], 10); break;
            case "Haptic": Pulses(dc, w, h, p.Haptic.Amount); break;
            case "Surround": Space(dc, w, h, p, s.Bridge); break;
            case "Level": Level(dc, w, h, p); break;
            case "Balance": Balance(dc, w, h, p.BalanceDb); break;
        }
        dc.Pop();
        dc.Pop();
    }

    /// <summary>No headphones chosen and nothing corrected: there is no curve to draw.</summary>
    public static bool Empty(Profile p) => p.AutoEq is null && !p.CorrectionFilters(Ear.Left).Any();

    private void Icon(DrawingContext dc, double w, double h, string glyph)
    {
        var text = new FormattedText(glyph, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), Math.Clamp(h * 0.4, 16, 52), _quiet, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(text, new Point((w - text.Width) / 2, (h - text.Height) / 2));
    }

    private static T Frozen<T>(T f) where T : Freezable { f.Freeze(); return f; }

    /// <summary>The filters' own response, 20 Hz to 20 kHz.</summary>
    private void Response(DrawingContext dc, double w, double h, IEnumerable<EqFilter> filters, double range = 6)
    {
        var list = filters.ToList();
        const int n = 72;
        var db = Enumerable.Range(0, n + 1).Select(i => list.Sum(f => f.MagnitudeDb(20 * Math.Pow(1000, i / (double)n)))).ToArray();
        range = Math.Max(range, db.Max(Math.Abs));
        // What only adds gets the whole height; what also takes away is drawn around the middle.
        bool both = db.Min() < -0.3 || list.Count == 0;
        double zero = both ? h * 0.52 : h * 0.86, scale = (both ? h * 0.42 : h * 0.76) / range;
        dc.DrawLine(_quietLine, new Point(0, zero), new Point(w, zero));
        if (list.Count == 0) return;
        Curve(dc, w, h, i => zero - db[i] * scale, n);
    }

    private void Curve(DrawingContext dc, double w, double h, Func<int, double> y, int n)
    {
        var area = new StreamGeometry();
        using (var g = area.Open())
        {
            g.BeginFigure(new Point(0, h), true, true);
            for (int i = 0; i <= n; i++) g.LineTo(new Point(w * i / n, y(i)), false, false);
            g.LineTo(new Point(w, h), false, false);
        }
        var line = new StreamGeometry();
        using (var g = line.Open())
        {
            g.BeginFigure(new Point(0, y(0)), false, false);
            for (int i = 1; i <= n; i++) g.LineTo(new Point(w * i / n, y(i)), true, true);
        }
        dc.DrawGeometry(_fill, null, Frozen(area));
        dc.DrawGeometry(null, _line, Frozen(line));
    }

    /// <summary>The note the headphones cannot play, in grey, and the harmonics that make it heard.</summary>
    private void Harmonics(DrawingContext dc, double w, double h, double amount)
    {
        double step = Math.Min(26, w / 7), x = (w - step * 5) / 2;
        dc.DrawRoundedRectangle(_quiet, null, new Rect(x, h * 0.15, step * 0.45, h * 0.85), 2, 2);
        for (int i = 1; i <= 4; i++)
        {
            double bar = h * 0.85 * (0.25 + 0.75 * amount) * Math.Pow(0.72, i - 1);
            dc.DrawRoundedRectangle(_solid, null, new Rect(x + step * (i + 0.3), h - bar, step * 0.45, bar), 2, 2);
        }
    }

    private void Pulses(DrawingContext dc, double w, double h, double amount) => Curve(dc, w, h, i =>
    {
        double t = i / 160.0, beat = t * 3 % 1;
        return h * 0.5 - Math.Sin(beat * Math.PI * 9) * Math.Exp(-beat * 4) * h * 0.46 * (0.25 + 0.75 * amount);
    }, 160);

    /// <summary>The head seen from above, with the speakers where they are heard.</summary>
    private void Space(DrawingContext dc, double w, double h, Profile p, bool bridge)
    {
        // Off: the speakers it would put around, in grey.
        bool cross = !bridge && !p.Surround.Enabled && p.Crossfeed.Enabled, speakers = !cross;
        double[] angles = bridge || (speakers && p.Surround is { Upmix51: true, Upmix71: true }) ? [-30, 0, 30, -90, 90, -140, 140]
            : speakers && p.Surround.Upmix51 ? [-30, 0, 30, -110, 110] : [-30, 30];
        bool around = angles.Length > 3;
        // In front only: the front half, larger, where the tile is low; the whole circle where it fits.
        bool whole = around || (speakers && h >= 110);
        // Really round; only a strip at the foot of a card, too low for that, has it flattened. The width brings the front pair together.
        bool strip = h < 70;
        double ry = Math.Min(h * (whole ? 0.40 : 0.62), w * 0.42), rx = strip ? Math.Min(w * 0.42, ry * 2.2) : ry;
        double front = p.Surround.Enabled || bridge ? 0.6 + 0.4 * p.Surround.Width : 1;
        var centre = new Point(w / 2, whole ? h * 0.5 : h * 0.74);
        double head = Math.Clamp(ry * 0.3, 6, 26);
        if (speakers) dc.DrawEllipse(_fill, new Pen(_quiet, 1) { DashStyle = new DashStyle([3, 3], 0) }, centre, rx, ry);
        foreach (var a in angles)
        {
            double r = (Math.Abs(a) == 30 && speakers ? a * front : a) * Math.PI / 180;
            var at = new Point(centre.X + rx * Math.Sin(r), centre.Y - ry * Math.Cos(r));
            if (cross)
            {
                // Each speaker reaches its own ear and, more quietly, the other one.
                double side = Math.Sign(a);
                dc.DrawLine(_line, at, new Point(centre.X + side * head, centre.Y));
                dc.DrawLine(new Pen(_fill, 1 + 3 * p.Crossfeed.Strength), at, new Point(centre.X - side * head, centre.Y));
            }
            dc.DrawEllipse(_solid, null, at, a == 0 ? 3.5 : 4.5, a == 0 ? 3.5 : 4.5);
        }
        var text = Frozen(new SolidColorBrush(Source!.On ? ThemeManager.Current.Text : ThemeManager.Current.Muted));
        var outline = Frozen(new Pen(text, 1.8) { LineJoin = PenLineJoin.Round });
        dc.DrawEllipse(Frozen(new SolidColorBrush(ThemeManager.Current.Card)), outline, centre, head, head);
        dc.DrawLine(outline, new Point(centre.X - head * 0.25, centre.Y - head), new Point(centre.X, centre.Y - head * 1.35));
        dc.DrawLine(outline, new Point(centre.X, centre.Y - head * 1.35), new Point(centre.X + head * 0.25, centre.Y - head));
        foreach (var side in new[] { -1, 1 })
            dc.DrawRoundedRectangle(text, null, new Rect(centre.X + side * (head + 2.6) - 1.8, centre.Y - head * 0.35, 3.6, head * 0.7), 1.5, 1.5);
    }

    /// <summary>A stretch of sound as it comes, in grey, and as it leaves: evened out (night) or louder with its limit (Volume+).</summary>
    private void Level(DrawingContext dc, double w, double h, Profile p)
    {
        bool boost = p.Boost.Enabled;
        double step = 5, mid = h / 2;
        for (int i = 0; i * step < w; i++)
        {
            double own = Math.Abs(Math.Sin(i * 1.7) * Math.Sin(i * 0.33)) * 0.86 + 0.08;
            if (boost) own *= 0.55;
            double now = boost ? Math.Min(0.94, own * Math.Pow(10, p.Boost.GainDb / 20)) : own + (0.5 - own) * p.Night.Amount * 0.9;
            void Bar(Brush b, double v) => dc.DrawRectangle(b, null, new Rect(i * step + 1, mid - v * mid, 3, 2 * v * mid));
            // The taller goes behind.
            if (own > now) { Bar(_quiet, own); Bar(_solid, now); } else { Bar(_solid, now); if (Source!.On) Bar(_quiet, own); }
        }
    }

    private void Balance(DrawingContext dc, double w, double h, double db)
    {
        double y = h * 0.5, left = w * 0.14, right = w * 0.86, x = left + (right - left) * (Math.Clamp(db, -6, 6) + 6) / 12;
        dc.DrawLine(new Pen(_quiet, 3) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, new Point(left, y), new Point(right, y));
        dc.DrawLine(_quietLine, new Point(w / 2, y - 7), new Point(w / 2, y + 7));
        if (Source!.On) dc.DrawLine(new Pen(_solid, 3), new Point(w / 2, y), new Point(x, y));
        dc.DrawEllipse(_solid, null, new Point(x, y), 6, 6);
    }
}
