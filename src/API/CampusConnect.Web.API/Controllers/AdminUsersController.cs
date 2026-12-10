using System.Security.Claims;
using CampusConnect.DataAccess.Context;
using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Enums;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.Administration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Web.API.Controllers;

[ApiController, Route("api/admin/users"), Authorize(Policy = ApplicationPermissions.StaffAccessManage)]
public sealed class AdminUsersController(UserManager<ApplicationUser> users, ApplicationDbContext db) : ControllerBase
{
    private static readonly string[] AssignableResponsibilities =
    [
        ApplicationPermissions.StudentVerificationReview,
        ApplicationPermissions.ListingModerate,
        ApplicationPermissions.CampusEventManage,
        ApplicationPermissions.CommunityReportManage,
        ApplicationPermissions.StaffAccessManage,
        ApplicationPermissions.ServiceConversationReadAll
    ];

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminUserResponse>>> List([FromQuery] string? search, CancellationToken ct)
    {
        var term = search?.Trim();
        var assignedUserIds = db.UserPermissions.AsNoTracking()
            .Where(x => x.Permission.IsActive && AssignableResponsibilities.Contains(x.Permission.Name))
            .Select(x => x.UserId).Distinct();
        var query = users.Users.AsNoTracking();
        if (string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(x => assignedUserIds.Contains(x.Id));
        }
        else
        {
            var studentIds = db.StudentVerifications.AsNoTracking().Where(x => x.StudentIdNumber == term).Select(x => x.UserId);
            var normalizedTerm = term.ToUpperInvariant();
            query = query.Where(x => x.Id == term || x.Email!.Contains(term)
                || db.StudentProfiles.Any(p => p.UserId == x.Id && p.NormalizedUsername == normalizedTerm)
                || studentIds.Contains(x.Id));
        }
        var rows = await query.OrderBy(x => x.Email).Take(100)
            .Select(x => new { x.Id, x.Email, x.LockoutEnd, x.LockoutEnabled,
                Name = db.StudentProfiles.Where(p => p.UserId == x.Id).Select(p => p.FirstName + " " + p.LastName).FirstOrDefault(),
                Username = db.StudentProfiles.Where(p => p.UserId == x.Id).Select(p => p.NormalizedUsername).FirstOrDefault(),
                StudentIdNumber = db.StudentVerifications.Where(v => v.UserId == x.Id).OrderByDescending(v => v.SubmittedAt).Select(v => v.StudentIdNumber).FirstOrDefault(),
                Verified = db.StudentVerifications.Any(v => v.UserId == x.Id && v.Status == StudentVerificationStatus.Approved) })
            .ToListAsync(ct);
        var result = new List<AdminUserResponse>();
        foreach (var row in rows)
        {
            var roleNames = (await users.GetRolesAsync(new ApplicationUser { Id = row.Id })).ToArray();
            var direct = await db.UserPermissions.AsNoTracking().Where(x => x.UserId == row.Id && x.Permission.IsActive)
                .Select(x => x.Permission.Name).ToListAsync(ct);
            var roleIds = await (from userRole in db.UserRoles join role in db.Roles on userRole.RoleId equals role.Id
                where userRole.UserId == row.Id && roleNames.Contains(role.Name!) select role.Id).ToArrayAsync(ct);
            var inherited = await db.RolePermissions.AsNoTracking().Where(x => roleIds.Contains(x.RoleId) && x.Permission.IsActive)
                .Select(x => x.Permission.Name).ToListAsync(ct);
            result.Add(new(row.Id, row.Email ?? "", row.Name ?? row.Email ?? "CampusConnect user", roleNames,
                row.StudentIdNumber, row.Username?.ToLowerInvariant(), direct.Concat(inherited)
                    .Where(name => AssignableResponsibilities.Contains(name, StringComparer.Ordinal)).Distinct().ToArray(),
                roleNames.Contains(ApplicationRoles.Administrator),
                row.LockoutEnabled && row.LockoutEnd.HasValue && row.LockoutEnd > DateTimeOffset.UtcNow, row.Verified));
        }
        return Ok(result);
    }

