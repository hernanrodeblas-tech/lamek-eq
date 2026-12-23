using System.Windows;
using System.Windows.Controls;

namespace LamekEQ.App.Controls;

/// <summary>Equal buttons in one row, or in two when their names would not fit; each row fills the width.</summary>
public sealed class ModesPanel : Panel
{
    public double MinItemWidth { get; set; } = 92;
    public double RowGap { get; set; } = 8;

    private int FirstRow(int count, double width) => count * MinItemWidth <= width ? count : (count + 1) / 2;

    protected override Size MeasureOverride(Size available)
    {
        double width = double.IsInfinity(available.Width) ? 900 : available.Width, top = 0, row = 0;
        int count = InternalChildren.Count, first = FirstRow(count, width);
        for (int i = 0; i < count; i++)
        {
            if (i == first) { top += row + RowGap; row = 0; }
            InternalChildren[i].Measure(new Size(width / (i < first ? first : count - first), double.PositiveInfinity));
            row = Math.Max(row, InternalChildren[i].DesiredSize.Height);
        }
        return new Size(width, top + row);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        int count = InternalChildren.Count, first = FirstRow(count, finalSize.Width);
        double top = 0;
        for (int start = 0; start < count; start = first, first = count)
        {
            var row = InternalChildren.Cast<UIElement>().Skip(start).Take(first - start).ToList();
            double w = finalSize.Width / row.Count, h = row.Max(c => c.DesiredSize.Height);
            for (int i = 0; i < row.Count; i++) row[i].Arrange(new Rect(i * w, top, w, h));
            top += h + RowGap;
        }
        return finalSize;
    }
}
