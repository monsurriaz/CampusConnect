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

[ApiController, Route("api/admin/users"), Authorize(Roles = ApplicationRoles.Administrator)]
public sealed class AdminUsersController(UserManager<ApplicationUser> users, ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminUserResponse>>> List([FromQuery] string? search, CancellationToken ct)
    {
        var query = users.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Email!.Contains(term) || x.UserName!.Contains(term)
                || db.StudentProfiles.Any(p => p.UserId == x.Id && (EF.Functions.Like(p.FirstName + " " + p.LastName, $"%{term}%")
                    || (p.Department != null && EF.Functions.Like(p.Department, $"%{term}%")))));
        }
        var rows = await query.OrderBy(x => x.Email).Take(100)
            .Select(x => new { x.Id, x.Email, x.LockoutEnd, x.LockoutEnabled,
                Name = db.StudentProfiles.Where(p => p.UserId == x.Id).Select(p => p.FirstName + " " + p.LastName).FirstOrDefault(),
                Verified = db.StudentVerifications.Any(v => v.UserId == x.Id && v.Status == StudentVerificationStatus.Approved) })
            .ToListAsync(ct);
        var result = new List<AdminUserResponse>();
        foreach (var row in rows)
            result.Add(new(row.Id, row.Email ?? "", row.Name ?? row.Email ?? "CampusConnect user",
                (await users.GetRolesAsync(new ApplicationUser { Id = row.Id })).ToArray(),
                row.LockoutEnabled && row.LockoutEnd.HasValue && row.LockoutEnd > DateTimeOffset.UtcNow, row.Verified));
        return Ok(result);
    }

    [HttpPost("{id}/admin-role")]
    public async Task<IActionResult> SetAdminRole(string id, AdminUserActionRequest request)
    {
        if (id == User.FindFirstValue(ClaimTypes.NameIdentifier)) return BadRequest(new ProblemDetails { Detail = "You cannot change your own administrator access." });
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
            if (adminCount <= 1) return Conflict(new ProblemDetails { Detail = "The last administrator cannot be removed." });
            var result = await users.RemoveFromRoleAsync(user, ApplicationRoles.Administrator);
            if (!result.Succeeded) return IdentityFailure(result);
        }
        return NoContent();
    }

    [HttpPost("{id}/staff-role")]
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
