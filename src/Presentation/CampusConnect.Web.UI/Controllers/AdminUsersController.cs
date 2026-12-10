using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Administration;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Policy = ApplicationPermissions.StaffAccessManage), Route("admin/users")]
public sealed class AdminUsersController(AdministrationApiClient api) : Controller
{
    [HttpGet("", Name = "AdminUsersIndex")]
    public async Task<IActionResult> Index(string? search, CancellationToken ct)
    {
        var token = await HttpContext.GetTokenAsync("access_token"); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.UsersAsync(token, search, ct);
        ViewData["IsSearching"] = !string.IsNullOrWhiteSpace(search);
        return View(new AdminUserListViewModel(search, result.Value ?? [], result.Succeeded ? null : string.Join(" ", result.Errors)));
    }
    [HttpPost("{id}/admin-role"), ValidateAntiForgeryToken]
    [Authorize(Roles = ApplicationRoles.Administrator)]
    public async Task<IActionResult> AdminRole(string id, bool value, string? search, CancellationToken ct)
    {
        var token = await HttpContext.GetTokenAsync("access_token"); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.SetAdminAsync(token, id, value, ct);
        if (!result.Succeeded) TempData["ErrorMessage"] = string.Join(" ", result.Errors);
        else if (!value && id == User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value)
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }
        else TempData["StatusMessage"] = value ? "Administrator access granted." : "Administrator access removed.";
        return RedirectToAction(nameof(Index), new { search });
    }
    [HttpPost("{id}/responsibilities"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Responsibilities(string id, string?[]? permissions, string? search, CancellationToken ct)
    {
        var token = await HttpContext.GetTokenAsync("access_token"); if (token is null) return RedirectToAction("Login", "Auth");
        var selected = (permissions ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!).ToArray();
        var result = await api.SetResponsibilitiesAsync(token, id, selected, ct);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? "Student responsibilities updated." : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Index), new { search });
    }
    [HttpPost("{id}/staff-role"), ValidateAntiForgeryToken]
    [Authorize(Roles = ApplicationRoles.Administrator)]
    public Task<IActionResult> StaffRole(string id, string role, bool value, CancellationToken ct) =>
        MutateAsync(token => api.SetStaffRoleAsync(token, id, role, value, ct), value ? $"{role} role granted." : $"{role} role removed.");
    [HttpPost("{id}/suspension"), ValidateAntiForgeryToken]
    [Authorize(Roles = ApplicationRoles.Administrator)]
    public Task<IActionResult> Suspension(string id, bool value, CancellationToken ct) =>
        MutateAsync(token => api.SuspendAsync(token, id, value, ct), value ? "Account suspended." : "Account reactivated.");
    private async Task<IActionResult> MutateAsync(Func<string, Task<ApiResult<AdminActionApiItem>>> operation, string success)
    {
        var token = await HttpContext.GetTokenAsync("access_token"); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await operation(token);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded ? success : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Index), new { search = Request.Query["search"].ToString() });
    }
}
