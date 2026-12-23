using System.Windows;
using System.Windows.Controls;

namespace LamekEQ.App.Controls;

/// <summary>
/// Lays cards out in reading order: a wide card takes a full row; half-width cards fill two columns, each one
/// going into the column that is shorter so far (masonry). Collapsed cards take no space. Below
/// <see cref="SingleColumnBelow"/> pixels everything stacks in one column.
/// </summary>
public sealed class DashboardPanel : Panel
{
    public double Gap { get; set; } = 14;
    public double SingleColumnBelow { get; set; } = 760;

    private readonly List<Rect> _rects = [];

    /// <summary>Set on each card container (bound to the card's Wide flag); changing it re-lays out the panel.</summary>
    public static readonly DependencyProperty WideProperty = DependencyProperty.RegisterAttached(
        "Wide", typeof(bool), typeof(DashboardPanel),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsParentMeasure | FrameworkPropertyMetadataOptions.AffectsParentArrange));

    public static bool GetWide(UIElement e) => (bool)e.GetValue(WideProperty);
    public static void SetWide(UIElement e, bool value) => e.SetValue(WideProperty, value);

    private static bool IsWide(UIElement child) => GetWide(child);

    protected override Size MeasureOverride(Size available)
    {
        double width = double.IsInfinity(available.Width) ? 900 : available.Width;
        bool single = width < SingleColumnBelow;
        double colW = single ? width : (width - Gap) / 2;
        double y0 = 0, y1 = 0;
        _rects.Clear();

        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed)
            {
                child.Measure(new Size(0, 0));
                _rects.Add(Rect.Empty);
                continue;
            }
            if (single || IsWide(child))
            {
                child.Measure(new Size(width, double.PositiveInfinity));
                double top = Math.Max(y0, y1);
                _rects.Add(new Rect(0, top, width, child.DesiredSize.Height));
                y0 = y1 = top + child.DesiredSize.Height + Gap;
            }
            else
            {
                child.Measure(new Size(colW, double.PositiveInfinity));
                bool left = y0 <= y1;
                double top = left ? y0 : y1;
                _rects.Add(new Rect(left ? 0 : colW + Gap, top, colW, child.DesiredSize.Height));
                if (left) y0 = top + child.DesiredSize.Height + Gap;
                else y1 = top + child.DesiredSize.Height + Gap;
            }
        }
        return new Size(width, Math.Max(0, Math.Max(y0, y1) - Gap));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        for (int i = 0; i < InternalChildren.Count && i < _rects.Count; i++)
            InternalChildren[i].Arrange(_rects[i].IsEmpty ? new Rect(0, 0, 0, 0) : _rects[i]);
        return finalSize;
    }
}
