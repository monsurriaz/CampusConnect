using System.Security.Claims;
using CampusConnect.Entities.Enums;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Marketplace;
using CampusConnect.Web.UI.Models.Resources;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusConnect.Web.UI.Filters;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student + "," + ApplicationRoles.Administrator)]
[TypeFilter(typeof(VerifiedStudentFeatureFilter))]
[Route("resources")]
public sealed class ResourcesController(MarketplaceApiClient apiClient) : Controller
{
    [HttpGet("", Name = "ResourcesIndex")]
    public async Task<IActionResult> Index(string? search, MarketplaceCategory? category, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.BrowseResourcesAsync(token, search, category, cancellationToken);
        if (!result.Succeeded) ViewData["ServiceError"] = string.Join(" ", result.Errors);
        return View(new ResourceBrowseViewModel
        {
            Search = search,
            Category = category,
            Offers = result.Value ?? []
        });
    }

    [Authorize(Roles = ApplicationRoles.Student)]
    [HttpGet("new")]
    public IActionResult Create() => View(new ResourceOfferFormViewModel());

    [Authorize(Roles = ApplicationRoles.Student)]
    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ResourceOfferFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.CreateResourceAsync(token, ToApiRequest(model), cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors));
            return View(model);
        }
        TempData["StatusMessage"] = "Your resource offer was sent for admin review. It will appear after approval.";
        return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
    }

    [HttpGet("{id:int}", Name = "ResourceDetails")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetResourceAsync(token, id, cancellationToken);
        if (!result.Succeeded) return NotFound();
        var offer = result.Value!;
        ViewData["StatusMessage"] = TempData["StatusMessage"];
        return View(new ResourceDetailsViewModel(
            offer,
            offer.SellerUserId == CurrentUserId()));
    }

    [Authorize(Roles = ApplicationRoles.Student)]
    [HttpGet("{id:int}/request")]
    public async Task<IActionResult> RequestResource(int id, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetResourceAsync(token, id, cancellationToken);
        if (!result.Succeeded) return NotFound();
        if (result.Value!.SellerUserId == CurrentUserId()) return Forbid();
        if (result.Value.Status != MarketplaceListingStatus.Available) return NotFound();
        var defaultKind = result.Value.Mode == MarketplaceListingMode.Rent
            ? ResourceRequestKind.Rent
            : ResourceRequestKind.Borrow;
        return View("Request", new ResourceRequestPageViewModel(
            result.Value,
            new ResourceRequestFormViewModel { ListingId = id, Kind = defaultKind }));
    }

    [Authorize(Roles = ApplicationRoles.Student)]
    [HttpPost("{id:int}/request")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestResource(
        int id,
        [Bind(Prefix = "Form")]
        ResourceRequestFormViewModel model,
        CancellationToken cancellationToken)
    {
        model.ListingId = id;
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var listingResult = await apiClient.GetResourceAsync(token, id, cancellationToken);
        if (!listingResult.Succeeded) return NotFound();
        if (listingResult.Value!.SellerUserId == CurrentUserId()) return Forbid();
        if (listingResult.Value.Status != MarketplaceListingStatus.Available) return NotFound();
        if (!ModelState.IsValid)
            return View("Request", new ResourceRequestPageViewModel(listingResult.Value!, model));

        var result = await apiClient.CreateResourceRequestAsync(token, new ResourceRequestApiInput(
            id, model.Kind, model.StartDate, model.EndDate, model.PaymentMethod,
            model.PaymentTransactionId, model.Message), cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors));
            return View("Request", new ResourceRequestPageViewModel(listingResult.Value!, model));
        }
        TempData["StatusMessage"] = "Your request was sent to the owner. It is not confirmed until they accept it.";
        return RedirectToAction(nameof(MyRequests));
    }

    [Authorize(Roles = ApplicationRoles.Student)]
    [HttpGet("mine")]
    public async Task<IActionResult> Mine(CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetMyResourcesAsync(token, cancellationToken);
        if (!result.Succeeded) ViewData["ServiceError"] = string.Join(" ", result.Errors);
        return View(result.Value ?? []);
    }

    [Authorize(Roles = ApplicationRoles.Student)]
    [HttpGet("requests")]
    public async Task<IActionResult> MyRequests(CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetMyResourceRequestsAsync(token, cancellationToken);
        if (!result.Succeeded) ViewData["ServiceError"] = string.Join(" ", result.Errors);
        ViewData["StatusMessage"] = TempData["StatusMessage"];
        return View(result.Value ?? []);
    }

    [Authorize(Roles = ApplicationRoles.Student)]
    [HttpGet("inbox")]
    public async Task<IActionResult> Inbox(CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetResourceRequestInboxAsync(token, cancellationToken);
        if (!result.Succeeded) ViewData["ServiceError"] = string.Join(" ", result.Errors);
        ViewData["StatusMessage"] = TempData["StatusMessage"];
        ViewData["ErrorMessage"] = TempData["ErrorMessage"];
        return View(result.Value ?? []);
    }

    [Authorize(Roles = ApplicationRoles.Student)]
    [HttpPost("requests/{id:int}/respond")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Respond(int id, bool accept, string? decisionNote, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.RespondResourceRequestAsync(
            token, id, new ResourceRequestDecisionApiInput(accept, decisionNote), cancellationToken);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? accept ? "You accepted the request. The dates are now reserved." : "You declined the request."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Inbox));
    }

    [Authorize(Roles = ApplicationRoles.Student)]
    [HttpPost("requests/{id:int}/complete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.CompleteResourceRequestAsync(token, id, cancellationToken);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? "The resource was marked as returned."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Inbox));
    }

    private Task<string?> GetTokenAsync() => HttpContext.GetTokenAsync("access_token");
    private string? CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private static MarketplaceApiRequest ToApiRequest(ResourceOfferFormViewModel model) => new(
        model.Title,
        model.Description,
        MarketplaceListingKind.Product,
        null,
        model.Category,
        model.Condition,
        0,
        model.Mode,
        model.DailyRentalRate,
        null,
        model.TrackInventory,
        model.InventoryQuantity);
}
