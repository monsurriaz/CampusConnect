namespace CampusConnect.Facade.Notifications;

public interface IAdminNotificationService
{
    Task NotifyAllAdminsAsync(string title, string body, string targetUrl, string requiredPermission, CancellationToken ct = default);
}
