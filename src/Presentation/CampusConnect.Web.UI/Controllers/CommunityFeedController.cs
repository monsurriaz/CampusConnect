using System.Security.Claims;
using CampusConnect.Entities.Enums;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.CommunityFeed;
using CampusConnect.Web.UI.Services;
using CampusConnect.Web.UI.Filters;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student)]
[TypeFilter(typeof(VerifiedStudentFeatureFilter))]
[Route("community")]
public sealed class CommunityFeedController(CommunityFeedApiClient api) : Controller
{
    [HttpGet("", Name = "CommunityFeedIndex")]
    public async Task<IActionResult> Index(CommunityPostKind? kind, string sort = "Latest", CancellationToken ct = default)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        if (sort is not ("Latest" or "LatestActivity" or "Relevant")) sort = "Latest";
        var result = await api.BrowseAsync(token, kind, sort, ct);
        return View(new CommunityFeedPageViewModel(kind, sort, result.Value ?? [], result.Succeeded ? null : string.Join(" ", result.Errors)));
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine(CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.MineAsync(token, ct);
        return View(new CommunityFeedMineViewModel(result.Value ?? [], result.Succeeded ? null : string.Join(" ", result.Errors)));
    }

    [HttpGet("new")]
    public IActionResult Create() => View(new CommunityPostFormViewModel());

    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CommunityPostFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var starts = ToOffset(model.StartsAt); var ends = ToOffset(model.EndsAt);
        var result = await api.CreateAsync(token, new(model.Kind, model.Title, model.Body, model.Location, starts, ends, Visibility: model.Visibility), ct);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors)); return View(model); }
        TempData["StatusMessage"] = "Your post is live in the campus feed.";
        return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.GetAsync(token, id, ct);
        if (!result.Succeeded || result.Value is null) return NotFound();
        return View(new CommunityPostPageViewModel(result.Value,
            result.Value.Post.AuthorUserId == User.FindFirstValue(ClaimTypes.NameIdentifier),
            TempData["ErrorMessage"] as string, TempData["StatusMessage"] as string));
    }

    [HttpPost("{id:int}/replies")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int id, string body, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.ReplyAsync(token, id, new(body), ct);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded ? "Your reply was posted." : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/resolve")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(int id, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.ResolveAsync(token, id, ct);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded ? "Your post is marked resolved." : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/report")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Report(int id, string reason, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.ReportAsync(token, id, new(reason), ct);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? "Thank you. The report was sent to campus administrators." : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/appeal"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Appeal(int id, string reason, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.AppealAsync(token, id, new(reason), ct);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? "Your appeal was sent for moderator review." : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Details), new { id });
    }

    private Task<string?> GetTokenAsync() => HttpContext.GetTokenAsync("access_token");
    private static DateTimeOffset? ToOffset(DateTime? value) => value is null ? null : new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Local)).ToUniversalTime();
}
