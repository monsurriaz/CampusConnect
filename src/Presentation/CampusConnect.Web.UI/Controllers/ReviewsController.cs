using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Marketplace;
using CampusConnect.Web.UI.Models.Reviews;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student)]
[Route("reviews")]
public sealed class ReviewsController(ReviewsApiClient reviews, MarketplaceApiClient marketplace, StudentProfileApiClient profiles) : Controller
{
    [HttpGet("marketplace/{purchaseId:int}")]
    public async Task<IActionResult> Marketplace(int purchaseId, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var purchases = await marketplace.GetPurchasesAsync(token, ct);
        var purchase = purchases.Value?.SingleOrDefault(x => x.Id == purchaseId && x.Status == CampusConnect.Entities.Enums.MarketplacePurchaseStatus.Accepted);
        if (purchase is null) return NotFound();
        var mine = await reviews.MineAsync(token, ct);
        if (mine.Value?.Any(x => x.Kind == "Marketplace" && x.ContextId == purchaseId) == true)
        {
            TempData["StatusMessage"] = "You already reviewed this purchase.";
            return RedirectToAction("Purchases", "Marketplace");
        }
        return View("Create", new ReviewFormViewModel { ContextId = purchaseId, ContextKind = "Marketplace", SubjectName = purchase.ListingTitle });
    }

    [HttpPost("marketplace/{purchaseId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Marketplace(int purchaseId, ReviewFormViewModel model, CancellationToken ct)
    {
        model.ContextId = purchaseId; model.ContextKind = "Marketplace";
        if (!ModelState.IsValid) return View("Create", model);
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await reviews.MarketplaceAsync(token, purchaseId, new(model.Rating, model.Comment), ct);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors)); return View("Create", model); }
        TempData["StatusMessage"] = "Your review was added to the student’s profile.";
        return RedirectToAction("Purchases", "Marketplace");
    }

    [HttpGet("tutoring/{sessionId:int}")]
    public async Task<IActionResult> Tutoring(int sessionId, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var sessions = await profiles.GetMyTutorSessionsAsync(token, ct);
        var session = sessions.Value?.SingleOrDefault(x => x.Id == sessionId && x.Status == "Completed");
        if (session is null) return NotFound();
        var mine = await reviews.MineAsync(token, ct);
        if (mine.Value?.Any(x => x.Kind == "Tutoring" && x.ContextId == sessionId) == true)
        {
            TempData["StatusMessage"] = "You already reviewed this session.";
            return RedirectToAction("MySessions", "Tutors");
        }
        return View("Create", new ReviewFormViewModel { ContextId = sessionId, ContextKind = "Tutoring", SubjectName = session.TutorName });
    }

    [HttpPost("tutoring/{sessionId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tutoring(int sessionId, ReviewFormViewModel model, CancellationToken ct)
    {
        model.ContextId = sessionId; model.ContextKind = "Tutoring";
        if (!ModelState.IsValid) return View("Create", model);
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await reviews.TutoringAsync(token, sessionId, new(model.Rating, model.Comment), ct);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors)); return View("Create", model); }
        TempData["StatusMessage"] = "Your tutor review was added to the student’s profile.";
        return RedirectToAction("MySessions", "Tutors");
    }

    private Task<string?> GetTokenAsync() => HttpContext.GetTokenAsync("access_token");
}
