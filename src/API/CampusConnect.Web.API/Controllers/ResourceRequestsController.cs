using System.Security.Claims;
using CampusConnect.Facade.Resources;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController]
[Route("api/resource-requests")]
[Authorize]
public sealed class ResourceRequestsController(IResourceRequestService requests) : ControllerBase
{
    [Authorize(Policy = ApplicationPermissions.ResourceRequest)]
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<ResourceRequestResponse>>> Mine(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var items = await requests.GetMineAsync(userId, cancellationToken);
        return Ok(items.Select(ToResponse).ToArray());
    }

    [Authorize(Policy = ApplicationPermissions.ResourceManageRequests)]
    [HttpGet("inbox")]
    public async Task<ActionResult<IReadOnlyList<ResourceRequestResponse>>> Inbox(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var items = await requests.GetInboxAsync(userId, cancellationToken);
        return Ok(items.Select(ToResponse).ToArray());
    }

    [Authorize(Policy = ApplicationPermissions.ResourceRequest)]
    [HttpPost]
    [ProducesResponseType<ResourceRequestResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ResourceRequestResponse>> Create(
        CreateResourceRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await requests.CreateAsync(
            request.ListingId,
            userId,
            new(request.Kind, request.StartDate, request.EndDate, request.PaymentMethod,
                request.PaymentTransactionId, request.Message),
            cancellationToken);
        if (!result.Succeeded) return ProblemResult(result);
        return Created("/api/resource-requests/mine", ToResponse(result.Item!));
    }

    [Authorize(Policy = ApplicationPermissions.ResourceManageRequests)]
    [HttpPost("{requestId:int}/respond")]
    public async Task<ActionResult<ResourceRequestResponse>> Respond(
        int requestId,
        RespondResourceRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await requests.RespondAsync(
            requestId, userId, request.Accept, request.DecisionNote, cancellationToken);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : ProblemResult(result);
    }

    [Authorize(Policy = ApplicationPermissions.ResourceManageRequests)]
    [HttpPost("{requestId:int}/complete")]
    public async Task<ActionResult<ResourceRequestResponse>> Complete(
        int requestId,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await requests.CompleteAsync(requestId, userId, cancellationToken);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : ProblemResult(result);
    }

    private string? GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private static ResourceRequestResponse ToResponse(ResourceRequestItem item) => new(
        item.Id, item.ListingId, item.ListingTitle, item.ListingMode, item.OwnerUserId, item.OwnerEmail,
        item.RequesterUserId, item.RequesterEmail, item.Kind, item.StartDate, item.EndDate,
        item.DailyRate, item.TotalAmount, item.PaymentMethod, item.PaymentTransactionId,
        item.Message, item.Status, item.DecisionNote, item.RequestedAt, item.RespondedAt);

    private ActionResult ProblemResult(ResourceRequestOperationResult result)
    {
        if (result.NotFound) return NotFound(new ProblemDetails { Detail = result.Error });
        if (result.Forbidden) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Detail = result.Error });
        return Conflict(new ProblemDetails { Detail = result.Error });
    }
}
