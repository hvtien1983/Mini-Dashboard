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
            Debug.WriteLine("[Drag] BoardLayoutView received DragStarted");
            Debug.WriteLine("[Drag] before check dragArgs type");
            if (e is not WidgetCardDragEventArgs dragArgs) return;
            Debug.WriteLine("[Drag] after check dragArgs type");

            Debug.WriteLine("[Drag] before check board and card count");
            if (DataContext is not BoardViewModel board || board.Cards.Count <= 1)
            {
                Debug.WriteLine("[Drag] before set dragArgs.Handled (invalid board/card count)");
                dragArgs.Handled = true;
                Debug.WriteLine("[Drag] after set dragArgs.Handled (invalid board/card count)");
                return;
            }
            Debug.WriteLine("[Drag] after check board and card count");

            Debug.WriteLine("[Drag] before get cardView from DragStarted source");
            var cardView = FindCardViewFromSource(dragArgs.Source, dragArgs.OriginalSource);
            Debug.WriteLine("[Drag] after get cardView from DragStarted source");
            Debug.WriteLine($"[Drag] cardView={(cardView is null ? "null" : cardView.GetType().Name)}, source={dragArgs.Source?.GetType().Name ?? "null"}, originalSource={dragArgs.OriginalSource?.GetType().Name ?? "null"}, dataContext={cardView?.DataContext?.GetType().Name ?? "null"}");

            Debug.WriteLine("[Drag] before check cardView DataContext is BoardCardViewModel");
            var vm = ResolveCardViewModel(cardView, board);
            if (cardView is null || vm is null)
            {
                Debug.WriteLine("[Drag] before set dragArgs.Handled (invalid cardView/vm)");
                dragArgs.Handled = true;
                Debug.WriteLine("[Drag] after set dragArgs.Handled (invalid cardView/vm)");
                return;
            }
            Debug.WriteLine("[Drag] after check cardView DataContext is BoardCardViewModel");

            Debug.WriteLine("[Drag] before FindCardsPanel");
            var panel = CardsPanel;
            Debug.WriteLine("[Drag] after FindCardsPanel");

            Debug.WriteLine("[Drag] before check panel is null");
            if (panel is null)
            {
                Debug.WriteLine("[Drag] before set dragArgs.Handled (panel is null)");
                dragArgs.Handled = true;
                Debug.WriteLine("[Drag] after set dragArgs.Handled (panel is null)");
                return;
            }
            Debug.WriteLine("[Drag] after check panel is null");

            _pendingInsertIndex = null;

            Debug.WriteLine("[Drag] before record dragged card (set _draggedCard)");
            _draggedCard = vm;
            Debug.WriteLine("[Drag] after record dragged card (set _draggedCard)");

            Debug.WriteLine("[Drag] before record dragged card view (set _draggedCardView)");
            _draggedCardView = cardView;
            Debug.WriteLine("[Drag] after record dragged card view (set _draggedCardView)");

            Debug.WriteLine("[Drag] before record dragged card index/id (set _draggedCardId)");
            _draggedCardId = vm.Id;
            Debug.WriteLine("[Drag] after record dragged card index/id (set _draggedCardId)");

            Debug.WriteLine("[Drag] before BeginDragPreview");
            board.BeginDragPreview(_draggedCardId);
            Debug.WriteLine("[Drag] after BeginDragPreview");

            Debug.WriteLine("[Drag] before record drag offset (set _dragOffset)");
            _dragOffset = dragArgs.Offset;
            Debug.WriteLine("[Drag] after record drag offset (set _dragOffset)");

            Debug.WriteLine("[Drag] before set _isDraggingCard = true");
            _isDraggingCard = true;
            Debug.WriteLine("[Drag] after set _isDraggingCard = true");

            Debug.WriteLine("[Drag] before create ghost (set DragGhost.Width)");
            DragGhost.Width = cardView.ActualWidth;
            Debug.WriteLine("[Drag] after create ghost (set DragGhost.Width)");

            Debug.WriteLine("[Drag] before create ghost (set DragGhost.Height)");
            DragGhost.Height = cardView.ActualHeight;
            Debug.WriteLine("[Drag] after create ghost (set DragGhost.Height)");

            Debug.WriteLine("[Drag] before set opacity (set DragGhost.Opacity = 0.6)");
            DragGhost.Opacity = 0.6;
            Debug.WriteLine("[Drag] after set opacity (set DragGhost.Opacity = 0.6)");

            Debug.WriteLine("[Drag] before add to tree (set DragGhost.Visibility = Visible)");
            DragGhost.Visibility = Visibility.Visible;
            Debug.WriteLine("[Drag] after add to tree (set DragGhost.Visibility = Visible)");

            Debug.WriteLine("[Drag] before UpdateGhostPosition");
            UpdateGhostPosition(panel);
            Debug.WriteLine("[Drag] after UpdateGhostPosition");

            Debug.WriteLine("[Drag] before set opacity (cardView.Opacity = 0.3)");
            cardView.Opacity = 0.3;
            Debug.WriteLine("[Drag] after set opacity (cardView.Opacity = 0.3)");

            Debug.WriteLine("[Drag] DragStarted handler finished");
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
            Debug.WriteLine($"[Drag] Dragging, insertIndex={newIndex}");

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
        Debug.WriteLine("[Drag] DragEnded");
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
                    Debug.WriteLine($"[Drag] DragEnded, currentIndex={currentIndex}, insertIndex={insertIndex}");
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
