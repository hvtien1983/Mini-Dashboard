using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MiniDashboard.Controls;

/// <summary>
/// Thin circular progress ring (0–100%).
/// </summary>
public sealed class RingProgressControl : Control
{
    static RingProgressControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(RingProgressControl),
            new FrameworkPropertyMetadata(typeof(RingProgressControl)));
    }

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(RingProgressControl),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ThicknessProperty =
        DependencyProperty.Register(nameof(Thickness), typeof(double), typeof(RingProgressControl),
            new FrameworkPropertyMetadata(6.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(RingProgressControl),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        var w = ActualWidth;
        var h = ActualHeight;
        if (w <= 0 || h <= 0) return;

        var size = Math.Min(w, h);
        var cx = w / 2;
        var cy = h / 2;
        var radius = size * 0.42;
        var thick = Math.Max(3, Math.Min(Thickness, radius * 0.35));

        var trackBrush = TryFindResource("BorderBrush") as Brush ?? Brushes.Gray;
        var accentBrush = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue;
        var textBrush = TryFindResource("TextBrush") as Brush ?? Brushes.White;
        var mutedBrush = TryFindResource("MutedBrush") as Brush ?? Brushes.Gray;

        // Full track
        DrawArc(dc, trackBrush, thick, cx, cy, radius, 0, 360);

        // Value arc (start from top, clockwise)
        var ratio = Math.Clamp(Value / 100.0, 0, 1);
        if (ratio > 0.001)
            DrawArc(dc, accentBrush, thick, cx, cy, radius, -90, 360 * ratio);

        // Center percent
        var typeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        var ft = new FormattedText($"{Value:0}%", System.Globalization.CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight, typeface, size * 0.2, textBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(ft, new Point(cx - ft.Width / 2, cy - ft.Height / 2 - (string.IsNullOrEmpty(Label) ? 0 : size * 0.06)));

        if (!string.IsNullOrEmpty(Label))
        {
            var labelFt = new FormattedText(Label, System.Globalization.CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight, typeface, size * 0.11, mutedBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(labelFt, new Point(cx - labelFt.Width / 2, cy + size * 0.12));
        }
    }

    private static void DrawArc(DrawingContext dc, Brush brush, double thickness,
        double cx, double cy, double radius, double startDeg, double sweepDeg)
    {
        if (sweepDeg <= 0) return;

        var startRad = startDeg * Math.PI / 180.0;
        var endRad = (startDeg + sweepDeg) * Math.PI / 180.0;

        var start = new Point(cx + Math.Cos(startRad) * radius, cy + Math.Sin(startRad) * radius);
        var end = new Point(cx + Math.Cos(endRad) * radius, cy + Math.Sin(endRad) * radius);

        var isLarge = sweepDeg > 180;
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(start, false, false);
            ctx.ArcTo(end, new Size(radius, radius), 0, isLarge, SweepDirection.Clockwise, true, false);
        }
        geo.Freeze();

        var pen = new Pen(brush, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        dc.DrawGeometry(null, pen, geo);
    }
}
