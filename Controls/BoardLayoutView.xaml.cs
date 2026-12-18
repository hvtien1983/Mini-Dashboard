using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using MiniDashboard.ViewModels;

namespace MiniDashboard.Controls;

public partial class BoardLayoutView : UserControl
{
    private BoardCardViewModel? _draggedCard;
    private WidgetCardView? _draggedCardView;
    private MasonryPanel? _cardsPanel;
    private Guid _draggedCardId;
    private Point _dragOffset;
    private bool _isDraggingCard;

    // Vị trí chèn tạm tính từ chuột khi kéo, chỉ áp dụng khi thả (DragEnded).
    private int? _pendingInsertIndex;
    private int? _lastPreviewIndex;

    // Fixed reference to the MasonryPanel that arranges cards.
    // Initialized lazily on first access to avoid VisualTreeHelper searches during drag.
    private MasonryPanel? CardsPanel
    {
        get
        {
            if (_cardsPanel is not null) return _cardsPanel;
            _cardsPanel = FindCardsPanel();
            return _cardsPanel;
        }
    }

    public BoardLayoutView()
    {
        InitializeComponent();
        AddHandler(WidgetCardView.RemoveRequestedEvent, new RoutedEventHandler(OnRemoveRequested));
        AddHandler(WidgetCardView.DragStartedEvent, new RoutedEventHandler(OnCardDragStarted));
        AddHandler(WidgetCardView.DraggingEvent, new RoutedEventHandler(OnCardDragging));
        AddHandler(WidgetCardView.DragEndedEvent, new RoutedEventHandler(OnCardDragEnded));
        AddHandler(WidgetCardView.CardResizingEvent, new RoutedEventHandler(OnCardResizing));
        AddWidgetPopup.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnAddWidgetItemClick), true);
    }

    private void AddWidgetButton_Click(object sender, RoutedEventArgs e)
    {
        AddWidgetPopup.IsOpen = true;
    }

    private void OnAddWidgetItemClick(object sender, RoutedEventArgs e)
    {
        AddWidgetPopup.IsOpen = false;
    }

    private void OnRemoveRequested(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is WidgetCardView card && card.DataContext is BoardCardViewModel vm && DataContext is BoardViewModel board)
            board.RemoveCardCommand.Execute(vm);
    }

    private void OnCardDragStarted(object sender, RoutedEventArgs e)
    {
        if (e is not WidgetCardDragEventArgs dragArgs) return;

        if (DataContext is not BoardViewModel board || board.Cards.Count <= 1)
        {
            dragArgs.Handled = true;
            return;
        }

        var cardView = FindCardViewFromSource(dragArgs.Source, dragArgs.OriginalSource);

        var vm = ResolveCardViewModel(cardView, board);
        if (cardView is null || vm is null)
        {
            dragArgs.Handled = true;
            return;
        }

        _pendingInsertIndex = null;

        var panel = CardsPanel;

        if (panel is null)
        {
            dragArgs.Handled = true;
            return;
        }

        _draggedCard = vm;
        _draggedCardView = cardView;
        _draggedCardId = vm.Id;

        board.BeginDragPreview(_draggedCardId);
        _dragOffset = dragArgs.Offset;

        _isDraggingCard = true;

        DragGhost.Width = cardView.ActualWidth;
        DragGhost.Height = cardView.ActualHeight;
        DragGhost.Opacity = 0.6;
        DragGhost.Visibility = Visibility.Visible;
        UpdateGhostPosition(panel);

        cardView.Opacity = 0.3;
    }

    private void OnCardDragging(object sender, RoutedEventArgs e)
    {
        if (e is not WidgetCardDragEventArgs dragArgs) return;
        if (!_isDraggingCard || _draggedCard is null) return;
        if (DataContext is not BoardViewModel board) return;

        var panel = CardsPanel;
        if (panel is null) return;

        // Get mouse position directly relative to the MasonryPanel that arranges cards.
        // This avoids coordinate drift from TranslatePoint or GetPosition on moving elements.
        Point mouseInPanel = Mouse.GetPosition(panel);

        UpdateGhostPosition(panel);

        int currentIndex = IndexOfCard(board, _draggedCard.Id);
        if (currentIndex < 0) return;

        int newIndex = panel.HitTestInsertIndex(mouseInPanel, currentIndex);

        // Không gọi MoveCard khi kéo: chỉ lưu vị trí chèn tạm, các thẻ khác đứng yên hoàn toàn.
        _pendingInsertIndex = newIndex;

        // Cập nhật khung giữ chỗ chỉ khi vị trí chèn thay đổi (tránh gọi thừa).
        if (newIndex != _lastPreviewIndex)
        {
            _lastPreviewIndex = newIndex;
            board.UpdateDragPreview(newIndex);
        }

        var refreshed = FindCardView(_draggedCard.Id);
        if (refreshed is not null) _draggedCardView = refreshed;
        if (_draggedCardView is not null) _draggedCardView.Opacity = 0.3;
    }

    private void OnCardDragEnded(object sender, RoutedEventArgs e)
    {
        if (_draggedCardView is not null) _draggedCardView.Opacity = 1;
        if (_draggedCardId != Guid.Empty)
        {
            var cardView = FindCardView(_draggedCardId);
            if (cardView is not null) cardView.Opacity = 1;
        }

        DragGhost.Visibility = Visibility.Collapsed;

        // Áp dụng lần duy nhất khi thả: di chuyển thẻ đến vị trí chèn cuối cùng tính từ chuột.
        var board = DataContext as BoardViewModel;
        bool commit = false;
        int finalInsertIndex = 0;
        if (_draggedCard is not null && board is not null)
        {
            var panel = CardsPanel;
            if (panel is not null)
            {
                Point mouseInPanel = Mouse.GetPosition(panel);
                int currentIndex = IndexOfCard(board, _draggedCard.Id);
                if (currentIndex >= 0)
                {
                    int insertIndex = panel.HitTestInsertIndex(mouseInPanel, currentIndex);
                    commit = insertIndex != currentIndex;
                    finalInsertIndex = insertIndex;
                }
            }
        }
        board?.EndDragPreview(commit, finalInsertIndex);

        _draggedCard = null;
        _draggedCardView = null;
        _cardsPanel = null;
        _pendingInsertIndex = null;
        _lastPreviewIndex = null;
        _draggedCardId = Guid.Empty;
        _dragOffset = new Point();
        _isDraggingCard = false;
    }

    private void OnCardResizing(object sender, RoutedEventArgs e)
    {
        if (e is not WidgetCardResizeEventArgs resizeArgs) return;
        var cardView = FindCardViewFromSource(resizeArgs.Source, resizeArgs.OriginalSource);
        var board = DataContext as BoardViewModel;
        if (cardView is null || board is null) return;
        var vm = ResolveCardViewModel(cardView, board);
        if (vm is null) return;
        vm.CardHeight = resizeArgs.NewHeight;
        board.ScheduleSave();
    }

    private void UpdateGhostPosition(MasonryPanel panel)
    {
        Point mouseInPanel = Mouse.GetPosition(panel);
        Point mouseInBoard = panel.TranslatePoint(mouseInPanel, this);
        Canvas.SetLeft(DragGhost, mouseInBoard.X - _dragOffset.X);
        Canvas.SetTop(DragGhost, mouseInBoard.Y - _dragOffset.Y);
    }

    private MasonryPanel? FindCardsPanel() => FindDescendant<MasonryPanel>(CardsItemsControl);

    private WidgetCardView? FindCardView(Guid cardId)
    {
        var board = DataContext as BoardViewModel;
        var cardView = FindDescendant<WidgetCardView>(CardsItemsControl, v => ResolveCardViewModel(v, board)?.Id == cardId);
        return cardView;
    }

    private static WidgetCardView? FindCardViewFromSource(params object?[] sources)
    {
        foreach (var source in sources)
        {
            DependencyObject? current = source as DependencyObject;
            while (current is not null)
            {
                if (current is WidgetCardView cardView) return cardView;
                current = VisualTreeHelper.GetParent(current);
            }
        }

        return null;
    }

    private static BoardCardViewModel? ResolveCardViewModel(WidgetCardView? cardView, BoardViewModel? board)
    {
        if (cardView is null) return null;
        if (cardView.DataContext is BoardCardViewModel direct) return direct;

        DependencyObject? current = VisualTreeHelper.GetParent(cardView);
        while (current is not null)
        {
            if (current is ContentPresenter presenter && presenter.Content is BoardCardViewModel vm) return vm;
            if (current is FrameworkElement element && element.DataContext is BoardCardViewModel ancestorVm) return ancestorVm;
            current = VisualTreeHelper.GetParent(current);
        }

        if (board is not null && cardView.Widget is not null)
        {
            foreach (var card in board.Cards)
            {
                if (ReferenceEquals(card.Widget, cardView.Widget)) return card;
            }
        }

        return null;
    }

    private static int IndexOfCard(BoardViewModel board, Guid cardId)
    {
        for (int i = 0; i < board.Cards.Count; i++)
        {
            if (board.Cards[i].Id == cardId) return i;
        }
        return -1;
    }

    private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
        => FindDescendant<T>(root, _ => true);

    private static T? FindDescendant<T>(DependencyObject root, Func<T, bool> predicate) where T : DependencyObject
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match && predicate(match)) return match;
            var nested = FindDescendant<T>(child, predicate);
            if (nested is not null) return nested;
        }
        return null;
    }
}
