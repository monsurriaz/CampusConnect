using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Administration;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Policy = ApplicationPermissions.ServiceConversationReadAll)]
[Route("admin/service-conversations")]
public sealed class AdminServiceConversationsController(AdministrationApiClient api) : Controller
{
    [HttpGet("", Name = "AdminServiceConversationsIndex")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.ServiceConversationsAsync(token, ct);
        var audit = User.IsInRole(ApplicationRoles.Administrator) ? await api.ServiceConversationAuditAsync(token, ct) : null;
        ViewData["Audit"] = audit?.Value ?? [];
        ViewData["ServiceError"] = result.Succeeded ? null : string.Join(" ", result.Errors);
        ViewData["AuditError"] = audit is { Succeeded: false } ? string.Join(" ", audit.Errors) : null;
        return View(result.Value ?? []);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Open(int id, CancellationToken ct)
    {
        var result = await FindConversationAsync(id, ct);
        return result is null ? NotFound() : View("Details", new ServiceConversationPageViewModel(result, [], null, null));
    }

    [HttpPost("{id:int}/read"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Read(int id, string reason, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length is < 10 or > 500)
        {
            var item = await FindConversationAsync(id, ct);
            return item is null ? NotFound() : View("Details", new ServiceConversationPageViewModel(item, [], reason,
                "Enter a clear case-related reason of 10–500 characters before opening the thread."));
        }
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.ReadServiceConversationAsync(token, id, new(reason.Trim()), ct);
        if (!result.Succeeded)
        {
            var item = await FindConversationAsync(id, ct);
            return item is null ? NotFound() : View("Details", new ServiceConversationPageViewModel(item, [], reason, string.Join(" ", result.Errors)));
        }
        var view = result.Value!;
        return View("Details", new ServiceConversationPageViewModel(view.Conversation, view.Messages, view.Reason, null));
    }

    private async Task<ServiceConversationReviewApiItem?> FindConversationAsync(int id, CancellationToken ct)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return null;
        var result = await api.ServiceConversationsAsync(token, ct);
        return result.Value?.SingleOrDefault(x => x.Id == id);
    }
}
