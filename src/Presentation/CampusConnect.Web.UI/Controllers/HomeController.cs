using System.Diagnostics;
using CampusConnect.Framework.Constants;
using Microsoft.AspNetCore.Mvc;
using CampusConnect.Web.UI.Models;

namespace CampusConnect.Web.UI.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true && HasStaffWorkspace())
            return RedirectToRoute("StaffDashboardIndex");
        return View();
    }

    private bool HasStaffWorkspace() => User.IsInRole(ApplicationRoles.Administrator)
        || new[] { ApplicationPermissions.StudentVerificationReview, ApplicationPermissions.ListingModerate,
            ApplicationPermissions.CampusEventManage, ApplicationPermissions.CommunityReportManage,
            ApplicationPermissions.StaffAccessManage, ApplicationPermissions.ServiceConversationReadAll }
            .Any(permission => User.HasClaim(ApplicationPermissions.ClaimType, permission));

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
