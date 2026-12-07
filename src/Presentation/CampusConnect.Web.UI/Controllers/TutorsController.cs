using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.StudentProfiles;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student)]
[Route("tutors")]
public sealed class TutorsController(StudentProfileApiClient apiClient) : Controller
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
}