    [HttpPut("{id}/responsibilities")]
    public async Task<IActionResult> SetResponsibilities(string id, AdminUserResponsibilitiesRequest request, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        var requested = (request.Permissions ?? []).Distinct(StringComparer.Ordinal).ToArray();
        if (requested.Any(x => !AssignableResponsibilities.Contains(x, StringComparer.Ordinal)))
            return BadRequest(new ProblemDetails { Detail = "Choose only the responsibilities shown in the access panel." });

        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isRootAdministrator = User.IsInRole(ApplicationRoles.Administrator);
        if (!isRootAdministrator && requested.Any(x => x is ApplicationPermissions.StaffAccessManage or ApplicationPermissions.ServiceConversationReadAll))
            return Forbid();
        if (actorId == id && requested.Except([ApplicationPermissions.StaffAccessManage], StringComparer.Ordinal).Any())
            return BadRequest(new ProblemDetails { Detail = "You cannot assign additional staff responsibilities to your own account." });

        var availableRows = await db.Permissions.Where(x => AssignableResponsibilities.Contains(x.Name) && x.IsActive).ToListAsync(ct);
        var requestedRows = availableRows.Where(x => requested.Contains(x.Name, StringComparer.Ordinal)).ToArray();
        if (requestedRows.Length != requested.Length) return BadRequest(new ProblemDetails { Detail = "One or more responsibilities are unavailable." });
        var existing = await db.UserPermissions.Where(x => x.UserId == id && availableRows.Select(p => p.PermissionId).Contains(x.PermissionId)).ToListAsync(ct);
        var byPermission = existing.ToDictionary(x => x.PermissionId);
        foreach (var permission in requestedRows)
            if (!byPermission.ContainsKey(permission.PermissionId))
                db.UserPermissions.Add(new CampusConnect.Entities.Authorization.UserPermission { UserId = id, PermissionId = permission.PermissionId, GrantedByUserId = actorId });
        var protectedForDelegates = new[] { ApplicationPermissions.StaffAccessManage, ApplicationPermissions.ServiceConversationReadAll };
        foreach (var grant in existing.Where(x => !requestedRows.Any(p => p.PermissionId == x.PermissionId)
            && (isRootAdministrator || !protectedForDelegates.Contains(x.Permission.Name, StringComparer.Ordinal))))
            db.UserPermissions.Remove(grant);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{id}/admin-role")]
    [Authorize(Roles = ApplicationRoles.Administrator)]
    public async Task<IActionResult> SetAdminRole(string id, AdminUserActionRequest request)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        var isAdmin = await users.IsInRoleAsync(user, ApplicationRoles.Administrator);
        if (request.Value && !isAdmin)
        {
            var result = await users.AddToRoleAsync(user, ApplicationRoles.Administrator);
            if (!result.Succeeded) return IdentityFailure(result);
        }
        else if (!request.Value && isAdmin)
        {
            var adminCount = await (from ur in db.UserRoles join role in db.Roles on ur.RoleId equals role.Id
                where role.Name == ApplicationRoles.Administrator select ur.UserId).Distinct().CountAsync();
            if (adminCount <= 1) return Conflict(new ProblemDetails { Detail = "The last administrator cannot be removed. Assign another administrator first." });
            var result = await users.RemoveFromRoleAsync(user, ApplicationRoles.Administrator);
            if (!result.Succeeded) return IdentityFailure(result);
        }
        return NoContent();
    }

    [HttpPost("{id}/staff-role")]
    [Authorize(Roles = ApplicationRoles.Administrator)]
    public async Task<IActionResult> SetStaffRole(string id, AdminUserRoleRequest request)
    {
        if (id == User.FindFirstValue(ClaimTypes.NameIdentifier)) return BadRequest(new ProblemDetails { Detail = "You cannot change your own staff roles." });
        if (request.Role is not (ApplicationRoles.Moderator or ApplicationRoles.SupportAdmin or ApplicationRoles.Volunteer))
            return BadRequest(new ProblemDetails { Detail = "Choose Moderator, SupportAdmin, or Volunteer." });
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        var hasRole = await users.IsInRoleAsync(user, request.Role);
        if (request.Value && !hasRole)
        {
            var result = await users.AddToRoleAsync(user, request.Role);
            if (!result.Succeeded) return IdentityFailure(result);
        }
        else if (!request.Value && hasRole)
        {
            var result = await users.RemoveFromRoleAsync(user, request.Role);
            if (!result.Succeeded) return IdentityFailure(result);
        }
        return NoContent();
    }

    [HttpPost("{id}/suspension")]
    [Authorize(Roles = ApplicationRoles.Administrator)]
    public async Task<IActionResult> SetSuspended(string id, AdminUserActionRequest request)
    {
        if (id == User.FindFirstValue(ClaimTypes.NameIdentifier)) return BadRequest(new ProblemDetails { Detail = "You cannot suspend your own account." });
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (request.Value && await users.IsInRoleAsync(user, ApplicationRoles.Administrator))
            return Conflict(new ProblemDetails { Detail = "Remove administrator access before suspending an administrator." });
        user.LockoutEnabled = true;
        user.LockoutEnd = request.Value ? DateTimeOffset.MaxValue : null;
        var result = await users.UpdateAsync(user);
        return result.Succeeded ? NoContent() : IdentityFailure(result);
    }

    private ActionResult IdentityFailure(IdentityResult result) =>
        BadRequest(new ProblemDetails { Detail = string.Join(" ", result.Errors.Select(x => x.Description)) });
}
