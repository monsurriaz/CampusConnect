using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.ViewComponents;

public sealed class TutorOfferNavigationViewComponent(StudentProfileApiClient profiles) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (!string.IsNullOrWhiteSpace(token))
        {
            try
            {
                var result = await profiles.GetMyTutorOffersAsync(token, HttpContext.RequestAborted);
                HttpContext.Items["HasTutorOffers"] = result.Succeeded && result.Value?.Count > 0;
            }
            catch (TaskCanceledException) when (!HttpContext.RequestAborted.IsCancellationRequested)
            {
                HttpContext.Items["HasTutorOffers"] = false;
            }
        }
        return Content(string.Empty);
    }
}
