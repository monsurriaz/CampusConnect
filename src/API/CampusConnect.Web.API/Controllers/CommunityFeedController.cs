using System.Security.Claims;
using CampusConnect.Entities.Enums;
using CampusConnect.Facade.CommunityFeed;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.CommunityFeed;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController, Route("api/community-feed"), Authorize(Roles = ApplicationRoles.Student)]
public sealed class CommunityFeedController(ICommunityFeedService feed) : ControllerBase
{
    [AllowAnonymous, HttpGet]
    public async Task<ActionResult<IReadOnlyList<CommunityPostResponse>>> Browse([FromQuery] CommunityPostKind? kind, [FromQuery] CommunityFeedSortMode sort = CommunityFeedSortMode.Latest, [FromQuery] string? search = null, CancellationToken ct = default) =>
        Ok((await feed.BrowseAsync(kind, sort, User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), ct)).Where(x => string.IsNullOrWhiteSpace(search)
            || x.Title.Contains(search, StringComparison.OrdinalIgnoreCase)
            || x.Body.Contains(search, StringComparison.OrdinalIgnoreCase)
            || (x.Location?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)).Select(ToResponse));

    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<CommunityPostResponse>>> Mine(CancellationToken ct) =>
        Ok((await feed.GetMineAsync(UserId(), ct)).Select(ToResponse));

    [AllowAnonymous, HttpGet("posts/{id:int}")]
    public async Task<ActionResult<CommunityPostDetailsResponse>> Get(int id, CancellationToken ct)
    {
        var viewerId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var result = await feed.GetAsync(id, viewerId, ct);
        return result is null ? NotFound() : Ok(new CommunityPostDetailsResponse(ToResponse(result.Post), result.Replies.Select(ToResponse).ToArray()));
    }

    [HttpPost("posts")]
    public async Task<ActionResult<CommunityPostResponse>> Create(CreateCommunityPostRequest request, CancellationToken ct)
    {
        var result = await feed.CreateAsync(UserId(), new(request.Kind, request.Title, request.Body, request.Location, request.StartsAt, request.EndsAt, request.ImageUrl, request.Visibility), ct);
        if (!result.Succeeded) return Failure(result);
        return Created($"/api/community-feed/posts/{result.Item!.Id}", ToResponse(result.Item));
    }

    [HttpPost("posts/{id:int}/replies")]
    public async Task<ActionResult<CommunityReplyResponse>> Reply(int id, CreateCommunityReplyRequest request, CancellationToken ct)
    {
        var result = await feed.ReplyAsync(id, UserId(), request.Body, ct);
        if (!result.Succeeded) return Failure(result);
        return Ok(ToResponse(result.Item!));
    }

    [HttpPost("posts/{id:int}/resolve")]
    public async Task<ActionResult<CommunityPostResponse>> Resolve(int id, CancellationToken ct)
    {
        var result = await feed.ResolveAsync(id, UserId(), ct);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : Failure(result);
    }

    [HttpPost("posts/{id:int}/report")]
    public async Task<ActionResult<CommunityReportResponse>> Report(int id, CreateCommunityReportRequest request,
        [FromServices] ICommunityReportService reports, CancellationToken ct)
    {
        if (await feed.GetAsync(id, UserId(), ct) is null) return NotFound();
        var result = await reports.SubmitAsync(id, UserId(), request.Reason, ct);
        if (!result.Succeeded) return result.Forbidden ? Forbid() : result.NotFound
            ? NotFound(new ProblemDetails { Detail = result.Error }) : Conflict(new ProblemDetails { Detail = result.Error });
        return Ok(ToResponse(result.Item!));
    }

    [HttpPost("posts/{id:int}/appeal")]
    public async Task<ActionResult<CommunityReportResponse>> Appeal(int id, CreateCommunityReportRequest request,
        [FromServices] ICommunityReportService reports, CancellationToken ct)
    {
        var result = await reports.AppealAsync(id, UserId(), request.Reason, ct);
        if (!result.Succeeded) return result.Forbidden ? Forbid() : result.NotFound
            ? NotFound(new ProblemDetails { Detail = result.Error }) : Conflict(new ProblemDetails { Detail = result.Error });
        return Ok(ToResponse(result.Item!));
    }

    private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;
    private static CommunityPostResponse ToResponse(CommunityPostItem x) => new(x.Id, x.AuthorUserId, x.AuthorName, x.Kind, x.Title, x.Body, x.Location, x.StartsAt, x.EndsAt, x.ImageUrl, x.Status, x.ReplyCount, x.CreatedAt, x.Visibility);
    private static CommunityReplyResponse ToResponse(CommunityReplyItem x) => new(x.Id, x.PostId, x.AuthorUserId, x.AuthorName, x.Body, x.CreatedAt);
    private static CommunityReportResponse ToResponse(CommunityReportItem x) => new(x.Id, x.PostId, x.PostTitle, x.PostBody, x.PostAuthorName, x.ReporterName, x.Reason, x.Status, x.CreatedAt, x.ReviewNote, x.AppealNote);
    private ActionResult Failure(CommunityOperationResult x) => x.NotFound ? NotFound(new ProblemDetails { Detail = x.Error }) : x.Forbidden ? Forbid() : Conflict(new ProblemDetails { Detail = x.Error });
    private ActionResult Failure(CommunityReplyResult x) => x.NotFound ? NotFound(new ProblemDetails { Detail = x.Error }) : x.Forbidden ? Forbid() : Conflict(new ProblemDetails { Detail = x.Error });
}
