using System.Windows;
using System.Windows.Controls;

namespace LamekEQ.App.Controls;

/// <summary>
/// The cockpit's four zones: in one row when there is room (the tone, which has the most, twice as wide), otherwise in
/// two rows of two. The zones of a row share its height.
/// </summary>
public sealed class ZonesPanel : Panel
{
    public double Gap { get; set; } = 14;
    public double OneRowFrom { get; set; } = 760;

    private readonly List<Rect> _rects = [];

    private static (int Row, double Units)[] Places(int count, bool oneRow) =>
        count != 4 ? Enumerable.Range(0, count).Select(i => (oneRow ? 0 : i / 2, 1.0)).ToArray()
        : oneRow ? [(0, 1.05), (0, 2), (0, 1.15), (0, 1.05)]
        : [(0, 1), (0, 3), (1, 1), (1, 3)];

    protected override Size MeasureOverride(Size available)
    {
        double width = double.IsInfinity(available.Width) ? 900 : available.Width;
        var children = InternalChildren.Cast<UIElement>().ToList();
        var shown = children.Where(c => c.Visibility != Visibility.Collapsed).ToList();
        foreach (var c in children.Except(shown)) c.Measure(new Size(0, 0));
        var places = Places(shown.Count, width >= OneRowFrom);
        _rects.Clear();
        double top = 0;
        foreach (var row in places.Select((p, i) => (p, i)).GroupBy(x => x.p.Row))
        {
            double unit = (width - Gap * (row.Count() - 1)) / row.Sum(x => x.p.Units), left = 0, height = 0;
            var widths = new List<double>();
            foreach (var (p, i) in row)
            {
                widths.Add(p.Units * unit);
                shown[i].Measure(new Size(p.Units * unit, double.PositiveInfinity));
                height = Math.Max(height, shown[i].DesiredSize.Height);
            }
            foreach (var w in widths) { _rects.Add(new Rect(left, top, w, height)); left += w + Gap; }
            top += height + Gap;
        }
        return new Size(width, Math.Max(0, top - Gap));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        // More height than needed (a tall window): shared among the rows.
        var tops = _rects.Select(r => r.Top).Distinct().ToList();
        double extra = tops.Count == 0 ? 0 : Math.Max(0, finalSize.Height - _rects.Max(r => r.Bottom)) / tops.Count;
        int i = 0;
        foreach (UIElement c in InternalChildren)
        {
            if (c.Visibility == Visibility.Collapsed || i >= _rects.Count) { c.Arrange(new Rect(0, 0, 0, 0)); continue; }
            var r = _rects[i++];
            c.Arrange(new Rect(r.Left, r.Top + extra * tops.IndexOf(r.Top), r.Width, r.Height + extra));
        }

        return finalSize;
    }
}

/// <summary>
/// A zone's tiles: as many columns as fit, all rows as tall as each other and filling the zone. When the last row would
/// be left short, the first tile takes the spare places; a tile alone takes the whole zone.
/// </summary>
public sealed class TilePanel : Panel
{
    public double Gap { get; set; } = 8;
    /// <summary>A column is added when all of them are at least this wide.</summary>
    public double TileWidth { get; set; } = 134;
    /// <summary>The least; a zone with room to spare makes them taller.</summary>
    public double TileHeight { get; set; } = 78;

    private (int Columns, int Rows, int First) Shape(int count, double width)
    {
        int columns = Math.Clamp((int)((width + Gap) / (TileWidth + Gap)), 1, Math.Clamp(count, 1, 3));
        int rows = (count + columns - 1) / columns;
        return (columns, Math.Max(1, rows), 1 + columns * rows - count);
    }

    private List<UIElement> Shown => InternalChildren.Cast<UIElement>().Where(c => c.Visibility != Visibility.Collapsed).ToList();

    protected override Size MeasureOverride(Size available)
    {
        double width = double.IsInfinity(available.Width) ? TileWidth : available.Width;
        var shown = Shown;
        var (columns, rows, first) = Shape(shown.Count, width);
        // To the width it will get: measured wider, a long name would be cut together with the edge of its tile.
        double w = (width - Gap * (columns - 1)) / columns;
        foreach (UIElement c in InternalChildren)
        {
            int span = shown.Count > 0 && c == shown[0] ? first : 1;
            c.Measure(new Size(Math.Max(0, w * span + Gap * (span - 1)), TileHeight));
        }
        return new Size(width, shown.Count == 0 ? 0 : rows * (TileHeight + Gap) - Gap);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var shown = Shown;
        var (columns, rows, first) = Shape(shown.Count, finalSize.Width);
        double w = (finalSize.Width - Gap * (columns - 1)) / columns, h = (finalSize.Height - Gap * (rows - 1)) / rows;
        int place = 0;
        foreach (UIElement c in InternalChildren)
        {
            if (c.Visibility == Visibility.Collapsed) { c.Arrange(new Rect(0, 0, 0, 0)); continue; }
            int span = place == 0 ? first : 1;
            c.Arrange(new Rect(place % columns * (w + Gap), place / columns * (h + Gap), Math.Max(0, w * span + Gap * (span - 1)), Math.Max(0, h)));
            place += span;
        }
        return finalSize;
    }
}
