using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using MiniDashboard.ViewModels;

namespace MiniDashboard.Controls;

public partial class PaneLayoutView : UserControl
{
    private const double MinPaneWidth = 140;
    private const double MinPaneHeight = 120;
    private const double SplitterThickness = 6;

    public PaneLayoutView()
    {
        InitializeComponent();
        DataContextChanged += (_, e) => Hook(e.OldValue as LayoutViewModel, e.NewValue as LayoutViewModel);
        Splitter.DragCompleted += Splitter_DragCompleted;
    }

    private void Hook(LayoutViewModel? oldVm, LayoutViewModel? newVm)
    {
        if (oldVm != null) oldVm.PropertyChanged -= OnLayoutChanged;
        if (newVm != null)
        {
            newVm.PropertyChanged += OnLayoutChanged;
            ApplyLayout();
        }
    }

    private void OnLayoutChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LayoutViewModel.IsSplit) or nameof(LayoutViewModel.Orientation))
            ApplyLayout();
    }

    private void ApplyLayout()
    {
        if (DataContext is not LayoutViewModel vm) return;

        Root.ColumnDefinitions.Clear();
        Root.RowDefinitions.Clear();
        Grid.SetRow(PaneA, 0);
        Grid.SetColumn(PaneA, 0);

        if (!vm.IsSplit)
        {
            PaneB.Visibility = Visibility.Collapsed;
            Splitter.Visibility = Visibility.Collapsed;
            return;
        }

        PaneB.Visibility = Visibility.Visible;
        Splitter.Visibility = Visibility.Visible;
        double r = Math.Clamp(vm.SplitRatio, 0.2, 0.8);

        if (vm.IsLandscape)
        {
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(r, GridUnitType.Star), MinWidth = MinPaneWidth });
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - r, GridUnitType.Star), MinWidth = MinPaneWidth });

            Grid.SetRow(Splitter, 0);
            Grid.SetColumn(Splitter, 1);
            Grid.SetRow(PaneB, 0);
            Grid.SetColumn(PaneB, 2);

            Splitter.ResizeDirection = GridResizeDirection.Columns;
            Splitter.Width = SplitterThickness;
            Splitter.Height = double.NaN;
            Splitter.HorizontalAlignment = HorizontalAlignment.Center;
            Splitter.VerticalAlignment = VerticalAlignment.Stretch;
        }
        else
        {
            Root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(r, GridUnitType.Star), MinHeight = MinPaneHeight });
            Root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1 - r, GridUnitType.Star), MinHeight = MinPaneHeight });

            Grid.SetColumn(Splitter, 0);
            Grid.SetRow(Splitter, 1);
            Grid.SetColumn(PaneB, 0);
            Grid.SetRow(PaneB, 2);

            Splitter.ResizeDirection = GridResizeDirection.Rows;
            Splitter.Height = SplitterThickness;
            Splitter.Width = double.NaN;
            Splitter.HorizontalAlignment = HorizontalAlignment.Stretch;
            Splitter.VerticalAlignment = VerticalAlignment.Center;
        }
    }

    private void Splitter_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        if (DataContext is not LayoutViewModel vm || !vm.IsSplit) return;
        if (Root.ColumnDefinitions.Count < 3 && Root.RowDefinitions.Count < 3) return;

        double a = vm.IsLandscape ? Root.ColumnDefinitions[0].ActualWidth : Root.RowDefinitions[0].ActualHeight;
        double b = vm.IsLandscape ? Root.ColumnDefinitions[2].ActualWidth : Root.RowDefinitions[2].ActualHeight;
        if (a + b <= 0) return;

        vm.SplitRatio = Math.Clamp(a / (a + b), 0.2, 0.8);
        vm.PersistRatio();
    }
}
