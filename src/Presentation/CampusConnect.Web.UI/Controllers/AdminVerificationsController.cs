using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Verification;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.SupportAdmin)]
[Route("admin/verifications")]
public sealed class AdminVerificationsController(
    StudentVerificationApiClient apiClient) : Controller
{
    [HttpGet("", Name = "AdminVerificationsIndex")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var accessToken = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToAction("Login", "Auth", new { returnUrl = Url.RouteUrl("AdminVerificationsIndex") });
        }

        return await RenderQueueAsync(accessToken, cancellationToken);
    }

    [HttpPost("review", Name = "AdminVerificationsReview")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(
        ReviewVerificationViewModel model,
        CancellationToken cancellationToken)
    {
        var accessToken = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToAction("Login", "Auth");
        }

        if (!ModelState.IsValid)
        {
            return await RenderQueueAsync(accessToken, cancellationToken);
        }

        var result = await apiClient.ReviewAsync(
            accessToken,
            model.VerificationId,
            new ReviewStudentVerificationApiRequest(model.Approve, model.ReviewNotes),
            cancellationToken);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return await RenderQueueAsync(accessToken, cancellationToken);
        }

        TempData["StatusMessage"] = model.Approve
            ? "The student verification was approved."
            : "The student verification was rejected.";
        return RedirectToRoute("AdminVerificationsIndex");
    }

    private async Task<IActionResult> RenderQueueAsync(
        string accessToken,
        CancellationToken cancellationToken)
    {
        var result = await apiClient.GetPendingAsync(accessToken, cancellationToken);
        if (!result.Succeeded)
        {
            ViewData["ServiceError"] = string.Join(" ", result.Errors);
        }

        return View("Index", new AdminVerificationQueueViewModel
        {
            Requests = (result.Value ?? []).Select(item => new PendingVerificationViewModel(
                item.Id,
                item.Email,
                item.StudentIdNumber,
                item.UniversityEmail,
                item.SubmittedAt)).ToArray()
        });
    }
}
