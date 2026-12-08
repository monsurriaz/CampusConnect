using CampusConnect.Web.UI.Models.Dashboard;
using CampusConnect.Web.UI.Services;
using CampusConnect.Framework.Constants;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.ViewComponents;

public sealed class WorkspaceIndicatorsViewComponent(MessagingApiClient messages, NotificationsApiClient notifications) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(string location = "topbar")
    {
        if (HttpContext.Items["WorkspaceIndicators"] is not WorkspaceIndicatorsViewModel model)
        {
            var isAdministrator = HttpContext.User.IsInRole(ApplicationRoles.Administrator);
            var token = await HttpContext.GetTokenAsync("access_token");
            if (string.IsNullOrWhiteSpace(token)) model = new WorkspaceIndicatorsViewModel(0, 0, isAdministrator);
            else
            {
                try
                {
                    var notificationTask = notifications.UnreadCountAsync(token, HttpContext.RequestAborted);
                    if (isAdministrator)
                    {
                        await notificationTask;
                        model = new WorkspaceIndicatorsViewModel(0, notificationTask.Result.Value?.Count ?? 0, true);
                    }
                    else
                    {
                        var messageTask = messages.UnreadCountAsync(token, HttpContext.RequestAborted);
                        await Task.WhenAll(messageTask, notificationTask);
                        model = new WorkspaceIndicatorsViewModel(messageTask.Result.Value?.Count ?? 0,
                            notificationTask.Result.Value?.Count ?? 0);
                    }
                }
                catch (TaskCanceledException) when (!HttpContext.RequestAborted.IsCancellationRequested)
                {
                    model = new WorkspaceIndicatorsViewModel(0, 0, isAdministrator);
                }
            }
            HttpContext.Items["WorkspaceIndicators"] = model;
        }
        return View(location, model);
    }
}
