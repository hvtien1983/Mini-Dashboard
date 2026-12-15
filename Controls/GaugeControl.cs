using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace MiniDashboard.Controls;

/// <summary>
/// Circular speedometer-style gauge (0–100 by default).
/// Uses DynamicResource for colors so it follows theme changes.
/// </summary>
public sealed class GaugeControl : Control
{
    static GaugeControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(GaugeControl),
            new FrameworkPropertyMetadata(typeof(GaugeControl)));
    }

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(GaugeControl),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender, OnValueChanged));

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(double), typeof(GaugeControl),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(GaugeControl),
            new FrameworkPropertyMetadata(100.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ThicknessProperty =
        DependencyProperty.Register(nameof(Thickness), typeof(double), typeof(GaugeControl),
            new FrameworkPropertyMetadata(10.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(GaugeControl),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty UnitProperty =
        DependencyProperty.Register(nameof(Unit), typeof(string), typeof(GaugeControl),
            new FrameworkPropertyMetadata("%", FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowNeedleProperty =
        DependencyProperty.Register(nameof(ShowNeedle), typeof(bool), typeof(GaugeControl),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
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

    public string Unit
    {
        get => (string)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    public bool ShowNeedle
    {
        get => (bool)GetValue(ShowNeedleProperty);
        set => SetValue(ShowNeedleProperty, value);
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is GaugeControl g)
            g.InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        var w = ActualWidth;
        var h = ActualHeight;
        if (w <= 0 || h <= 0) return;

        var size = Math.Min(w, h);
        var cx = w / 2;
        var cy = h / 2 + size * 0.08; // slight bias down for label room
        var radius = size * 0.42;
        var thick = Math.Max(4, Math.Min(Thickness, radius * 0.28));

        var trackBrush = TryFindResource("BorderBrush") as Brush ?? Brushes.Gray;
        var accentBrush = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue;
        var textBrush = TryFindResource("TextBrush") as Brush ?? Brushes.White;
        var mutedBrush = TryFindResource("MutedBrush") as Brush ?? Brushes.Gray;

        // Background track arc (270° from 135° to 405°)
        const double startAngle = 135;
        const double sweep = 270;
        DrawArc(dc, trackBrush, thick, cx, cy, radius, startAngle, sweep);

        // Value arc
        var range = Maximum - Minimum;
        if (range <= 0) range = 1;
        var ratio = Math.Clamp((Value - Minimum) / range, 0, 1);
        var valueSweep = sweep * ratio;
        if (valueSweep > 0.5)
            DrawArc(dc, accentBrush, thick, cx, cy, radius, startAngle, valueSweep);

        // Needle
        if (ShowNeedle && ratio > 0)
        {
            var angleDeg = startAngle + valueSweep;
            var rad = angleDeg * Math.PI / 180.0;
            var needleLen = radius - thick * 0.6;
            var nx = cx + Math.Cos(rad) * needleLen;
            var ny = cy + Math.Sin(rad) * needleLen;

            var pen = new Pen(accentBrush, 2.0) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            dc.DrawLine(pen, new Point(cx, cy), new Point(nx, ny));
            dc.DrawEllipse(accentBrush, null, new Point(cx, cy), 3.5, 3.5);
        }

        // Center value text
        var valueText = $"{Value:0}";
        var typeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        var ft = new FormattedText(valueText, System.Globalization.CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight, typeface, size * 0.22, textBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(ft, new Point(cx - ft.Width / 2, cy - ft.Height * 0.85));

        // Unit
        var unitFt = new FormattedText(Unit, System.Globalization.CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight, typeface, size * 0.09, mutedBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(unitFt, new Point(cx - unitFt.Width / 2, cy + size * 0.02));

        // Label below
        if (!string.IsNullOrEmpty(Label))
        {
            var labelFt = new FormattedText(Label, System.Globalization.CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight, typeface, size * 0.1, mutedBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(labelFt, new Point(cx - labelFt.Width / 2, cy + radius * 0.55));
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
