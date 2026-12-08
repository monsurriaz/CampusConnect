using CampusConnect.Entities.Enums;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Verification;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student)]
[Route("student/verification")]
public sealed class StudentVerificationController(
    StudentVerificationApiClient apiClient) : Controller
{
    [HttpGet("", Name = "StudentVerificationIndex")]
    public async Task<IActionResult> Index(bool featureRequired = false, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        var accessToken = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToAction("Login", "Auth", new { returnUrl = Url.RouteUrl("StudentVerificationIndex") });
        }

        var result = await apiClient.GetMineAsync(accessToken, cancellationToken);
        ViewData["FeatureRequired"] = featureRequired;
        ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        if (!result.Succeeded)
        {
            ViewData["ServiceError"] = string.Join(" ", result.Errors);
        }

        return View(BuildViewModel(result.Value ?? [], new SubmitStudentVerificationViewModel()));
    }

    [HttpPost("submit", Name = "StudentVerificationSubmit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(
        [Bind(Prefix = "Submission")]
        SubmitStudentVerificationViewModel model,
        CancellationToken cancellationToken)
    {
        var accessToken = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToAction("Login", "Auth");
        }

        if (!ModelState.IsValid)
        {
            return await RenderFormAsync(model, accessToken, cancellationToken);
        }

        var result = await apiClient.SubmitAsync(
            accessToken,
            new SubmitStudentVerificationApiRequest(model.StudentIdNumber, model.UniversityEmail),
            cancellationToken);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return await RenderFormAsync(model, accessToken, cancellationToken);
        }

        TempData["StatusMessage"] = "Your verification request is in the review queue.";
        return RedirectToRoute("StudentVerificationIndex");
    }

    private async Task<IActionResult> RenderFormAsync(
        SubmitStudentVerificationViewModel submission,
        string accessToken,
        CancellationToken cancellationToken)
    {
        var result = await apiClient.GetMineAsync(accessToken, cancellationToken);
        if (!result.Succeeded)
        {
            ViewData["ServiceError"] = string.Join(" ", result.Errors);
        }

        return View("Index", BuildViewModel(result.Value ?? [], submission));
    }

    private static StudentVerificationViewModel BuildViewModel(
        IReadOnlyList<StudentVerificationApiItem> items,
        SubmitStudentVerificationViewModel submission) =>
        new()
        {
            History = items.Select(item => new StudentVerificationHistoryViewModel(
                item.StudentIdNumber,
                item.UniversityEmail,
                item.Status,
                item.SubmittedAt,
                item.ReviewedAt,
                item.ReviewNotes)).ToArray(),
            CanSubmit = !items.Any(item => item.Status is StudentVerificationStatus.Pending
                or StudentVerificationStatus.Approved),
            Submission = submission
        };
}
