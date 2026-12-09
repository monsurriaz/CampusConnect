using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CampusConnect.Web.UI.Filters;

public sealed class VerifiedStudentFeatureFilter(StudentVerificationStatusService status) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!context.HttpContext.User.IsInRole(ApplicationRoles.Student)
            || context.HttpContext.User.IsInRole(ApplicationRoles.Administrator)
            || context.HttpContext.User.IsInRole(ApplicationRoles.Moderator)
            || context.HttpContext.User.IsInRole(ApplicationRoles.SupportAdmin)
            || context.HttpContext.User.IsInRole(ApplicationRoles.Volunteer) ||
            await status.IsApprovedAsync(context.HttpContext, context.HttpContext.RequestAborted))
        {
            await next();
            return;
        }

        var currentUrl = context.HttpContext.Request.Path + context.HttpContext.Request.QueryString;
        context.Result = new RedirectToRouteResult("StudentVerificationIndex", new
        {
            featureRequired = true,
            returnUrl = currentUrl.ToString()
        });
    }
}
