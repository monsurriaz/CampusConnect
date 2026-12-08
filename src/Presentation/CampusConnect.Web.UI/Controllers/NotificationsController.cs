using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Notifications;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student + "," + ApplicationRoles.Administrator)]
[Route("notifications")]
public sealed class NotificationsController(NotificationsApiClient api) : Controller
{
    [HttpGet("", Name = "NotificationsIndex")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.ListAsync(token, ct);
        var count = await api.UnreadCountAsync(token, ct);
        return View(new NotificationListViewModel(result.Value ?? [], count.Value?.Count ?? 0,
            result.Succeeded ? null : string.Join(" ", result.Errors)));
    }

    [HttpPost("open/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(int id, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var list = await api.ListAsync(token, ct);
        var item = list.Value?.SingleOrDefault(x => x.Id == id);
        if (item is null) return NotFound();
        await api.MarkReadAsync(token, id, ct);
        return Url.IsLocalUrl(item.TargetUrl) ? LocalRedirect(item.TargetUrl) : RedirectToAction(nameof(Index));
    }

    [HttpPost("read-all")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        await api.MarkAllReadAsync(token, ct);
        return RedirectToAction(nameof(Index));
    }

    private Task<string?> GetTokenAsync() => HttpContext.GetTokenAsync("access_token");
}
