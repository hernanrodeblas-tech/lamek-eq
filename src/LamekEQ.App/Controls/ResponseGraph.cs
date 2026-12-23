using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace LamekEQ.App.Controls;

/// <summary>Draws frequency responses (X = Hz, log scale 20 Hz–20 kHz; Y = dB).</summary>
public sealed class ResponseGraph : FrameworkElement
{
    public static readonly DependencyProperty CurveProperty = DependencyProperty.Register(
        nameof(Curve), typeof(IReadOnlyList<Point>), typeof(ResponseGraph),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SecondaryCurveProperty = DependencyProperty.Register(
        nameof(SecondaryCurve), typeof(IReadOnlyList<Point>), typeof(ResponseGraph),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public IReadOnlyList<Point>? Curve { get => (IReadOnlyList<Point>?)GetValue(CurveProperty); set => SetValue(CurveProperty, value); }
    public IReadOnlyList<Point>? SecondaryCurve { get => (IReadOnlyList<Point>?)GetValue(SecondaryCurveProperty); set => SetValue(SecondaryCurveProperty, value); }

    /// <summary>Extra curves with their own style, drawn under <see cref="Curve"/> (e.g. measurement and target).</summary>
    public static readonly DependencyProperty SeriesProperty = DependencyProperty.Register(
        nameof(Series), typeof(IReadOnlyList<GraphSeries>), typeof(ResponseGraph),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public IReadOnlyList<GraphSeries>? Series { get => (IReadOnlyList<GraphSeries>?)GetValue(SeriesProperty); set => SetValue(SeriesProperty, value); }

    /// <summary>Largest dB value the vertical scale may grow to; curves beyond it are clipped.</summary>
    public static readonly DependencyProperty MaxRangeDbProperty = DependencyProperty.Register(
        nameof(MaxRangeDb), typeof(double), typeof(ResponseGraph),
        new FrameworkPropertyMetadata(double.PositiveInfinity, FrameworkPropertyMetadataOptions.AffectsRender));

    public double MaxRangeDb { get => (double)GetValue(MaxRangeDbProperty); set => SetValue(MaxRangeDbProperty, value); }

    /// <summary>Colours the area under the main curve.</summary>
    public bool Filled { get; set; }

    private static readonly double[] GridHz = [20, 50, 100, 200, 500, 1000, 2000, 5000, 10000, 20000];
    private static readonly Typeface LabelFace = new("Segoe UI");

    // Colours of the current theme (ThemeManager), rebuilt when it changes.
    private Brush _gridBrush = null!, _zeroBrush = null!, _labelBrush = null!;
    private Pen _mainPen = null!, _secondaryPen = null!;

    public ResponseGraph()
    {
        BuildPens();
        Loaded += (_, _) => Services.ThemeManager.Changed += OnThemeChanged;
        Unloaded += (_, _) => Services.ThemeManager.Changed -= OnThemeChanged;
    }

    private void OnThemeChanged() { BuildPens(); InvalidateVisual(); }

    private void BuildPens()
    {
        var p = Services.ThemeManager.Current;
        _gridBrush = Freeze(new SolidColorBrush(p.GraphGrid));
        _zeroBrush = Freeze(new SolidColorBrush(p.GraphZero));
        _labelBrush = Freeze(new SolidColorBrush(p.GraphLabel));
        _mainPen = Freeze(new Pen(Freeze(new LinearGradientBrush(p.Accent, p.Warn, 0)), 2.4) { LineJoin = PenLineJoin.Round });
        _secondaryPen = Freeze(new Pen(Freeze(new SolidColorBrush(Services.ThemeManager.WithAlpha(p.Muted, 120))), 1.4)
        { DashStyle = new DashStyle([3, 3], 0), LineJoin = PenLineJoin.Round });
    }

    private static T Freeze<T>(T f) where T : Freezable { f.Freeze(); return f; }

    protected override void OnRender(DrawingContext dc)
    {
        const double left = 30, bottom = 18;
        double w = ActualWidth - left, h = ActualHeight - bottom;
        if (w <= 10 || h <= 10) return;

        double maxAbs = 12;
        foreach (var p in (Curve ?? []).Concat(SecondaryCurve ?? []).Concat((Series ?? []).SelectMany(s => s.Points)))
            maxAbs = Math.Max(maxAbs, Math.Abs(p.Y));
        maxAbs = Math.Ceiling(Math.Min(maxAbs, MaxRangeDb) / 6) * 6;

        double X(double hz) => left + w * Math.Log(hz / 20) / Math.Log(1000);
        double Y(double db) => h / 2 - db / maxAbs * (h / 2 - 4);
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        void Label(string text, double x, double y, TextAlignment align)
        {
            var ft = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, LabelFace, 11, _labelBrush, dpi)
            { TextAlignment = align };
            dc.DrawText(ft, new Point(x, y));
        }

        foreach (var hz in GridHz)
        {
            double x = X(hz);
            dc.DrawRectangle(_gridBrush, null, new Rect(x, 0, 1, h));
            Label(hz >= 1000 ? $"{hz / 1000:0}k" : $"{hz:0}", x, h + 3, TextAlignment.Center);
        }
        for (double db = -maxAbs; db <= maxAbs; db += 6)
        {
            double y = Y(db);
            dc.DrawRectangle(db == 0 ? _zeroBrush : _gridBrush, null, new Rect(left, y, w, 1));
            Label($"{db:+0;-0;0}", left - 5, y - 7, TextAlignment.Right);
        }

        dc.PushClip(new RectangleGeometry(new Rect(left, 0, w, h)));
        foreach (var s in Series ?? [])
        {
            var pen = new Pen(new SolidColorBrush(s.Color), s.Thickness) { LineJoin = PenLineJoin.Round };
            if (s.Dashed) pen.DashStyle = new DashStyle([4, 3], 0);
            pen.Freeze();
            DrawCurve(dc, s.Points, pen, X, Y);
        }
        if (Filled) FillUnder(dc, Curve, h, X, Y);
        DrawCurve(dc, SecondaryCurve, _secondaryPen, X, Y);
        DrawCurve(dc, Curve, _mainPen, X, Y);
        dc.Pop();
    }

    private static void FillUnder(DrawingContext dc, IReadOnlyList<Point>? pts, double bottom, Func<double, double> x, Func<double, double> y)
    {
        if (pts is not { Count: > 1 }) return;
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(x(pts[0].X), bottom), true, true);
            foreach (var p in pts) ctx.LineTo(new Point(x(p.X), y(p.Y)), false, false);
            ctx.LineTo(new Point(x(pts[^1].X), bottom), false, false);
        }
        geo.Freeze();
        dc.DrawGeometry(Freeze(new SolidColorBrush(Services.ThemeManager.WithAlpha(Services.ThemeManager.Current.Accent, 34))), null, geo);
    }

    private static void DrawCurve(DrawingContext dc, IReadOnlyList<Point>? pts, Pen pen, Func<double, double> x, Func<double, double> y)
    {
        if (pts is not { Count: > 1 }) return;
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(x(pts[0].X), y(pts[0].Y)), false, false);
            for (int i = 1; i < pts.Count; i++) ctx.LineTo(new Point(x(pts[i].X), y(pts[i].Y)), true, false);
        }
        geo.Freeze();
        dc.DrawGeometry(null, pen, geo);
    }
}

/// <summary>One styled curve for <see cref="ResponseGraph.Series"/>.</summary>
public sealed record GraphSeries(IReadOnlyList<Point> Points, Color Color, double Thickness = 1.6, bool Dashed = false);
