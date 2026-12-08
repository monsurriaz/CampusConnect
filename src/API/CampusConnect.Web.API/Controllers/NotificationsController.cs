using System.Security.Claims;
using CampusConnect.Facade.Notifications;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController, Route("api/notifications"), Authorize(Roles = ApplicationRoles.Student + "," + ApplicationRoles.Administrator)]
public sealed class NotificationsController(IUserNotificationService notifications) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationResponse>>> List(CancellationToken ct) =>
        Ok((await notifications.GetMineAsync(UserId(), ct)).Select(ToResponse));

    [HttpGet("unread-count")]
    public async Task<ActionResult<UnreadNotificationCountResponse>> UnreadCount(CancellationToken ct) =>
        Ok(new UnreadNotificationCountResponse(await notifications.GetUnreadCountAsync(UserId(), ct)));

    [HttpPost("read-all")]
    public async Task<ActionResult<NotificationReadResponse>> MarkAllRead(CancellationToken ct)
    {
        await notifications.MarkAllReadAsync(UserId(), ct);
        return Ok(new NotificationReadResponse(true));
    }

    [HttpPost("{id:int}/read")]
    public async Task<ActionResult<NotificationReadResponse>> MarkRead(int id, CancellationToken ct) =>
        await notifications.MarkReadAsync(id, UserId(), ct) ? Ok(new NotificationReadResponse(true)) : NotFound();

    private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;
    private static NotificationResponse ToResponse(UserNotificationItem item) =>
        new(item.Id, item.Type, item.Title, item.Body, item.TargetUrl, item.CreatedAt, item.ReadAt);
}
