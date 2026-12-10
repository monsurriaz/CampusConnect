using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.StudentProfiles;
using CampusConnect.Web.UI.Services;
using CampusConnect.Web.UI.Models.Tutoring;
using CampusConnect.Web.UI.Models.Reviews;
using CampusConnect.Web.UI.Models.Messaging;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusConnect.Web.UI.Filters;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student)]
[TypeFilter(typeof(VerifiedStudentFeatureFilter))]
[Route("tutors")]
public sealed class TutorsController(StudentProfileApiClient apiClient, StudentVerificationApiClient verificationApi, ReviewsApiClient reviewsApi, MessagingApiClient messagingApi) : Controller
{
    [HttpGet("", Name = "TutorsIndex")]
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Auth");
        var result = await apiClient.SearchTutorsAsync(token, search, cancellationToken);
        var ownOffers = await apiClient.GetMyTutorOffersAsync(token, cancellationToken);
        ViewData["HasTutorOffers"] = ownOffers.Value?.Count > 0;
        var tutors = result.Value ?? [];
        var slotCounts = new Dictionary<int, int>();
        foreach (var tutor in tutors)
            slotCounts[tutor.Id] = await GetOpenSlotCountAsync(token, tutor, cancellationToken);
        ViewData["OpenTutorSlots"] = slotCounts;
        return View(new TutorDirectoryViewModel(search, tutors,
            result.Succeeded ? null : string.Join(" ", result.Errors)));
    }

    [HttpGet("offers", Name = "TutorOffersMine")]
    public async Task<IActionResult> MyOffers(CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var offers = await apiClient.GetMyTutorOffersAsync(token, cancellationToken);
        ViewData["HasTutorOffers"] = offers.Value?.Count > 0;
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
            new(model.Subject, model.Introduction, model.HourlyRate, model.ToAvailability()), cancellationToken);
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
            Introduction = offer.Introduction, HourlyRate = offer.HourlyRate, WeeklySlots = ParseWeeklySlots(offer.Availability) });
    }

    [HttpPost("offers/{id:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditOffer(int id, TutorOfferFormViewModel model, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        if (!ModelState.IsValid) { model.Id = id; return View("OfferForm", model); }
        var result = await apiClient.UpdateTutorOfferAsync(token, id,
            new(model.Subject, model.Introduction, model.HourlyRate, model.ToAvailability()), cancellationToken);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors)); model.Id = id; return View("OfferForm", model); }
        TempData["StatusMessage"] = result.Value?.Status == "Approved"
            ? "Your approved tutoring offer was updated and remains available."
            : "Changes saved and sent for admin review.";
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
        return View("Request", await BuildSessionPageAsync(token, result.Value, new() { Subject = result.Value.Subject }, cancellationToken));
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
        if (!ModelState.IsValid) return View("Request", await BuildSessionPageAsync(token, offer.Value, model, cancellationToken));
        var result = await apiClient.CreateTutorSessionAsync(token, offerId,
            new TutorSessionApiInput(model.Subject, model.RequestedFor.ToUniversalTime(), model.Message), cancellationToken);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors)); return View("Request", await BuildSessionPageAsync(token, offer.Value, model, cancellationToken)); }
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

    [HttpGet("sessions/{id:int}")]
    public async Task<IActionResult> SessionConversation(int id, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var sessions = await apiClient.GetMyTutorSessionsAsync(token, cancellationToken);
        var inbox = await apiClient.GetTutorSessionInboxAsync(token, cancellationToken);
        var item = sessions.Value?.SingleOrDefault(x => x.Id == id) ?? inbox.Value?.SingleOrDefault(x => x.Id == id);
        if (item is null || item.Status is not ("Accepted" or "Completed")) return NotFound();
        var conversation = await messagingApi.OpenServiceConversationAsync(token, "tutoring", id, cancellationToken);
        if (!conversation.Succeeded || conversation.Value is null)
        {
            ViewData["ServiceError"] = string.Join(" ", conversation.Errors);
            return View("SessionConversation", new TutorSessionConversationPageViewModel(item, null, [], CurrentUserId(), IsTutor: item.TutorUserId == CurrentUserId()));
        }
        var details = await messagingApi.GetAsync(token, conversation.Value.Id, cancellationToken);
        ViewData["ServiceError"] = details.Succeeded ? null : string.Join(" ", details.Errors);
        ViewData["StatusMessage"] = TempData["StatusMessage"];
        ViewData["ErrorMessage"] = TempData["ErrorMessage"];
        if (details.Succeeded) await messagingApi.MarkReadAsync(token, conversation.Value.Id, cancellationToken);
        return View("SessionConversation", new TutorSessionConversationPageViewModel(item,
            details.Value?.Conversation ?? conversation.Value, details.Value?.Messages ?? [], CurrentUserId(), item.TutorUserId == CurrentUserId()));
    }

    [HttpPost("sessions/{id:int}/messages")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendSessionMessage(int id, string body, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var conversation = await messagingApi.OpenServiceConversationAsync(token, "tutoring", id, cancellationToken);
        if (!conversation.Succeeded || conversation.Value is null) TempData["ErrorMessage"] = string.Join(" ", conversation.Errors);
        else
        {
            var sent = await messagingApi.SendAsync(token, conversation.Value.Id, new(body), cancellationToken);
            if (!sent.Succeeded) TempData["ErrorMessage"] = string.Join(" ", sent.Errors);
        }
        return RedirectToAction(nameof(SessionConversation), new { id });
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
        var conversationError = (string?)null;
        if (result.Succeeded && accept)
        {
            var conversation = await messagingApi.OpenServiceConversationAsync(token, "tutoring", id, cancellationToken);
            if (!conversation.Succeeded)
                conversationError = $"The request was accepted, but the session discussion could not be opened: {string.Join(" ", conversation.Errors)}";
        }
        if (!result.Succeeded) TempData["ErrorMessage"] = string.Join(" ", result.Errors);
        else
        {
            TempData["StatusMessage"] = accept ? "You accepted the session request." : "You declined the session request.";
            if (conversationError is not null) TempData["ErrorMessage"] = conversationError;
        }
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
    private string CurrentUserId() => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;

    private async Task<TutorSessionPageViewModel> BuildSessionPageAsync(string token, TutorOfferApiItem offer, TutorSessionRequestFormViewModel form, CancellationToken cancellationToken)
    {
        var unavailable = await apiClient.GetUnavailableTutorSlotsAsync(token, offer.Id, cancellationToken);
        var booked = unavailable.Value?.Select(slot => slot.UtcDateTime).ToHashSet() ?? [];
        var nowDhaka = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(6));
        var recurring = ParseWeeklySlots(offer.Availability).Where(x => x.Enabled && TimeOnly.TryParseExact(x.Time, "HH:mm", out _)).ToArray();
        var available = Enumerable.Range(0, 56)
            .Select(offset => nowDhaka.Date.AddDays(offset))
            .SelectMany(date => recurring.Where(slot => slot.Day == date.DayOfWeek)
                .Select(slot => DateTimeOffset.TryParseExact($"{date:yyyy-MM-dd}T{slot.Time}+06:00", "yyyy-MM-dd'T'HH:mmzzz",
                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var candidate)
                    ? (DateTimeOffset?)candidate : null))
            .Where(slot => slot.HasValue && slot.Value > DateTimeOffset.UtcNow && !booked.Contains(slot.Value.UtcDateTime))
            .Select(slot => slot!.Value).OrderBy(slot => slot.UtcDateTime).ToArray();
        return new TutorSessionPageViewModel(offer, form, available);
    }

    private async Task<int> GetOpenSlotCountAsync(string token, TutorOfferApiItem offer, CancellationToken ct)
    {
        var unavailable = await apiClient.GetUnavailableTutorSlotsAsync(token, offer.Id, ct);
        var booked = unavailable.Value?.Select(slot => slot.UtcDateTime).ToHashSet() ?? [];
        var now = DateTimeOffset.UtcNow;
        var local = now.ToOffset(TimeSpan.FromHours(6));
        return Enumerable.Range(0, 56).Select(offset => local.Date.AddDays(offset))
            .SelectMany(date => ParseWeeklySlots(offer.Availability).Where(slot => slot.Enabled && slot.Day == date.DayOfWeek
                && TimeOnly.TryParseExact(slot.Time, "HH:mm", out _)).Select(slot =>
                DateTimeOffset.TryParseExact($"{date:yyyy-MM-dd}T{slot.Time}+06:00", "yyyy-MM-dd'T'HH:mmzzz",
                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var value)
                    ? (DateTimeOffset?)value : null))
            .Count(slot => slot.HasValue && slot.Value > now && !booked.Contains(slot.Value.UtcDateTime));
    }

    private static List<TutorWeeklySlotFormItem> ParseWeeklySlots(string? availability)
    {
        var slots = Enum.GetValues<DayOfWeek>().Select(day => new TutorWeeklySlotFormItem { Day = day }).ToList();
        foreach (var line in (availability ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var split = line.Split('=', 2);
            if (split.Length != 2) continue;
            if (split[0].Length != 3 || !Enum.GetValues<DayOfWeek>().Any(value => value.ToString()[..3].Equals(split[0], StringComparison.OrdinalIgnoreCase))) continue;
            var day = Enum.GetValues<DayOfWeek>().Single(value => value.ToString()[..3].Equals(split[0], StringComparison.OrdinalIgnoreCase));
            var item = slots.Single(x => x.Day == day);
            item.Enabled = true;
            item.Time = split[1].Length >= 5 ? split[1][..5] : null;
        }
        return slots;
    }

    private async Task<bool> IsVerifiedAsync(string token, CancellationToken cancellationToken)
    {
        var result = await verificationApi.GetMineAsync(token, cancellationToken);
        return result.Value?.Any(item => item.Status == CampusConnect.Entities.Enums.StudentVerificationStatus.Approved) == true;
    }
}
