using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.StudentProfiles;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.ViewComponents;

public sealed class CurrentProfileAvatarViewComponent(StudentProfileApiClient profiles) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (HttpContext.Items["CurrentProfileAvatar"] is not CurrentProfileAvatarViewModel model)
        {
            var name = HttpContext.User.Identity?.Name ?? "User";
            string? image = null;
            var initialSource = name;
            if (HttpContext.User.Identity?.IsAuthenticated == true)
            {
                var token = await HttpContext.GetTokenAsync("access_token");
                if (!string.IsNullOrWhiteSpace(token))
                {
                    try
                    {
                        var result = await profiles.GetMineAsync(token, HttpContext.RequestAborted);
                        image = result.Value?.Profile?.ProfileImageUrl;
                        if (!string.IsNullOrWhiteSpace(result.Value?.Profile?.FirstName)) initialSource = result.Value.Profile.FirstName;
                    }
                    catch (TaskCanceledException) when (!HttpContext.RequestAborted.IsCancellationRequested) { }
                }
            }
            model = new(string.IsNullOrWhiteSpace(initialSource) ? "U" : initialSource[..1].ToUpperInvariant(), image);
            HttpContext.Items["CurrentProfileAvatar"] = model;
        }
        return View(model);
    }
}
