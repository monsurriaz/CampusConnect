using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.ViewComponents;

public sealed class StudentFeatureAccessViewComponent(StudentVerificationStatusService status) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync() {
        await status.IsApprovedAsync(HttpContext, HttpContext.RequestAborted);
        return Content(string.Empty);
    }
}
