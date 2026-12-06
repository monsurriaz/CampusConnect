using System.Security.Claims;
using CampusConnect.DataAccess.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Web.API.Authorization;

public sealed class PermissionAuthorizationHandler(ApplicationDbContext dbContext)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        var roleNames = context.User.FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .Distinct()
            .ToArray();

        if (roleNames.Length > 0)
        {
            var roleIds = await (
                from userRole in dbContext.UserRoles
                join role in dbContext.Roles on userRole.RoleId equals role.Id
                where userRole.UserId == userId
                    && role.Name != null
                    && roleNames.Contains(role.Name)
                select role.Id)
                .ToArrayAsync();

            var roleHasPermission = await dbContext.RolePermissions
                .AnyAsync(assignment => roleIds.Contains(assignment.RoleId)
                    && assignment.Permission.Name == requirement.PermissionName
                    && assignment.Permission.IsActive);

            if (roleHasPermission)
            {
                context.Succeed(requirement);
                return;
            }
        }

        var userHasPermission = await dbContext.UserPermissions
            .AnyAsync(assignment => assignment.UserId == userId
                && assignment.Permission.Name == requirement.PermissionName
                && assignment.Permission.IsActive);

        if (userHasPermission)
        {
            context.Succeed(requirement);
        }
    }
}
