using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Administration;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Administrator), Route("admin/users")]
public sealed class AdminUsersController(AdministrationApiClient api) : Controller
{
    [HttpGet("", Name = "AdminUsersIndex")]
    public async Task<IActionResult> Index(string? search, CancellationToken ct)
    {
        var token = await HttpContext.GetTokenAsync("access_token"); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.UsersAsync(token, search, ct);
        return View(new AdminUserListViewModel(search, result.Value ?? [], result.Succeeded ? null : string.Join(" ", result.Errors)));
    }
    [HttpPost("{id}/admin-role"), ValidateAntiForgeryToken]
    public Task<IActionResult> AdminRole(string id, bool value, CancellationToken ct) =>
        MutateAsync(token => api.SetAdminAsync(token, id, value, ct), value ? "Administrator access granted." : "Administrator access removed.");
    [HttpPost("{id}/staff-role"), ValidateAntiForgeryToken]
    public Task<IActionResult> StaffRole(string id, string role, bool value, CancellationToken ct) =>
        MutateAsync(token => api.SetStaffRoleAsync(token, id, role, value, ct), value ? $"{role} role granted." : $"{role} role removed.");
    [HttpPost("{id}/suspension"), ValidateAntiForgeryToken]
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
