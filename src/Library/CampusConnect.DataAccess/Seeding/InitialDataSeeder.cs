using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Authorization;
using CampusConnect.Framework.Constants;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.DataAccess.Seeding;

public sealed class InitialDataSeeder(
    ApplicationDbContext dbContext,
    RoleManager<IdentityRole> roleManager)
{
    private static readonly (string Name, string Module, string Description)[] PermissionCatalog =
    [
        (ApplicationPermissions.StudentVerificationSubmit, "StudentVerification", "Submit a student verification request."),
        (ApplicationPermissions.StudentVerificationViewOwn, "StudentVerification", "View the current user's verification status."),
        (ApplicationPermissions.StudentVerificationReview, "StudentVerification", "Review and decide student verification requests."),
        (ApplicationPermissions.ListingCreate, "Listing", "Create a student listing. Verified-student rules must also be enforced by the application."),
        (ApplicationPermissions.ListingModerate, "Listing", "Moderate student listings."),
        (ApplicationPermissions.UserManage, "User", "Manage user accounts."),
        (ApplicationPermissions.PermissionManage, "Permission", "Manage permissions and role assignments."),
        (ApplicationPermissions.ResourceView, "Resource", "Browse resource borrowing and rental listings."),
        (ApplicationPermissions.ResourceCreate, "Resource", "Create and manage resource offers."),
        (ApplicationPermissions.ResourceRequest, "Resource", "Request to borrow or rent a resource."),
        (ApplicationPermissions.ResourceManageRequests, "Resource", "Respond to requests for the user's resources."),
        (ApplicationPermissions.TutoringRequest, "Tutoring", "Request a session with an approved peer tutor."),
        (ApplicationPermissions.TutoringManageRequests, "Tutoring", "Respond to requests for the user's tutoring sessions."),
        (ApplicationPermissions.CollaborationView, "Collaboration", "Browse study groups and project opportunities."),
        (ApplicationPermissions.CollaborationCreate, "Collaboration", "Create study groups and project opportunities."),
        (ApplicationPermissions.CollaborationApply, "Collaboration", "Apply to join an academic collaboration."),
        (ApplicationPermissions.CollaborationManage, "Collaboration", "Review applications and manage owned collaborations."),
        (ApplicationPermissions.CampusEventManage, "CampusEvent", "Create, edit, publish, and manage official campus events."),
        (ApplicationPermissions.CommunityReportManage, "CommunityReport", "Review reports and appeals for campus posts."),
        (ApplicationPermissions.StaffAccessManage, "StaffAccess", "Assign approved staff responsibilities to student accounts."),
        (ApplicationPermissions.ServiceConversationReadAll, "ServiceConversation", "Read tutoring, borrowing/renting, and purchase discussions with an audit reason.")
    ];

    private static readonly (string Role, string Permission)[] RoleAssignments =
    [
        (ApplicationRoles.Student, ApplicationPermissions.StudentVerificationSubmit),
        (ApplicationRoles.Student, ApplicationPermissions.StudentVerificationViewOwn),
        (ApplicationRoles.Student, ApplicationPermissions.ListingCreate),
        (ApplicationRoles.Administrator, ApplicationPermissions.StudentVerificationSubmit),
        (ApplicationRoles.Administrator, ApplicationPermissions.StudentVerificationViewOwn),
        (ApplicationRoles.Administrator, ApplicationPermissions.StudentVerificationReview),
        (ApplicationRoles.Administrator, ApplicationPermissions.ListingCreate),
        (ApplicationRoles.Administrator, ApplicationPermissions.ListingModerate),
        (ApplicationRoles.Administrator, ApplicationPermissions.UserManage),
        (ApplicationRoles.Administrator, ApplicationPermissions.PermissionManage),
        (ApplicationRoles.Administrator, ApplicationPermissions.StaffAccessManage),
        (ApplicationRoles.Administrator, ApplicationPermissions.ServiceConversationReadAll),
        (ApplicationRoles.Administrator, ApplicationPermissions.CampusEventManage),
        (ApplicationRoles.Administrator, ApplicationPermissions.CommunityReportManage),
        (ApplicationRoles.Student, ApplicationPermissions.ResourceView),
        (ApplicationRoles.Student, ApplicationPermissions.ResourceCreate),
        (ApplicationRoles.Student, ApplicationPermissions.ResourceRequest),
        (ApplicationRoles.Student, ApplicationPermissions.ResourceManageRequests),
        (ApplicationRoles.Administrator, ApplicationPermissions.ResourceView),
        (ApplicationRoles.Administrator, ApplicationPermissions.ResourceCreate),
        (ApplicationRoles.Administrator, ApplicationPermissions.ResourceRequest),
        (ApplicationRoles.Administrator, ApplicationPermissions.ResourceManageRequests),
        (ApplicationRoles.Student, ApplicationPermissions.TutoringRequest),
        (ApplicationRoles.Student, ApplicationPermissions.TutoringManageRequests),
        (ApplicationRoles.Administrator, ApplicationPermissions.TutoringRequest),
        (ApplicationRoles.Administrator, ApplicationPermissions.TutoringManageRequests),
        (ApplicationRoles.Student, ApplicationPermissions.CollaborationView),
        (ApplicationRoles.Student, ApplicationPermissions.CollaborationCreate),
        (ApplicationRoles.Student, ApplicationPermissions.CollaborationApply),
        (ApplicationRoles.Student, ApplicationPermissions.CollaborationManage),
        // Legacy staff role grants are migrated to UserPermissions below and then removed.
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await EnsureRoleAsync(ApplicationRoles.Student);
        await EnsureRoleAsync(ApplicationRoles.Administrator);
        await EnsureRoleAsync(ApplicationRoles.Moderator);
        await EnsureRoleAsync(ApplicationRoles.SupportAdmin);
        await EnsureRoleAsync(ApplicationRoles.Volunteer);

        foreach (var item in PermissionCatalog)
        {
            var exists = await dbContext.Permissions
                .AnyAsync(x => x.Name == item.Name, cancellationToken);

            if (!exists)
            {
                dbContext.Permissions.Add(new Permission
                {
                    Name = item.Name,
                    Module = item.Module,
                    Description = item.Description,
                    IsActive = true
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var permissions = await dbContext.Permissions
            .Where(x => PermissionCatalog.Select(p => p.Name).Contains(x.Name))
            .ToDictionaryAsync(x => x.Name, cancellationToken);

        foreach (var assignment in RoleAssignments)
        {
            var role = await roleManager.FindByNameAsync(assignment.Role)
                ?? throw new InvalidOperationException($"Seeded role '{assignment.Role}' was not found.");
            var permission = permissions[assignment.Permission];

            var exists = await dbContext.RolePermissions.AnyAsync(
                x => x.RoleId == role.Id && x.PermissionId == permission.PermissionId,
                cancellationToken);

            if (!exists)
            {
                dbContext.RolePermissions.Add(new RolePermission
                {
                    RoleId = role.Id,
                    PermissionId = permission.PermissionId
                });
            }
        }

        // Convert existing staff-role grants to account-specific responsibilities.
        // This lets the new UI revoke one responsibility without keeping access
        // through an older role bundle.
        var staffRoleNames = new[] { ApplicationRoles.Moderator, ApplicationRoles.SupportAdmin, ApplicationRoles.Volunteer };
        var staffRoleIds = await roleManager.Roles.Where(role => role.Name != null && staffRoleNames.Contains(role.Name))
            .Select(role => role.Id).ToArrayAsync(cancellationToken);
        var legacyAssignments = await (from userRole in dbContext.UserRoles
            join rolePermission in dbContext.RolePermissions on userRole.RoleId equals rolePermission.RoleId
            where staffRoleIds.Contains(userRole.RoleId)
            select new { userRole.UserId, rolePermission.PermissionId }).Distinct().ToListAsync(cancellationToken);
        foreach (var assignment in legacyAssignments)
        {
            if (!await dbContext.UserPermissions.AnyAsync(x => x.UserId == assignment.UserId
                && x.PermissionId == assignment.PermissionId, cancellationToken))
                dbContext.UserPermissions.Add(new UserPermission { UserId = assignment.UserId, PermissionId = assignment.PermissionId });
        }
        var legacyRolePermissions = await dbContext.RolePermissions
            .Where(x => staffRoleIds.Contains(x.RoleId)).ToListAsync(cancellationToken);
        dbContext.RolePermissions.RemoveRange(legacyRolePermissions);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureRoleAsync(string roleName)
    {
        if (await roleManager.RoleExistsAsync(roleName))
        {
            return;
        }

        var result = await roleManager.CreateAsync(new IdentityRole(roleName));
        if (!result.Succeeded && !await roleManager.RoleExistsAsync(roleName))
        {
            var errors = string.Join(", ", result.Errors.Select(x => x.Description));
            throw new InvalidOperationException($"Could not create role '{roleName}': {errors}");
        }
    }
}
