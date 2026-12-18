using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace MiniDashboard.Controls;

public partial class LoadingSpinner : UserControl
{
    private readonly Storyboard _spinStoryboard;

    public LoadingSpinner()
    {
        InitializeComponent();

        var animation = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1))
        {
            RepeatBehavior = RepeatBehavior.Forever
        };
        Storyboard.SetTarget(animation, Arc);
        Storyboard.SetTargetProperty(animation, new PropertyPath("(UIElement.RenderTransform).(RotateTransform.Angle)"));
        _spinStoryboard = new Storyboard();
        _spinStoryboard.Children.Add(animation);

        IsVisibleChanged += OnIsVisibleChanged;
        Unloaded += (_, _) => _spinStoryboard.Stop(Arc);
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
            _spinStoryboard.Begin(Arc, true);
        else
            _spinStoryboard.Stop(Arc);
    }
}
