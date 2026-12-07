using CampusConnect.Entities.Enums;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Dashboard;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student + "," + ApplicationRoles.Administrator)]
[Route("dashboard")]
public sealed class DashboardController(
    MarketplaceApiClient marketplaceApi,
    StudentVerificationApiClient verificationApi,
    StudentProfileApiClient profileApi) : Controller
{
    [HttpGet("", Name = "DashboardIndex")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToAction("Login", "Auth", new { returnUrl = Url.RouteUrl("DashboardIndex") });

        if (User.IsInRole(ApplicationRoles.Administrator))
        {
            var listingsTask = marketplaceApi.GetPendingReviewAsync(token, cancellationToken);
            var verificationsTask = verificationApi.GetPendingAsync(token, cancellationToken);
            var tutorsTask = profileApi.GetPendingTutorsAsync(token, cancellationToken);
            await Task.WhenAll(listingsTask, verificationsTask, tutorsTask);

            var listings = await listingsTask;
            var verifications = await verificationsTask;
            var tutors = await tutorsTask;
            return View("Administrator", new AdministratorDashboardViewModel
            {
                PendingListings = listings.Value ?? [],
                PendingVerifications = verifications.Value ?? [],
                PendingTutors = tutors.Value ?? [],
                Errors = listings.Errors.Concat(verifications.Errors).Concat(tutors.Errors).Distinct().ToArray()
            });
        }

        var saleListingsTask = marketplaceApi.GetMineAsync(token, cancellationToken);
        var resourceOffersTask = marketplaceApi.GetMyResourcesAsync(token, cancellationToken);
        var myRequestsTask = marketplaceApi.GetMyResourceRequestsAsync(token, cancellationToken);
        var inboxTask = marketplaceApi.GetResourceRequestInboxAsync(token, cancellationToken);
        var verificationTask = verificationApi.GetMineAsync(token, cancellationToken);
        var profileTask = profileApi.GetMineAsync(token, cancellationToken);
        await Task.WhenAll(saleListingsTask, resourceOffersTask, myRequestsTask, inboxTask, verificationTask, profileTask);

        var saleListings = await saleListingsTask;
        var resourceOffers = await resourceOffersTask;
        var myRequests = await myRequestsTask;
        var inbox = await inboxTask;
        var verification = await verificationTask;
        var profile = await profileTask;
        var latestVerification = verification.Value?.OrderByDescending(item => item.SubmittedAt).FirstOrDefault();

        return View("Student", new StudentDashboardViewModel
        {
            Listings = saleListings.Value ?? [],
            ResourceOffers = resourceOffers.Value ?? [],
            Requests = myRequests.Value ?? [],
            Inbox = inbox.Value ?? [],
            VerificationStatus = latestVerification?.Status,
            HasVerificationRequest = latestVerification is not null,
            HasProfile = profile.Value?.Exists == true,
            Errors = saleListings.Errors.Concat(resourceOffers.Errors).Concat(myRequests.Errors)
                .Concat(inbox.Errors).Concat(verification.Errors).Concat(profile.Errors).Distinct().ToArray()
        });
    }
}
