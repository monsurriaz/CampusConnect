using System.Security.Claims;
using CampusConnect.Facade.Reviews;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.Reviews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController, Route("api/reviews"), Authorize(Roles = ApplicationRoles.Student)]
public sealed class ReviewsController(IStudentReviewService reviews) : ControllerBase
{
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<StudentReviewResponse>>> Mine(CancellationToken ct) =>
        Ok((await reviews.GetMineAsync(UserId(), ct)).Select(ToResponse));

    [HttpGet("users/{userId}")]
    public async Task<ActionResult<IReadOnlyList<StudentReviewResponse>>> ForUser(string userId, CancellationToken ct) =>
        Ok((await reviews.GetForUserAsync(userId, ct)).Select(ToResponse));

    [HttpPost("marketplace/{purchaseId:int}")]
    public async Task<ActionResult<StudentReviewResponse>> Marketplace(int purchaseId, CreateReviewRequest request, CancellationToken ct)
    {
        var result = await reviews.CreateForPurchaseAsync(purchaseId, UserId(), new(request.Rating, request.Comment), ct);
        return result.Succeeded ? Created($"/api/reviews/users/{result.Item!.ReviewedUserId}", ToResponse(result.Item!)) : Failure(result);
    }

    [HttpPost("tutoring/{sessionId:int}")]
    public async Task<ActionResult<StudentReviewResponse>> Tutoring(int sessionId, CreateReviewRequest request, CancellationToken ct)
    {
        var result = await reviews.CreateForTutorSessionAsync(sessionId, UserId(), new(request.Rating, request.Comment), ct);
        return result.Succeeded ? Created($"/api/reviews/users/{result.Item!.ReviewedUserId}", ToResponse(result.Item!)) : Failure(result);
    }

    private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;
    private static StudentReviewResponse ToResponse(StudentReviewItem x) => new(x.Id, x.Kind, x.ContextId, x.ReviewerUserId,
        x.ReviewerName, x.ReviewedUserId, x.ReviewedUserName, x.Rating, x.Comment, x.CreatedAt);
    private ActionResult Failure(ReviewOperationResult x) => x.Forbidden ? Forbid()
        : x.NotFound ? NotFound(new ProblemDetails { Detail = x.Error })
        : Conflict(new ProblemDetails { Detail = x.Error });
}
