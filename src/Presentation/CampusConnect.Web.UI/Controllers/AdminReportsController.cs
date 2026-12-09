using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Administration;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Moderator), Route("admin/reports")]
public sealed class AdminReportsController(AdministrationApiClient api) : Controller
{
    [HttpGet("", Name = "AdminReportsIndex")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var token = await HttpContext.GetTokenAsync("access_token"); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.ReportsAsync(token, null, ct);
        return View(new AdminReportListViewModel(result.Value ?? [], result.Succeeded ? null : string.Join(" ", result.Errors)));
    }
    [HttpPost("{id:int}/review"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, bool hidePost, string? note, CancellationToken ct)
    {
        var token = await HttpContext.GetTokenAsync("access_token"); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.ReviewReportAsync(token, id, new(hidePost, note), ct);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? result.Value?.Status == "AppealAccepted" ? "The post was restored after its appeal." : result.Value?.Status == "AppealRejected" ? "The appeal was declined; the post remains hidden." : hidePost ? "The reported post was hidden." : "The report was dismissed."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Index));
    }
}
