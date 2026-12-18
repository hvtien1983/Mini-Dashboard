using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MiniDashboard.Controls;

/// <summary>
/// Simple sparkline for a series of values (e.g. last 60 CPU samples).
/// </summary>
public sealed class SparklineControl : Control
{
    static SparklineControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(SparklineControl),
            new FrameworkPropertyMetadata(typeof(SparklineControl)));
    }

    public static readonly DependencyProperty ValuesProperty =
        DependencyProperty.Register(nameof(Values), typeof(IReadOnlyList<double>), typeof(SparklineControl),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty MaxValueProperty =
        DependencyProperty.Register(nameof(MaxValue), typeof(double), typeof(SparklineControl),
            new FrameworkPropertyMetadata(100.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillProperty =
        DependencyProperty.Register(nameof(Fill), typeof(bool), typeof(SparklineControl),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public IReadOnlyList<double>? Values
    {
        get => (IReadOnlyList<double>?)GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    public double MaxValue
    {
        get => (double)GetValue(MaxValueProperty);
        set => SetValue(MaxValueProperty, value);
    }

    public bool Fill
    {
        get => (bool)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        var values = Values;
        if (values is null || values.Count < 2) return;

        var w = ActualWidth;
        var h = ActualHeight;
        if (w <= 2 || h <= 2) return;

        var accent = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue;
        var muted = TryFindResource("MutedBrush") as Brush ?? Brushes.Gray;
        var max = MaxValue > 0 ? MaxValue : values.Max();
        if (max <= 0) max = 1;

        var count = values.Count;
        var step = w / (count - 1);

        var points = new Point[count];
        for (int i = 0; i < count; i++)
        {
            var v = Math.Clamp(values[i], 0, max);
            var y = h - (v / max) * (h - 2) - 1;
            points[i] = new Point(i * step, y);
        }

        // Area fill
        if (Fill)
        {
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(points[0].X, h), true, true);
                for (int i = 0; i < count; i++)
                    ctx.LineTo(points[i], true, false);
                ctx.LineTo(new Point(points[^1].X, h), true, false);
            }
            geo.Freeze();
            var fillBrush = accent.Clone();
            fillBrush.Opacity = 0.18;
            dc.DrawGeometry(fillBrush, null, geo);
        }

        // Line
        var pen = new Pen(accent, 1.5) { LineJoin = PenLineJoin.Round };
        for (int i = 1; i < count; i++)
            dc.DrawLine(pen, points[i - 1], points[i]);
    }
}
