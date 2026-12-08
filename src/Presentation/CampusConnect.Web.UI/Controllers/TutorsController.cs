using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.StudentProfiles;
using CampusConnect.Web.UI.Services;
using CampusConnect.Web.UI.Models.Tutoring;
using CampusConnect.Web.UI.Models.Reviews;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student)]
[Route("tutors")]
public sealed class TutorsController(StudentProfileApiClient apiClient, StudentVerificationApiClient verificationApi, ReviewsApiClient reviewsApi) : Controller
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

    [HttpGet("offers", Name = "TutorOffersMine")]
    public async Task<IActionResult> MyOffers(CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var offers = await apiClient.GetMyTutorOffersAsync(token, cancellationToken);
        var verified = await IsVerifiedAsync(token, cancellationToken);
        if (!offers.Succeeded) ViewData["ServiceError"] = string.Join(" ", offers.Errors);
        ViewData["StatusMessage"] = TempData["StatusMessage"];
        return View("Mine", new TutorOffersPageViewModel { Offers = offers.Value ?? [], IsVerified = verified });
    }

    [HttpGet("offers/new")]
    public async Task<IActionResult> CreateOffer(CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        if (!await IsVerifiedAsync(token, cancellationToken)) return RedirectToAction(nameof(MyOffers));
        return View("OfferForm", new TutorOfferFormViewModel());
    }

    [HttpPost("offers/new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOffer(TutorOfferFormViewModel model, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        if (!ModelState.IsValid) return View("OfferForm", model);
        var result = await apiClient.CreateTutorOfferAsync(token,
            new(model.Subject, model.Introduction, model.HourlyRate, model.Availability), cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors));
            return View("OfferForm", model);
        }
        TempData["StatusMessage"] = "Tutoring offer submitted. It will appear after admin review.";
        return RedirectToAction(nameof(MyOffers));
    }

    [HttpGet("offers/{id:int}/edit")]
    public async Task<IActionResult> EditOffer(int id, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetMyTutorOffersAsync(token, cancellationToken);
        var offer = result.Value?.SingleOrDefault(x => x.Id == id);
        if (offer is null) return NotFound();
        return View("OfferForm", new TutorOfferFormViewModel { Id = id, Subject = offer.Subject,
            Introduction = offer.Introduction, HourlyRate = offer.HourlyRate, Availability = offer.Availability });
    }

    [HttpPost("offers/{id:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditOffer(int id, TutorOfferFormViewModel model, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        if (!ModelState.IsValid) { model.Id = id; return View("OfferForm", model); }
        var result = await apiClient.UpdateTutorOfferAsync(token, id,
            new(model.Subject, model.Introduction, model.HourlyRate, model.Availability), cancellationToken);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors)); model.Id = id; return View("OfferForm", model); }
        TempData["StatusMessage"] = "Changes submitted for admin review.";
        return RedirectToAction(nameof(MyOffers));
    }

    [HttpPost("offers/{id:int}/active")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetOfferActive(int id, bool active, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.SetTutorOfferActiveAsync(token, id, active, cancellationToken);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? (active ? "Offer is active in the tutor directory." : "Offer hidden from the tutor directory.")
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(MyOffers));
    }

    [HttpGet("request/{offerId:int}")]
    public async Task<IActionResult> RequestSession(int offerId, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetTutorOfferAsync(token, offerId, cancellationToken);
        if (!result.Succeeded || result.Value is null || result.Value.UserId == User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value) return NotFound();
        return View("Request", new TutorSessionPageViewModel(result.Value, new() { Subject = result.Value.Subject }));
    }

    [HttpPost("request/{offerId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestSession(int offerId, [Bind(Prefix = "Form")] TutorSessionRequestFormViewModel model, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var offer = await apiClient.GetTutorOfferAsync(token, offerId, cancellationToken);
        if (!offer.Succeeded || offer.Value is null || offer.Value.UserId == User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value) return NotFound();
        model.Subject = offer.Value.Subject;
        if (!ModelState.IsValid) return View("Request", new TutorSessionPageViewModel(offer.Value, model));
        var localTime = DateTime.SpecifyKind(model.RequestedFor, DateTimeKind.Local);
        var result = await apiClient.CreateTutorSessionAsync(token, offerId,
            new TutorSessionApiInput(model.Subject, new DateTimeOffset(localTime).ToUniversalTime(), model.Message), cancellationToken);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors)); return View("Request", new TutorSessionPageViewModel(offer.Value, model)); }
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
        var reviews = await reviewsApi.MineAsync(token, cancellationToken);
        var reviewed = reviews.Value?.Where(x => x.Kind == "Tutoring").Select(x => x.ContextId).ToHashSet() ?? [];
        return View("MySessions", new TutorSessionsPageViewModel(result.Value ?? [], reviewed));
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

    private async Task<bool> IsVerifiedAsync(string token, CancellationToken cancellationToken)
    {
        var result = await verificationApi.GetMineAsync(token, cancellationToken);
        return result.Value?.Any(item => item.Status == CampusConnect.Entities.Enums.StudentVerificationStatus.Approved) == true;
    }
}
