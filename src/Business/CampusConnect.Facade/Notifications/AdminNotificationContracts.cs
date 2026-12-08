namespace CampusConnect.Facade.Notifications;

public interface IAdminNotificationService
{
    Task NotifyAllAdminsAsync(string title, string body, string targetUrl, CancellationToken ct = default);
}
