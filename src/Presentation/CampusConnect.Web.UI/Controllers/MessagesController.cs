using System.Security.Claims;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Messaging;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student)]
[Route("messages")]
public sealed class MessagesController(MessagingApiClient messages, StudentProfileApiClient profiles) : Controller
{
    [HttpGet("", Name = "MessagesIndex")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await messages.ListAsync(token, ct);
        return View(new ConversationListViewModel(result.Value ?? [], result.Succeeded ? null : string.Join(" ", result.Errors)));
    }

    [HttpGet("new")]
    public async Task<IActionResult> New(string recipientUserId, string? contextType, int? contextId, string? contextLabel, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        if (string.IsNullOrWhiteSpace(recipientUserId) || recipientUserId == CurrentUserId()) return BadRequest();
        var profile = await profiles.GetPublicAsync(token, recipientUserId, ct);
        if (!profile.Succeeded || profile.Value?.Profile is null) return NotFound();
        if (contextType is not null && (contextType is not ("tutoring" or "resource" or "purchase") || contextId is null)) return BadRequest();
        return View(new ComposeMessageViewModel { RecipientUserId = recipientUserId,
            RecipientName = $"{profile.Value.Profile.FirstName} {profile.Value.Profile.LastName}",
            ContextType = contextType, ContextId = contextId, ContextLabel = contextLabel });
    }

    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(ComposeMessageViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await messages.StartAsync(token, new(model.RecipientUserId, model.Body, model.ContextType, model.ContextId), ct);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors)); return View(model); }
        return RedirectToAction(nameof(Conversation), new { id = result.Value!.Id });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Conversation(int id, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await messages.GetAsync(token, id, ct);
        if (!result.Succeeded || result.Value is null) return NotFound();
        await messages.MarkReadAsync(token, id, ct);
        return View(new ConversationPageViewModel(result.Value.Conversation, result.Value.Messages,
            CurrentUserId() ?? string.Empty, result.Succeeded ? null : string.Join(" ", result.Errors)));
    }

    [HttpPost("{id:int}/send")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(int id, string body, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await messages.SendAsync(token, id, new(body), ct);
        if (!result.Succeeded) TempData["ErrorMessage"] = string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Conversation), new { id });
    }

    private Task<string?> GetTokenAsync() => HttpContext.GetTokenAsync("access_token");
    private string? CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);
}
