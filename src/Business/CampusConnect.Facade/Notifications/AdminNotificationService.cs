using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Framework.Constants;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.Notifications;

public sealed class AdminNotificationService(
    ApplicationDbContext db,
    IUserNotificationService notifications) : IAdminNotificationService
{
    public async Task NotifyAllAdminsAsync(string title, string body, string targetUrl, string requiredPermission, CancellationToken ct = default)
    {
        var adminIds = await db.Users.AsNoTracking().Where(user =>
                db.UserRoles.Any(userRole => userRole.UserId == user.Id
                    && db.Roles.Any(role => role.Id == userRole.RoleId && role.Name == ApplicationRoles.Administrator))
                || db.UserPermissions.Any(grant => grant.UserId == user.Id && grant.Permission.Name == requiredPermission && grant.Permission.IsActive)
                || (from userRole in db.UserRoles
                    join rolePermission in db.RolePermissions on userRole.RoleId equals rolePermission.RoleId
                    where userRole.UserId == user.Id && rolePermission.Permission.Name == requiredPermission && rolePermission.Permission.IsActive
                    select userRole.UserId).Any())
            .Select(user => user.Id).Distinct().ToListAsync(ct);

        if (adminIds.Count == 0) return;
        foreach (var adminId in adminIds)
            notifications.Add(adminId, UserNotificationType.AdminApprovalRequest, title, body, targetUrl);
        await db.SaveChangesAsync(ct);
    }
}
