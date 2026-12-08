using CampusConnect.Entities.Enums;

namespace CampusConnect.Facade.Notifications;

public sealed record UserNotificationItem(int Id, UserNotificationType Type, string Title, string Body,
    string TargetUrl, DateTime CreatedAt, DateTime? ReadAt);

public interface IUserNotificationService
{
    void Add(string userId, UserNotificationType type, string title, string body, string targetUrl);
    Task<IReadOnlyList<UserNotificationItem>> GetMineAsync(string userId, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(string userId, CancellationToken ct = default);
    Task<bool> MarkReadAsync(int id, string userId, CancellationToken ct = default);
    Task MarkAllReadAsync(string userId, CancellationToken ct = default);
}
