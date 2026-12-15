using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace MiniDashboard.Controls;

public partial class AnalogClockControl : UserControl
{
    public static readonly DependencyProperty ShowSecondHandProperty =
        DependencyProperty.Register(nameof(ShowSecondHand), typeof(bool), typeof(AnalogClockControl),
            new PropertyMetadata(true, OnOptionChanged));

    public static readonly DependencyProperty SmoothSecondProperty =
        DependencyProperty.Register(nameof(SmoothSecond), typeof(bool), typeof(AnalogClockControl),
            new PropertyMetadata(true, OnOptionChanged));

    public bool ShowSecondHand
    {
        get => (bool)GetValue(ShowSecondHandProperty);
        set => SetValue(ShowSecondHandProperty, value);
    }

    public bool SmoothSecond
    {
        get => (bool)GetValue(SmoothSecondProperty);
        set => SetValue(SmoothSecondProperty, value);
    }

    private readonly DispatcherTimer _timer = new();
    private bool IsSmooth => SmoothSecond && ShowSecondHand;

    public AnalogClockControl()
    {
        InitializeComponent();
        DrawTicks();

        _timer.Tick += OnTick;
        Loaded += (_, _) => Refresh();
        Unloaded += (_, _) => _timer.Stop();
        IsVisibleChanged += (_, _) => Refresh();   // ẩn widget/cửa sổ thì dừng timer
    }

    private static void OnOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((AnalogClockControl)d).Refresh();

    private void Refresh()
    {
        SecondHand.Visibility = ShowSecondHand ? Visibility.Visible : Visibility.Collapsed;

        _timer.Stop();
        if (!IsLoaded || !IsVisible) return;

        UpdateClock();
        _timer.Interval = NextInterval();
        _timer.Start();
    }

    private TimeSpan NextInterval() => IsSmooth
        ? TimeSpan.FromMilliseconds(33)                               // ~30 FPS
        : TimeSpan.FromMilliseconds(1005 - DateTime.Now.Millisecond); // đúng nhịp mỗi giây

    private void OnTick(object? sender, EventArgs e)
    {
        UpdateClock();
        if (!IsSmooth) _timer.Interval = NextInterval();
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        double seconds = now.Second + (IsSmooth ? now.Millisecond / 1000.0 : 0);
        double minutes = now.Minute + seconds / 60.0;
        double hours = now.Hour % 12 + minutes / 60.0;

        SecondAngle.Angle = seconds * 6.0;
        MinuteAngle.Angle = minutes * 6.0;
        HourAngle.Angle = hours * 30.0;
    }

    private void DrawTicks()
    {
        const double center = 150;
        const double outer = 132;

        for (int i = 0; i < 60; i++)
        {
            bool isHour = i % 5 == 0;
            double inner = outer - (isHour ? 14 : 6);
            double rad = i * 6 * Math.PI / 180.0;
            double sin = Math.Sin(rad), cos = Math.Cos(rad);

            var tick = new Line
            {
                X1 = center + inner * sin,
                Y1 = center - inner * cos,
                X2 = center + outer * sin,
                Y2 = center - outer * cos,
                StrokeThickness = isHour ? 3 : 1.2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            // Gắn theo resource để đổi theme là vạch đổi màu theo
            tick.SetResourceReference(Shape.StrokeProperty, isHour ? "TextBrush" : "MutedBrush");
            TicksCanvas.Children.Add(tick);
        }
    }
}