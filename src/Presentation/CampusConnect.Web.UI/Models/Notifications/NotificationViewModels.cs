using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.UI.Models.Notifications;

public sealed record NotificationApiItem(int Id, UserNotificationType Type, string Title, string Body,
    string TargetUrl, DateTime CreatedAt, DateTime? ReadAt);
public sealed record NotificationListViewModel(IReadOnlyList<NotificationApiItem> Notifications, int UnreadCount, string? ErrorMessage);
public sealed record UnreadNotificationCountApiItem(int Count);
public sealed record NotificationReadApiItem(bool Updated);
