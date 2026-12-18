using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Services;

namespace MiniDashboard.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private bool _boardActive;

    public MainViewModel(LayoutViewModel layout, WidgetRegistry registry, IAppSettingsStore store, ITickService tick)
    {
        Layout = layout;
        Board = new BoardViewModel(registry, store, tick);

        Layout.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LayoutViewModel.IsBoardMode) ||
                e.PropertyName == nameof(LayoutViewModel.LayoutMode))
            {
                OnPropertyChanged(nameof(IsBoardMode));
                OnPropertyChanged(nameof(CurrentContent));
                // Một lần đổi LayoutMode phát CẢ "LayoutMode" lẫn "IsBoardMode"
                // (OnLayoutModeChanged nâng IsBoardMode) nên handler chạy 2 lần.
                // Chỉ Load/Dispose khi trạng thái board thật sự chuyển đổi,
                // tránh Board.Load() lặp → hủy phiên nạp trước → tạo lại toàn bộ widget.
                bool board = Layout.IsBoardMode;
                if (board != _boardActive)
                {
                    _boardActive = board;
                    if (board) Board.Load(); else Board.Dispose();
                }
            }
        };

        if (Layout.IsBoardMode)
        {
            _boardActive = true;
            Board.Load();
        }
    }

    public LayoutViewModel Layout { get; }
    public BoardViewModel Board { get; }

    public bool IsBoardMode => Layout.IsBoardMode;

    public object CurrentContent => Layout.IsBoardMode ? Board : (object)Layout;

    public void SetWindowActive(bool active) => Layout.SetWindowActive(active);
}