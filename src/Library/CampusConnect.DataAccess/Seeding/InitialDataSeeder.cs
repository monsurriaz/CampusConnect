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
        (ApplicationPermissions.CollaborationManage, "Collaboration", "Review applications and manage owned collaborations.")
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
        (ApplicationRoles.Moderator, ApplicationPermissions.ListingModerate),
        (ApplicationRoles.SupportAdmin, ApplicationPermissions.StudentVerificationReview)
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
