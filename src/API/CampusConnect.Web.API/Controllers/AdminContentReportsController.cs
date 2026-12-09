using System.Security.Claims;
using CampusConnect.Facade.CommunityFeed;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.CommunityFeed;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController, Route("api/admin/reports"), Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Moderator)]
public sealed class AdminContentReportsController(ICommunityReportService reports) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CommunityReportResponse>>> List([FromQuery] string? status, CancellationToken ct) =>
        Ok((await reports.ListAsync(status, ct)).Select(ToResponse));

    [HttpPost("{id:int}/review")]
    public async Task<ActionResult<CommunityReportResponse>> Review(int id, ReviewCommunityReportRequest request, CancellationToken ct)
    {
        var result = await reports.ReviewAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", request.HidePost, request.Note, ct);
        if (!result.Succeeded) return result.NotFound ? NotFound(new ProblemDetails { Detail = result.Error })
            : Conflict(new ProblemDetails { Detail = result.Error });
        return Ok(ToResponse(result.Item!));
    }

    private static CommunityReportResponse ToResponse(CommunityReportItem x) =>
        new(x.Id, x.PostId, x.PostTitle, x.PostBody, x.PostAuthorName, x.ReporterName, x.Reason, x.Status, x.CreatedAt, x.ReviewNote, x.AppealNote);
}
