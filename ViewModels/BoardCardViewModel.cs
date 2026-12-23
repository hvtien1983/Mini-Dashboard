using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Core;

namespace MiniDashboard.ViewModels;

public partial class BoardCardViewModel : ObservableObject
{
    public Guid Id { get; }
    public string Title { get; }
    public string WidgetKey { get; }
    public double DesignWidth { get; }
    public double DesignHeight { get; }

    [ObservableProperty] private WidgetViewModelBase? _widget;
    [ObservableProperty] private bool _isLoadFailed;
    [ObservableProperty] private double _cardHeight;
    [ObservableProperty] private int _columnSpan = 1;
    [ObservableProperty] private bool _isPlaceholder;
    [ObservableProperty] private bool _isBeingDragged;
    [ObservableProperty] private bool _isOnDesktop;
    [ObservableProperty] private double _desktopLeft;
    [ObservableProperty] private double _desktopTop;
    [ObservableProperty] private double _desktopWidth;
    [ObservableProperty] private double _desktopHeight;
    public bool IsLoading => Widget is null && !IsLoadFailed;

    public BoardCardViewModel(Guid id, string title, string widgetKey, double designWidth, double designHeight, double cardHeight, int columnSpan, bool isOnDesktop = false, double desktopLeft = 0, double desktopTop = 0, double desktopWidth = 0, double desktopHeight = 0)
    {
        Id = id;
        Title = title;
        WidgetKey = widgetKey;
        DesignWidth = designWidth;
        DesignHeight = designHeight;
        _cardHeight = cardHeight;
        _columnSpan = columnSpan;
        _isOnDesktop = isOnDesktop;
        _desktopLeft = desktopLeft;
        _desktopTop = desktopTop;
        _desktopWidth = desktopWidth;
        _desktopHeight = desktopHeight;
    }

    partial void OnWidgetChanged(WidgetViewModelBase? value) => OnPropertyChanged(nameof(IsLoading));

    partial void OnIsLoadFailedChanged(bool value) => OnPropertyChanged(nameof(IsLoading));
}
