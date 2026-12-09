using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.StudentProfiles;
using CampusConnect.Web.UI.Services;
using CampusConnect.Web.UI.Models.Tutoring;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Moderator)]
[Route("admin/tutors")]
public sealed class AdminTutorReviewsController(StudentProfileApiClient apiClient) : Controller
{
    [HttpGet("", Name = "AdminTutorReviewsIndex")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToAction("Login", "Auth", new { returnUrl = Url.RouteUrl("AdminTutorReviewsIndex") });
        return await RenderQueueAsync(token, cancellationToken);
    }

    [HttpPost("review")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(ReviewTutorOfferViewModel model, CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Auth");
        if (!ModelState.IsValid) return await RenderQueueAsync(token, cancellationToken);

        var result = await apiClient.ReviewTutorAsync(token, model.OfferId,
            new TutorOfferReviewApiInput(model.Approve, model.ReviewNotes), cancellationToken);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
            return await RenderQueueAsync(token, cancellationToken);
        }

        TempData["StatusMessage"] = model.Approve
            ? "The tutor offer is approved and now visible in the tutor directory."
            : "The tutor offer was rejected. Your note is visible to the student.";
        return RedirectToRoute("AdminTutorReviewsIndex");
    }

    private async Task<IActionResult> RenderQueueAsync(string token, CancellationToken cancellationToken)
    {
        var result = await apiClient.GetPendingTutorsAsync(token, cancellationToken);
        if (!result.Succeeded) ViewData["ServiceError"] = string.Join(" ", result.Errors);
        return View("Index", new TutorReviewViewModel { PendingOffers = result.Value ?? [] });
    }
}
