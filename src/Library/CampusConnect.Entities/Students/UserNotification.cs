using CampusConnect.Entities.Common;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Entities.Students;

public sealed class UserNotification : BaseEntity
{
    public int UserNotificationId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public UserNotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string TargetUrl { get; set; } = string.Empty;
    public DateTime? ReadAt { get; set; }
}
