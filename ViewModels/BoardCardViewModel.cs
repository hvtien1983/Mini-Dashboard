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
    public bool IsLoading => Widget is null && !IsLoadFailed;

    public BoardCardViewModel(Guid id, string title, string widgetKey, double designWidth, double designHeight, double cardHeight, int columnSpan)
    {
        Id = id;
        Title = title;
        WidgetKey = widgetKey;
        DesignWidth = designWidth;
        DesignHeight = designHeight;
        _cardHeight = cardHeight;
        _columnSpan = columnSpan;
    }

    partial void OnWidgetChanged(WidgetViewModelBase? value) => OnPropertyChanged(nameof(IsLoading));

    partial void OnIsLoadFailedChanged(bool value) => OnPropertyChanged(nameof(IsLoading));
}
