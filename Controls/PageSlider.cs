using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace MiniDashboard.Controls;

/// <summary>
/// Xếp các trang cạnh nhau, mỗi trang rộng đúng bằng khung, và trượt ngang tới trang SelectedIndex.
/// Trang không hiện được ẩn hẳn để phím Tab không đi vào.
/// </summary>
public sealed class PageSlider : Panel
{
    private static readonly Duration SlideTime = new(TimeSpan.FromMilliseconds(220));

    public static readonly DependencyProperty SelectedIndexProperty = DependencyProperty.Register(
        nameof(SelectedIndex), typeof(int), typeof(PageSlider),
        new PropertyMetadata(0, (d, _) => ((PageSlider)d).GoToSelected()));

    // Vị trí đang cuộn, tính theo số trang (0,5 là nằm giữa trang 1 và trang 2)
    private static readonly DependencyProperty OffsetProperty = DependencyProperty.Register(
        "Offset", typeof(double), typeof(PageSlider),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsArrange));

    public PageSlider()
    {
        ClipToBounds = true;
        Loaded += (_, _) => Settle();
    }

    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    private void GoToSelected()
    {
        if (!IsLoaded || !IsVisible)
        {
            Settle();
            return;
        }

        foreach (UIElement page in InternalChildren) page.Visibility = Visibility.Visible;
        var slide = new DoubleAnimation(SelectedIndex, SlideTime)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        // Bấm nhanh nhiều lần: chỉ lần trượt cuối cùng được chốt vị trí
        int target = SelectedIndex;
        slide.Completed += (_, _) => { if (target == SelectedIndex) Settle(); };
        BeginAnimation(OffsetProperty, slide);
    }

    private void Settle()
    {
        BeginAnimation(OffsetProperty, null);
        SetValue(OffsetProperty, (double)SelectedIndex);
        for (int i = 0; i < InternalChildren.Count; i++)
            InternalChildren[i].Visibility = i == SelectedIndex ? Visibility.Visible : Visibility.Hidden;
    }

    protected override Size MeasureOverride(Size available)
    {
        double width = 0, height = 0;
        foreach (UIElement page in InternalChildren)
        {
            page.Measure(available);
            width = Math.Max(width, page.DesiredSize.Width);
            height = Math.Max(height, page.DesiredSize.Height);
        }
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size final)
    {
        double offset = (double)GetValue(OffsetProperty);
        for (int i = 0; i < InternalChildren.Count; i++)
            InternalChildren[i].Arrange(new Rect(new Point((i - offset) * final.Width, 0), final));
        return final;
    }
}
