using System.Security.Claims;
using CampusConnect.Facade.Messaging;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController, Route("api/messages"), Authorize(Roles = ApplicationRoles.Student)]
public sealed class MessagesController(IMessagingService messaging) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ConversationResponse>>> List(CancellationToken ct) =>
        Ok((await messaging.GetConversationsAsync(UserId(), ct))
            .Where(item => item.ContextType is not ("tutoring" or "purchase"))
            .Select(ToResponse));

    [HttpGet("unread-count")]
    public async Task<ActionResult<UnreadMessageCountResponse>> UnreadCount(CancellationToken ct) =>
        Ok(new UnreadMessageCountResponse(await messaging.GetUnreadCountAsync(UserId(), ct)));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ConversationDetailsResponse>> Get(int id, CancellationToken ct)
    {
        var result = await messaging.GetConversationAsync(id, UserId(), ct);
        return result is null ? NotFound() : Ok(new ConversationDetailsResponse(ToResponse(result.Conversation), result.Messages.Select(ToResponse).ToArray()));
    }

    [HttpPost("start")]
    public async Task<ActionResult<ConversationResponse>> Start(StartConversationRequest request, CancellationToken ct)
    {
        var result = await messaging.StartConversationAsync(UserId(), request.RecipientUserId, request.Body,
            request.ContextType, request.ContextId, ct);
        if (!result.Succeeded) return Failure(result);
        return Ok(ToResponse(result.Item!));
    }

    [HttpPost("service-conversations")]
    public async Task<ActionResult<ConversationResponse>> OpenServiceConversation(OpenServiceConversationRequest request, CancellationToken ct)
    {
        var result = await messaging.GetOrCreateServiceConversationAsync(UserId(), new(request.ContextType, request.ContextId), ct);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : Failure(result);
    }

    [HttpPost("{id:int}/send")]
    public async Task<ActionResult<ConversationResponse>> Send(int id, SendMessageRequest request, CancellationToken ct)
    {
        var result = await messaging.SendAsync(id, UserId(), request.Body, ct);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : Failure(result);
    }

    [HttpPost("{id:int}/read")]
    public async Task<ActionResult<MessageReadResponse>> MarkRead(int id, CancellationToken ct) =>
        await messaging.MarkReadAsync(id, UserId(), ct) ? Ok(new MessageReadResponse(true)) : NotFound();

    private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;
    private static ConversationResponse ToResponse(ConversationSummary item) => new(item.Id, item.OtherUserId, item.OtherUserName,
        item.OtherProfileImageUrl, item.LastMessage, item.LastMessageAt, item.UnreadCount, item.ContextType, item.ContextId, item.ContextLabel, item.IsOpen);
    private static MessageResponse ToResponse(DirectMessageItem item) => new(item.Id, item.SenderUserId, item.SenderName,
        item.Body, item.SentAt, item.ReadAt);
    private ActionResult Failure(MessagingResult result) => result.Forbidden ? Forbid()
        : result.NotFound ? NotFound(new ProblemDetails { Detail = result.Error })
        : BadRequest(new ProblemDetails { Detail = result.Error });
}
