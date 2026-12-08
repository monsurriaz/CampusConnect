using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Connections;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student), Route("connections")]
public sealed class ConnectionsController(StudentConnectionsApiClient api) : Controller
{
    [HttpGet("", Name = "ConnectionsIndex")]
    public async Task<IActionResult> Index(string? search, CancellationToken ct)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return RedirectToAction("Login", "Auth");
        var incomingTask = api.IncomingAsync(token, ct);
        var connectionsTask = api.MineAsync(token, ct);
        var resultsTask = string.IsNullOrWhiteSpace(search) || search.Trim().Length < 2
            ? Task.FromResult<ApiResult<IReadOnlyList<StudentConnectionApiItem>>>(ApiResult<IReadOnlyList<StudentConnectionApiItem>>.Success(Array.Empty<StudentConnectionApiItem>()))
            : api.SearchAsync(token, search.Trim(), ct);
        await Task.WhenAll(incomingTask, connectionsTask, resultsTask);
        var errors = new[] { incomingTask.Result, connectionsTask.Result, resultsTask.Result }
            .Where(x => !x.Succeeded).SelectMany(x => x.Errors).Distinct();
        return View(new ConnectionsPageViewModel(search, resultsTask.Result.Value ?? [], incomingTask.Result.Value ?? [],
            connectionsTask.Result.Value ?? [], errors.Any() ? string.Join(" ", errors) : null,
            TempData["StatusMessage"] as string));
    }

    [HttpPost("{userId}/request"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(string userId, CancellationToken ct)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.SendRequestAsync(token, userId, ct);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded ? "Connection request sent." : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{requestId:int}/respond"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Respond(int requestId, bool accept, CancellationToken ct)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.RespondAsync(token, requestId, accept, ct);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? accept ? "Connection accepted." : "Request declined."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Index));
    }
}
