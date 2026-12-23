using System.Windows;
using System.Windows.Media;
using LamekEQ.App.Services;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.Controls;

/// <summary>A small sketch of a view, to choose it by its shape.</summary>
public sealed class ViewSketch : FrameworkElement
{
    public static readonly DependencyProperty LayoutProperty = DependencyProperty.Register(
        nameof(View), typeof(DashboardLayout), typeof(ViewSketch),
        new FrameworkPropertyMetadata(DashboardLayout.Cards, FrameworkPropertyMetadataOptions.AffectsRender));

    public DashboardLayout View { get => (DashboardLayout)GetValue(LayoutProperty); set => SetValue(LayoutProperty, value); }

    public ViewSketch()
    {
        IsHitTestVisible = false;
        Loaded += (_, _) => ThemeManager.Changed += InvalidateVisual;
        Unloaded += (_, _) => ThemeManager.Changed -= InvalidateVisual;
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 40 || h < 30) return;
        var p = ThemeManager.Current;
        Brush box = new SolidColorBrush(ThemeManager.WithAlpha(p.Muted, 80)), dim = new SolidColorBrush(ThemeManager.WithAlpha(p.Muted, 45)), lit = new SolidColorBrush(p.Accent);
        var line = new Pen(lit, 1.6) { LineJoin = PenLineJoin.Round };
        // In hundredths of the sketch, so every view is drawn on the same grid.
        void Box(Brush b, double x, double y, double bw, double bh, double r = 2) =>
            dc.DrawRoundedRectangle(b, null, new Rect(x * w / 100, y * h / 100, bw * w / 100, bh * h / 100), r, r);
        void Wave(double x, double y, double bw, double bh)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
                for (int i = 0; i <= 24; i++)
                {
                    double t = i / 24.0, v = 0.5 + 0.38 * Math.Cos(t * 7) * Math.Exp(-t * 1.6);
                    var at = new Point((x + bw * t) * w / 100, (y + bh * (1 - v)) * h / 100);
                    if (i == 0) c.BeginFigure(at, false, false); else c.LineTo(at, true, true);
                }
            dc.DrawGeometry(null, line, g);
        }

        switch (View)
        {
            case DashboardLayout.Cards:
                Box(box, 0, 0, 100, 26); Wave(4, 3, 92, 20);
                Box(box, 0, 32, 48, 30); Box(box, 52, 32, 48, 44); Box(box, 0, 68, 48, 32); Box(box, 52, 82, 48, 18);
                break;
            case DashboardLayout.Cockpit:
                Box(dim, 0, 0, 100, 30); Wave(3, 3, 94, 24);
                Box(box, 0, 38, 20, 44);
                Box(box, 25, 38, 23, 19); Box(box, 51, 38, 23, 19); Box(box, 25, 63, 23, 19); Box(box, 51, 63, 23, 19);
                Box(box, 79, 38, 21, 19); Box(box, 79, 63, 21, 19);
                Wave(27, 42, 19, 13); Wave(2, 50, 16, 26);
                Box(dim, 0, 90, 100, 10); Box(lit, 25, 94, 45, 2.5, 1);
                break;
            case DashboardLayout.Zones:
                Box(dim, 0, 0, 100, 20); Wave(3, 1, 94, 18);
                foreach (double y in new[] { 27.0, 64 })
                {
                    Box(lit, 0, y, 14, 3, 1);
                    Box(box, 0, y + 6, 48, 18); Box(box, 52, y + 6, 48, 18);
                    Box(dim, 0, y + 27, 20, 6); Box(dim, 23, y + 27, 20, 6);
                }
                break;
            case DashboardLayout.Groups:
                for (int i = 0; i < 4; i++) { Box(box, 0, i * 26, 100, 21); Box(lit, 4, i * 26 + 7, 7, 7); Box(dim, 16, i * 26 + 8, 50, 5); }
                break;
            case DashboardLayout.Chain:
                for (int i = 0; i < 4; i++) { Box(i == 1 ? lit : box, i * 26.5, 0, 20.5, 22); if (i < 3) Box(dim, i * 26.5 + 20.5, 10, 6, 2, 0); }
                Box(box, 0, 32, 100, 34); Box(box, 0, 72, 48, 28); Box(box, 52, 72, 48, 28);
                break;
            case DashboardLayout.Index:
                Box(dim, 0, 0, 34, 10);
                for (int i = 0; i < 7; i++) Box(i == 2 ? lit : box, 0, 16 + i * 12, i % 3 == 0 ? 26 : 32, 6);
                Box(box, 40, 0, 60, 55); Box(box, 40, 62, 60, 38); Wave(43, 66, 54, 30);
                break;
        }
    }
}
