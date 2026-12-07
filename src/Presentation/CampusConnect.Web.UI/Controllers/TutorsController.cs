using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.StudentProfiles;
using CampusConnect.Web.UI.Services;
using CampusConnect.Web.UI.Models.Tutoring;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student)]
[Route("tutors")]
public sealed class TutorsController(StudentProfileApiClient apiClient) : Controller
{
    [HttpGet("", Name = "TutorsIndex")]
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Auth");
        var result = await apiClient.SearchTutorsAsync(token, search, cancellationToken);
        return View(new TutorDirectoryViewModel(search, result.Value ?? [],
            result.Succeeded ? null : string.Join(" ", result.Errors)));
    }

    [HttpGet("request/{userId}")]
    public async Task<IActionResult> RequestSession(string userId, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetPublicAsync(token, userId, cancellationToken);
        if (!result.Succeeded || result.Value?.Profile is null) return NotFound();
        var tutor = result.Value.Profile;
        if (tutor.UserId == User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value) return Forbid();
        if (tutor.TutorOfferStatus != "Approved" || !tutor.OffersTutoring) return NotFound();
        return View("Request", new TutorSessionPageViewModel(tutor, new()));
    }

    [HttpPost("request/{userId}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestSession(
        string userId, [Bind(Prefix = "Form")] TutorSessionRequestFormViewModel model,
        CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var profileResult = await apiClient.GetPublicAsync(token, userId, cancellationToken);
        if (!profileResult.Succeeded || profileResult.Value?.Profile is null) return NotFound();
        var tutor = profileResult.Value.Profile;
        if (tutor.UserId == User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value) return Forbid();
        if (!ModelState.IsValid)
            return View("Request", new TutorSessionPageViewModel(tutor, model));

        var localTime = DateTime.SpecifyKind(model.RequestedFor, DateTimeKind.Local);
        var requestedFor = new DateTimeOffset(localTime).ToUniversalTime();
        var result = await apiClient.CreateTutorSessionAsync(token, userId,
            new TutorSessionApiInput(model.Subject, requestedFor, model.Message), cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors));
            return View("Request", new TutorSessionPageViewModel(tutor, model));
        }
        TempData["StatusMessage"] = "Your session request was sent to the tutor. It is not confirmed until they accept it.";
        return RedirectToAction(nameof(MySessions));
    }

    [HttpGet("requests")]
    public async Task<IActionResult> MySessions(CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetMyTutorSessionsAsync(token, cancellationToken);
        ViewData["StatusMessage"] = TempData["StatusMessage"];
        if (!result.Succeeded) ViewData["ServiceError"] = string.Join(" ", result.Errors);
        return View("MySessions", result.Value ?? []);
    }

    [HttpGet("inbox")]
    public async Task<IActionResult> Inbox(CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetTutorSessionInboxAsync(token, cancellationToken);
        ViewData["StatusMessage"] = TempData["StatusMessage"];
        ViewData["ErrorMessage"] = TempData["ErrorMessage"];
        if (!result.Succeeded) ViewData["ServiceError"] = string.Join(" ", result.Errors);
        return View("Inbox", result.Value ?? []);
    }

    [HttpPost("requests/{id:int}/respond")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Respond(int id, bool accept, string? decisionNote, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.RespondTutorSessionAsync(token, id, new(accept, decisionNote), cancellationToken);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? accept ? "You accepted the session request." : "You declined the session request."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Inbox));
    }

    [HttpPost("requests/{id:int}/complete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.CompleteTutorSessionAsync(token, id, cancellationToken);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? "The tutoring session was marked complete."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Inbox));
    }

    private Task<string?> GetTokenAsync() => HttpContext.GetTokenAsync("access_token");
}
