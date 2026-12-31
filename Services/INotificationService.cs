namespace MiniDashboard.Services;

public interface INotificationService
{
    void Show(string title, string message, Action onClick);
}

// TrayService được tạo sau Board, nằm ngoài DI và có thể đã đóng khi thoát.
internal sealed class TrayNotifications(Func<TrayService?> current) : INotificationService
{
    public void Show(string title, string message, Action onClick)
        => current()?.ShowNotification(title, message, onClick);
}
