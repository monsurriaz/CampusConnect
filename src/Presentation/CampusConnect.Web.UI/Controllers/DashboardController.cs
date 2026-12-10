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
    StudentProfileApiClient profileApi,
    CollaborationApiClient collaborationApi) : Controller
{
    [HttpGet("", Name = "DashboardIndex")]
    public IActionResult Index() => HasStaffWorkspace()
        ? RedirectToAction(nameof(Admin))
        : RedirectToAction(nameof(Student));

    [HttpGet("admin", Name = "StaffDashboardIndex")]
    public async Task<IActionResult> Admin(CancellationToken cancellationToken)
    {
        if (!HasStaffWorkspace()) return Forbid();
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");

        var model = new AdministratorDashboardViewModel
        {
            CanReviewVerifications = Has(ApplicationPermissions.StudentVerificationReview),
            CanReviewListings = Has(ApplicationPermissions.ListingModerate),
            CanReviewReports = Has(ApplicationPermissions.CommunityReportManage),
            CanManageEvents = Has(ApplicationPermissions.CampusEventManage),
            CanManageAccess = Has(ApplicationPermissions.StaffAccessManage),
            CanReviewServiceConversations = Has(ApplicationPermissions.ServiceConversationReadAll)
        };
        var listingsTask = model.CanReviewListings ? marketplaceApi.GetPendingReviewAsync(token, cancellationToken) : null;
        var verificationsTask = model.CanReviewVerifications ? verificationApi.GetPendingAsync(token, cancellationToken) : null;
        var tutorsTask = model.CanReviewListings ? profileApi.GetPendingTutorsAsync(token, cancellationToken) : null;
        var tasks = new List<Task>();
        if (listingsTask is not null) tasks.Add(listingsTask);
        if (verificationsTask is not null) tasks.Add(verificationsTask);
        if (tutorsTask is not null) tasks.Add(tutorsTask);
        await Task.WhenAll(tasks);
        model.PendingListings = listingsTask is null ? [] : (await listingsTask).Value ?? [];
        model.PendingVerifications = verificationsTask is null ? [] : (await verificationsTask).Value ?? [];
        model.PendingTutors = tutorsTask is null ? [] : (await tutorsTask).Value ?? [];
        model.Errors = new[]
        {
            listingsTask is null ? [] : (await listingsTask).Errors,
            verificationsTask is null ? [] : (await verificationsTask).Errors,
            tutorsTask is null ? [] : (await tutorsTask).Errors
        }.SelectMany(x => x).Distinct().ToArray();
        return View("Administrator", model);
    }

    [HttpGet("student", Name = "StudentDashboardIndex")]
    public async Task<IActionResult> Student(CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var saleListingsTask = marketplaceApi.GetMineAsync(token, cancellationToken);
        var resourceOffersTask = marketplaceApi.GetMyResourcesAsync(token, cancellationToken);
        var myRequestsTask = marketplaceApi.GetMyResourceRequestsAsync(token, cancellationToken);
        var inboxTask = marketplaceApi.GetResourceRequestInboxAsync(token, cancellationToken);
        var verificationTask = verificationApi.GetMineAsync(token, cancellationToken);
        var profileTask = profileApi.GetMineAsync(token, cancellationToken);
        var tutoringTask = profileApi.GetMyTutorSessionsAsync(token, cancellationToken);
        var tutoringInboxTask = profileApi.GetTutorSessionInboxAsync(token, cancellationToken);
        var collaborationsTask = collaborationApi.GetMineAsync(token, cancellationToken);
        var purchasesTask = marketplaceApi.GetPurchasesAsync(token, cancellationToken);
        var purchaseInboxTask = marketplaceApi.GetPurchaseInboxAsync(token, cancellationToken);
        await Task.WhenAll(saleListingsTask, resourceOffersTask, myRequestsTask, inboxTask, verificationTask, profileTask,
            tutoringTask, tutoringInboxTask, collaborationsTask, purchasesTask, purchaseInboxTask);
        var saleListings = await saleListingsTask;
        var resourceOffers = await resourceOffersTask;
        var myRequests = await myRequestsTask;
        var inbox = await inboxTask;
        var verification = await verificationTask;
        var profile = await profileTask;
        var tutoring = await tutoringTask;
        var tutoringInbox = await tutoringInboxTask;
        var collaborations = await collaborationsTask;
        var purchases = await purchasesTask;
        var purchaseInbox = await purchaseInboxTask;
        var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var ownedCollaborations = collaborations.Value?.Where(item => item.CreatorUserId == currentUserId).ToArray() ?? [];
        var applicationResults = await Task.WhenAll(ownedCollaborations.Select(item => collaborationApi.GetApplicationsAsync(token, item.Id, cancellationToken)));
        var pendingApplications = applicationResults.Where(item => item.Succeeded).Sum(item => item.Value?.Count(application => application.Status == "Pending") ?? 0);
        var latestVerification = verification.Value?.OrderByDescending(item => item.SubmittedAt).FirstOrDefault();
        return View("Student", new StudentDashboardViewModel
        {
            Listings = saleListings.Value ?? [], ResourceOffers = resourceOffers.Value ?? [], Requests = myRequests.Value ?? [], Inbox = inbox.Value ?? [],
            VerificationStatus = latestVerification?.Status, HasVerificationRequest = latestVerification is not null, HasProfile = profile.Value?.Exists == true,
            TutorSessions = tutoring.Value ?? [], TutorInbox = tutoringInbox.Value ?? [], Collaborations = collaborations.Value ?? [],
            PendingCollaborationApplications = pendingApplications, Purchases = purchases.Value ?? [], PurchaseInbox = purchaseInbox.Value ?? [],
            Errors = saleListings.Errors.Concat(resourceOffers.Errors).Concat(myRequests.Errors).Concat(inbox.Errors).Concat(verification.Errors)
                .Concat(profile.Errors).Concat(tutoring.Errors).Concat(tutoringInbox.Errors).Concat(collaborations.Errors).Concat(purchases.Errors).Concat(purchaseInbox.Errors).Distinct().ToArray()
        });
    }

    private bool HasStaffWorkspace() => User.IsInRole(ApplicationRoles.Administrator)
        || new[] { ApplicationPermissions.StudentVerificationReview, ApplicationPermissions.ListingModerate,
            ApplicationPermissions.CampusEventManage, ApplicationPermissions.CommunityReportManage,
            ApplicationPermissions.StaffAccessManage, ApplicationPermissions.ServiceConversationReadAll }.Any(Has);
    private bool Has(string permission) => User.HasClaim(ApplicationPermissions.ClaimType, permission);
    private Task<string?> GetTokenAsync() => HttpContext.GetTokenAsync("access_token");
}
