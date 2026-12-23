using System.Windows;
using System.Windows.Controls;

namespace MiniDashboard.Controls;

public class MasonryPanel : Panel
{
    public static readonly DependencyProperty MinColumnWidthProperty =
        DependencyProperty.Register(nameof(MinColumnWidth), typeof(double), typeof(MasonryPanel),
            new FrameworkPropertyMetadata(300.0, FrameworkPropertyMetadataOptions.AffectsMeasure));
    public double MinColumnWidth { get => (double)GetValue(MinColumnWidthProperty); set => SetValue(MinColumnWidthProperty, value); }

    public static readonly DependencyProperty GapProperty =
        DependencyProperty.Register(nameof(Gap), typeof(double), typeof(MasonryPanel),
            new FrameworkPropertyMetadata(8.0, FrameworkPropertyMetadataOptions.AffectsMeasure));
    public double Gap { get => (double)GetValue(GapProperty); set => SetValue(GapProperty, value); }

    public static readonly DependencyProperty ColumnSpanProperty =
        DependencyProperty.RegisterAttached("ColumnSpan", typeof(int), typeof(MasonryPanel),
            new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsParentMeasure));
    public static int GetColumnSpan(DependencyObject o) => (int)o.GetValue(ColumnSpanProperty);
    public static void SetColumnSpan(DependencyObject o, int v) => o.SetValue(ColumnSpanProperty, v);

    private readonly List<Rect> _rects = new();
    private double _measuredWidth;

    public int HitTestInsertIndex(Point pointInPanel, int draggedIndex)
    {
        if (Children.Count == 0) return 0;
        if (_rects.Count != Children.Count) return Math.Clamp(draggedIndex, 0, Children.Count - 1);

        double width = _measuredWidth > 0 ? _measuredWidth : ActualWidth;
        if (width <= 0 || double.IsNaN(width) || double.IsInfinity(width)) width = MinColumnWidth;
        int cols = Math.Max(1, (int)((width + Gap) / (MinColumnWidth + Gap)));
        double colWidth = (width - (cols - 1) * Gap) / cols;
        if (colWidth <= 0) return Math.Clamp(draggedIndex, 0, Children.Count - 1);

        int col = (int)(pointInPanel.X / (colWidth + Gap));
        col = Math.Clamp(col, 0, cols - 1);
        double colLeft = col * (colWidth + Gap);
        double colRight = colLeft + colWidth;

        int insertBefore = Children.Count;
        for (int i = 0; i < Children.Count; i++)
        {
            if (i == draggedIndex) continue;
            if (Children[i].Visibility == Visibility.Collapsed) continue;
            Rect rect = _rects[i];
            if (rect.Right <= colLeft || rect.Left >= colRight) continue;
            double midY = rect.Y + rect.Height / 2;
            if (pointInPanel.Y < midY)
            {
                insertBefore = i;
                break;
            }
        }

        if (insertBefore >= Children.Count) return Children.Count - 1;
        if (draggedIndex >= 0 && draggedIndex < insertBefore) return insertBefore - 1;
        return insertBefore;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        _rects.Clear();
        double width = double.IsInfinity(availableSize.Width) ? MinColumnWidth : availableSize.Width;
        _measuredWidth = width;
        int cols = Math.Max(1, (int)((width + Gap) / (MinColumnWidth + Gap)));
        double colWidth = (width - (cols - 1) * Gap) / cols;
        var bottoms = new double[cols];
        foreach (UIElement child in Children)
        {
            if (child.Visibility == Visibility.Collapsed)
            {
                _rects.Add(default);
                continue;
            }

            int span = Math.Min(GetColumnSpan(child), cols);
            int best = 0;
            double bestBottom = double.MaxValue;
            for (int i = 0; i <= cols - span; i++)
            {
                double maxB = 0;
                for (int s = 0; s < span; s++) maxB = Math.Max(maxB, bottoms[i + s]);
                if (maxB < bestBottom) { bestBottom = maxB; best = i; }
            }
            double y = bestBottom;
            double childWidth = colWidth * span + Gap * (span - 1);
            child.Measure(new Size(childWidth, double.PositiveInfinity));
            double h = child.DesiredSize.Height;
            var r = new Rect(best * (colWidth + Gap), y, childWidth, h);
            _rects.Add(r);
            double newBottom = y + h + Gap;
            for (int s = 0; s < span; s++) bottoms[best + s] = newBottom;
        }
        double maxBottom = 0;
        foreach (var b in bottoms) maxBottom = Math.Max(maxBottom, b);
        double totalHeight = maxBottom - Gap;
        if (totalHeight < 0) totalHeight = 0;
        return new Size(width, totalHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        for (int i = 0; i < Children.Count && i < _rects.Count; i++)
        {
            if (Children[i].Visibility == Visibility.Collapsed) continue;
            Children[i].Arrange(_rects[i]);
        }
        return finalSize;
    }
}
