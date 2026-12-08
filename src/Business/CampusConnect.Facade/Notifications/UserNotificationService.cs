using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.Notifications;

public sealed class UserNotificationService(ApplicationDbContext db) : IUserNotificationService
{
    public void Add(string userId, UserNotificationType type, string title, string body, string targetUrl)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(targetUrl)) return;
        db.UserNotifications.Add(new UserNotification
        {
            UserId = userId,
            Type = type,
            Title = title.Trim()[..Math.Min(title.Trim().Length, 120)],
            Body = body.Trim()[..Math.Min(body.Trim().Length, 500)],
            TargetUrl = targetUrl.Trim()[..Math.Min(targetUrl.Trim().Length, 300)]
        });
    }

    public async Task<IReadOnlyList<UserNotificationItem>> GetMineAsync(string userId, CancellationToken ct = default) =>
        await db.UserNotifications.AsNoTracking().Where(x => x.UserId == userId && x.Type != UserNotificationType.Message)
            .OrderByDescending(x => x.CreatedAt).Take(100)
            .Select(x => new UserNotificationItem(x.UserNotificationId, x.Type, x.Title, x.Body, x.TargetUrl, x.CreatedAt, x.ReadAt))
            .ToListAsync(ct);

    public Task<int> GetUnreadCountAsync(string userId, CancellationToken ct = default) =>
        db.UserNotifications.CountAsync(x => x.UserId == userId && x.Type != UserNotificationType.Message && x.ReadAt == null, ct);

    public async Task<bool> MarkReadAsync(int id, string userId, CancellationToken ct = default)
    {
        var item = await db.UserNotifications.SingleOrDefaultAsync(x => x.UserNotificationId == id && x.UserId == userId && x.Type != UserNotificationType.Message, ct);
        if (item is null) return false;
        item.ReadAt ??= DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task MarkAllReadAsync(string userId, CancellationToken ct = default)
    {
        await db.UserNotifications.Where(x => x.UserId == userId && x.Type != UserNotificationType.Message && x.ReadAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.ReadAt, DateTime.UtcNow), ct);
    }
}
