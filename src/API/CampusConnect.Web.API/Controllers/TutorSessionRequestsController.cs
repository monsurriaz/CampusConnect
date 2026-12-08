using System.Security.Claims;
using CampusConnect.Facade.Tutoring;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.Tutoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController]
[Route("api/tutoring-requests")]
[Authorize]
public sealed class TutorSessionRequestsController(ITutorSessionService sessions) : ControllerBase
{
    [Authorize(Policy = ApplicationPermissions.TutoringRequest)]
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<TutorSessionRequestResponse>>> Mine(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var items = await sessions.GetMineAsync(userId, cancellationToken);
        return Ok(items.Select(ToResponse).ToArray());
    }

    [Authorize(Policy = ApplicationPermissions.TutoringManageRequests)]
    [HttpGet("inbox")]
    public async Task<ActionResult<IReadOnlyList<TutorSessionRequestResponse>>> Inbox(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var items = await sessions.GetInboxAsync(userId, cancellationToken);
        return Ok(items.Select(ToResponse).ToArray());
    }

    [Authorize(Policy = ApplicationPermissions.TutoringRequest)]
    [HttpGet("offers/{tutorOfferId:int}/unavailable-slots")]
    public async Task<ActionResult<IReadOnlyList<DateTimeOffset>>> UnavailableSlots(int tutorOfferId, CancellationToken cancellationToken) =>
        Ok(await sessions.GetUnavailableSlotsAsync(tutorOfferId, cancellationToken));

    [Authorize(Policy = ApplicationPermissions.TutoringRequest)]
    [HttpPost("offers/{tutorOfferId:int}")]
    [ProducesResponseType<TutorSessionRequestResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TutorSessionRequestResponse>> Create(
        int tutorOfferId, CreateTutorSessionRequest request, CancellationToken cancellationToken)
    {
        var studentUserId = GetUserId();
        if (studentUserId is null) return Unauthorized();
        var result = await sessions.CreateAsync(tutorOfferId, studentUserId,
            new(request.Subject, request.RequestedFor, request.Message), cancellationToken);
        if (!result.Succeeded) return ProblemResult(result);
        return Created("/api/tutoring-requests/mine", ToResponse(result.Item!));
    }

    [Authorize(Policy = ApplicationPermissions.TutoringManageRequests)]
    [HttpPost("{requestId:int}/respond")]
    public async Task<ActionResult<TutorSessionRequestResponse>> Respond(
        int requestId, RespondTutorSessionRequest request, CancellationToken cancellationToken)
    {
        var tutorUserId = GetUserId();
        if (tutorUserId is null) return Unauthorized();
        var result = await sessions.RespondAsync(requestId, tutorUserId,
            request.Accept, request.DecisionNote, cancellationToken);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : ProblemResult(result);
    }

    [Authorize(Policy = ApplicationPermissions.TutoringManageRequests)]
    [HttpPost("{requestId:int}/complete")]
    public async Task<ActionResult<TutorSessionRequestResponse>> Complete(
        int requestId, CancellationToken cancellationToken)
    {
        var tutorUserId = GetUserId();
        if (tutorUserId is null) return Unauthorized();
        var result = await sessions.CompleteAsync(requestId, tutorUserId, cancellationToken);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : ProblemResult(result);
    }

    private string? GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private static TutorSessionRequestResponse ToResponse(TutorSessionRequestItem item) => new(
        item.Id, item.TutorOfferId, item.TutorUserId, item.TutorName, item.StudentUserId, item.StudentName,
        item.Subject, item.RequestedFor, item.Message, item.Status.ToString(),
        item.DecisionNote, item.RequestedAt, item.RespondedAt);

    private ActionResult ProblemResult(TutorSessionOperationResult result)
    {
        if (result.NotFound) return NotFound(new ProblemDetails { Detail = result.Error });
        if (result.Forbidden) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Detail = result.Error });
        return Conflict(new ProblemDetails { Detail = result.Error });
    }
}
