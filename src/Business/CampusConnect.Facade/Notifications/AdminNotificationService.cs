using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Framework.Constants;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.Notifications;

public sealed class AdminNotificationService(
    ApplicationDbContext db,
    IUserNotificationService notifications) : IAdminNotificationService
{
    public async Task NotifyAllAdminsAsync(string title, string body, string targetUrl, CancellationToken ct = default)
    {
        var adminIds = await (from userRole in db.UserRoles.AsNoTracking()
                              join role in db.Roles.AsNoTracking() on userRole.RoleId equals role.Id
                              where role.Name == ApplicationRoles.Administrator || role.Name == ApplicationRoles.Moderator
                                  || role.Name == ApplicationRoles.SupportAdmin || role.Name == ApplicationRoles.Volunteer
                              select userRole.UserId).Distinct().ToListAsync(ct);

        if (adminIds.Count == 0) return;
        foreach (var adminId in adminIds)
            notifications.Add(adminId, UserNotificationType.AdminApprovalRequest, title, body, targetUrl);
        await db.SaveChangesAsync(ct);
    }
}
