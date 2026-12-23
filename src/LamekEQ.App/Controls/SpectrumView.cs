using System.Globalization;
using System.Windows;
using System.Windows.Media;
using LamekEQ.App.Services;
using LamekEQ.App.ViewModels;

namespace LamekEQ.App.Controls;

/// <summary>Draws a <see cref="SpectrumFrame"/>: one bar per band (log frequency axis, dBFS) with peak-hold marks.</summary>
public sealed class SpectrumView : FrameworkElement
{
    public static readonly DependencyProperty FrameProperty = DependencyProperty.Register(
        nameof(Frame), typeof(SpectrumFrame), typeof(SpectrumView),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public SpectrumFrame? Frame { get => (SpectrumFrame?)GetValue(FrameProperty); set => SetValue(FrameProperty, value); }

    /// <summary>Behind another graph with the same axis (ResponseGraph): quiet bars, without grid or numbers.</summary>
    public bool IsBackdrop { get; set; }

    private static readonly double[] GridHz = [20, 50, 100, 200, 500, 1000, 2000, 5000, 10000, 20000];
    private static readonly Typeface LabelFace = new("Segoe UI");

    public SpectrumView()
    {
        Loaded += (_, _) => ThemeManager.Changed += InvalidateVisual;
        Unloaded += (_, _) => ThemeManager.Changed -= InvalidateVisual;
    }

    protected override void OnRender(DrawingContext dc)
    {
        const double left = 30, bottom = 18;
        double w = ActualWidth - left, h = ActualHeight - bottom;
        if (w <= 10 || h <= 10) return;
        var p = ThemeManager.Current;
        var grid = new SolidColorBrush(p.GraphGrid);
        var label = new SolidColorBrush(p.GraphLabel);
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        const double lo = AnalyzerViewModel.FloorDb, hi = AnalyzerViewModel.TopDb;

        double X(double hz) => left + w * Math.Log(hz / 20) / Math.Log(1000);
        double Y(double db) => h * (hi - Math.Clamp(db, lo, hi)) / (hi - lo);
        void Label(string text, double x, double y, TextAlignment align) =>
            dc.DrawText(new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, LabelFace, 11, label, dpi)
            { TextAlignment = align }, new Point(x, y));

        if (!IsBackdrop)
        {
            foreach (var hz in GridHz)
            {
                dc.DrawRectangle(grid, null, new Rect(X(hz), 0, 1, h));
                Label(hz >= 1000 ? $"{hz / 1000:0}k" : $"{hz:0}", X(hz), h + 3, TextAlignment.Center);
            }
            for (double db = -12; db >= lo; db -= 12)
            {
                dc.DrawRectangle(grid, null, new Rect(left, Y(db), w, 1));
                Label($"{db:0}", left - 5, Y(db) - 7, TextAlignment.Right);
            }
        }

        if (Frame is not { } f) return;
        // Colour by level (absolute), not by bar height: accent at the floor, warning colour near full scale.
        Brush fill = IsBackdrop ? new SolidColorBrush(ThemeManager.WithAlpha(p.Muted, 90))
            : new LinearGradientBrush(ThemeManager.WithAlpha(p.Accent, 230), ThemeManager.WithAlpha(p.Warn, 230), new Point(0, h), new Point(0, 0)) { MappingMode = BrushMappingMode.Absolute };
        fill.Freeze();
        var peak = new SolidColorBrush(p.Text);
        peak.Freeze();
        for (int b = 0; b < f.Bands.Count; b++)
        {
            double x0 = X(Math.Max(20, f.Bands[b].Lo)), x1 = X(Math.Min(20000, f.Bands[b].Hi));
            double bw = Math.Max(1, x1 - x0 - 2);
            double top = Y(f.Levels[b]);
            if (top < h - 0.5) dc.DrawRectangle(fill, null, new Rect(x0 + 1, top, bw, h - top));
            if (!IsBackdrop && f.Peaks[b] > lo + 0.5) dc.DrawRectangle(peak, null, new Rect(x0 + 1, Y(f.Peaks[b]) - 1, bw, 2));
        }
    }
}
