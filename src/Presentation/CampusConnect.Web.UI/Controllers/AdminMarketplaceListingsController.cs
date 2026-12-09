using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Marketplace;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Moderator)]
[Route("admin/listings")]
public sealed class AdminMarketplaceListingsController(MarketplaceApiClient apiClient) : Controller
{
    [HttpGet("", Name = "AdminMarketplaceListingsIndex")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token))
        {
            return RedirectToAction("Login", "Auth", new
            {
                returnUrl = Url.RouteUrl("AdminMarketplaceListingsIndex")
            });
        }

        return await RenderQueueAsync(token, cancellationToken);
    }

    [HttpPost("review")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(
        ReviewMarketplaceListingViewModel model,
        CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Auth");
        if (!ModelState.IsValid) return await RenderQueueAsync(token, cancellationToken);

        var result = await apiClient.ReviewAsync(
            token,
            model.ListingId,
            new MarketplaceApiReviewRequest(model.Approve, model.ReviewNotes),
            cancellationToken);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
            return await RenderQueueAsync(token, cancellationToken);
        }

        TempData["StatusMessage"] = model.Approve
            ? "The listing is approved and now visible in the marketplace."
            : "The listing was rejected. The review note is now visible to the student.";
        return RedirectToRoute("AdminMarketplaceListingsIndex");
    }

    private async Task<IActionResult> RenderQueueAsync(string token, CancellationToken cancellationToken)
    {
        var result = await apiClient.GetPendingReviewAsync(token, cancellationToken);
        if (!result.Succeeded) ViewData["ServiceError"] = string.Join(" ", result.Errors);
        return View("Index", new MarketplaceReviewQueueViewModel
        {
            Requests = result.Value ?? []
        });
    }
}
