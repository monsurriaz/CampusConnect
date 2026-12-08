using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.API.Contracts.Notifications;

public sealed record NotificationResponse(int Id, UserNotificationType Type, string Title, string Body,
    string TargetUrl, DateTime CreatedAt, DateTime? ReadAt);

public sealed record UnreadNotificationCountResponse(int Count);
public sealed record NotificationReadResponse(bool Updated);
