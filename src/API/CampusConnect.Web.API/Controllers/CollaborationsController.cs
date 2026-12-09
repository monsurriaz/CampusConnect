using System.Security.Claims;
using CampusConnect.Entities.Enums;
using CampusConnect.Facade.Collaborations;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.Collaborations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController]
[Route("api/collaborations")]
[Authorize(Roles = ApplicationRoles.Student)]
public sealed class CollaborationsController(ICollaborationService collaborations, ICollaborationChatService chat) : ControllerBase
{
    [Authorize(Policy = ApplicationPermissions.CollaborationView)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CollaborationResponse>>> Browse(
        [FromQuery] string? search, [FromQuery] CollaborationKind? kind, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var items = await collaborations.BrowseAsync(search, kind, userId, cancellationToken);
        return Ok(items.Select(ToResponse).ToArray());
    }

    [Authorize(Policy = ApplicationPermissions.CollaborationView)]
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<CollaborationResponse>>> Mine(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var items = await collaborations.GetMineAsync(userId, cancellationToken);
        return Ok(items.Select(ToResponse).ToArray());
    }

    [Authorize(Policy = ApplicationPermissions.CollaborationView)]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CollaborationResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var item = await collaborations.GetAsync(id, userId, cancellationToken);
        return item is null ? NotFound() : Ok(ToResponse(item));
    }

    [Authorize(Policy = ApplicationPermissions.CollaborationCreate)]
    [HttpPost]
    [ProducesResponseType<CollaborationResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CollaborationResponse>> Create(
        CreateCollaborationRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await collaborations.CreateAsync(userId, new(
            request.Kind, request.Title, request.Topic, request.Description,
            request.RequiredSkills, request.Schedule, request.MaximumMembers), cancellationToken);
        if (!result.Succeeded) return ProblemResult(result);
        return CreatedAtAction(nameof(Get), new { id = result.Item!.Id }, ToResponse(result.Item));
    }

    [Authorize(Policy = ApplicationPermissions.CollaborationManage)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<CollaborationResponse>> Update(
        int id, CreateCollaborationRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await collaborations.UpdateAsync(id, userId, new(
            request.Kind, request.Title, request.Topic, request.Description,
            request.RequiredSkills, request.Schedule, request.MaximumMembers), cancellationToken);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : ProblemResult(result);
    }

    [Authorize(Policy = ApplicationPermissions.CollaborationApply)]
    [HttpPost("{id:int}/applications")]
    public async Task<ActionResult<CollaborationResponse>> Apply(
        int id, ApplyToCollaborationRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await collaborations.ApplyAsync(id, userId, request.Message, cancellationToken);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : ProblemResult(result);
    }

    [Authorize(Policy = ApplicationPermissions.CollaborationManage)]
    [HttpGet("{id:int}/applications")]
    public async Task<ActionResult<IReadOnlyList<CollaborationApplicationResponse>>> Applications(
        int id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await collaborations.GetApplicationsAsync(id, userId, cancellationToken);
        if (result.NotFound) return NotFound(new ProblemDetails { Detail = result.Error });
        if (result.Forbidden) return Forbid();
        return Ok(result.Applications.Select(ToResponse).ToArray());
    }

    [Authorize(Policy = ApplicationPermissions.CollaborationManage)]
    [HttpPost("applications/{applicationId:int}/decision")]
    public async Task<ActionResult<CollaborationResponse>> Decide(
        int applicationId, DecideCollaborationApplicationRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await collaborations.DecideAsync(
            applicationId, userId, request.Accept, request.DecisionNote, cancellationToken);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : ProblemResult(result);
    }

    [Authorize(Policy = ApplicationPermissions.CollaborationManage)]
    [HttpPost("{id:int}/close")]
    public async Task<ActionResult<CollaborationResponse>> Close(int id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await collaborations.CloseAsync(id, userId, cancellationToken);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : ProblemResult(result);
    }

    [Authorize(Policy = ApplicationPermissions.CollaborationView)]
    [HttpGet("{id:int}/messages")]
    public async Task<ActionResult<IReadOnlyList<CollaborationChatMessage>>> Messages(int id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await chat.GetMessagesAsync(id, userId, cancellationToken);
        if (result.NotFound) return NotFound(new ProblemDetails { Detail = result.Error });
        if (result.Forbidden) return Forbid();
        return Ok(result.Messages);
    }

    [Authorize(Policy = ApplicationPermissions.CollaborationView)]
    [HttpPost("{id:int}/messages")]
    public async Task<ActionResult<CollaborationChatMessage>> SendMessage(int id, SendCollaborationMessageRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await chat.SendAsync(id, userId, request.Body, cancellationToken);
        if (!result.Succeeded) return result.NotFound ? NotFound(new ProblemDetails { Detail = result.Error })
            : result.Forbidden ? Forbid() : Conflict(new ProblemDetails { Detail = result.Error });
        return Ok(result.Message);
    }

    private string? GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private static CollaborationResponse ToResponse(CollaborationItem item) => new(
        item.Id, item.CreatorUserId, item.CreatorName, item.Kind.ToString(), item.Title,
        item.Topic, item.Description, item.RequiredSkills, item.Schedule,
        item.MaximumMembers, item.MemberCount, item.Status.ToString(),
        item.MyApplicationStatus?.ToString(), item.CreatedAt);

    private static CollaborationApplicationResponse ToResponse(CollaborationApplicationItem item) => new(
        item.Id, item.OpportunityId, item.ApplicantUserId, item.ApplicantName,
        item.Message, item.Status.ToString(), item.DecisionNote,
        item.AppliedAt, item.RespondedAt);

    private ActionResult ProblemResult(CollaborationOperationResult result)
    {
        if (result.NotFound) return NotFound(new ProblemDetails { Detail = result.Error });
        if (result.Forbidden) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Detail = result.Error });
        return Conflict(new ProblemDetails { Detail = result.Error });
    }
}

public sealed record SendCollaborationMessageRequest(string Body);
