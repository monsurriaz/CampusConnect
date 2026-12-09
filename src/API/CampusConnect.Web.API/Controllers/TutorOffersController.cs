using System.Security.Claims;
using CampusConnect.Facade.Tutoring;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.Tutoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController, Route("api/tutor-offers"), Authorize(Roles = ApplicationRoles.Student + "," + ApplicationRoles.Administrator)]
public sealed class TutorOffersController(ITutorOfferService offers) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = ApplicationRoles.Student)]
    public async Task<ActionResult<IReadOnlyList<TutorOfferResponse>>> Directory([FromQuery] string? search, CancellationToken ct) =>
        Ok((await offers.GetDirectoryAsync(search, ct)).Select(ToResponse));

    [HttpGet("mine")]
    [Authorize(Roles = ApplicationRoles.Student)]
    public async Task<ActionResult<IReadOnlyList<TutorOfferResponse>>> Mine(CancellationToken ct) =>
        Ok((await offers.GetMineAsync(UserId(), ct)).Select(ToResponse));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TutorOfferResponse>> Get(int id, CancellationToken ct)
    {
        var offer = await offers.GetByIdAsync(id, UserId(), ct);
        return offer is null ? NotFound() : Ok(ToResponse(offer));
    }

    [HttpGet("users/{userId}")]
    public async Task<ActionResult<IReadOnlyList<TutorOfferResponse>>> ForStudent(string userId, CancellationToken ct) =>
        Ok((await offers.GetForStudentAsync(userId, UserId() == userId, ct)).Select(ToResponse));

    [HttpGet("pending")]
    [Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Moderator)]
    public async Task<ActionResult<IReadOnlyList<TutorOfferResponse>>> Pending(CancellationToken ct) =>
        Ok((await offers.GetPendingAsync(ct)).Select(ToResponse));

    [HttpPost]
    [Authorize(Roles = ApplicationRoles.Student)]
    public async Task<ActionResult<TutorOfferResponse>> Create(TutorOfferRequest request, CancellationToken ct)
    {
        var result = await offers.CreateAsync(UserId(), ToInput(request), ct);
        if (!result.Succeeded) return Failure(result);
        return CreatedAtAction(nameof(Mine), ToResponse(result.Item!));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = ApplicationRoles.Student)]
    public async Task<ActionResult<TutorOfferResponse>> Update(int id, TutorOfferRequest request, CancellationToken ct)
    {
        var result = await offers.UpdateAsync(id, UserId(), ToInput(request), ct);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : Failure(result);
    }

    [HttpPatch("{id:int}/active")]
    [Authorize(Roles = ApplicationRoles.Student)]
    public async Task<ActionResult<TutorOfferResponse>> SetActive(int id, TutorOfferActiveRequest request, CancellationToken ct)
    {
        var result = await offers.SetActiveAsync(id, UserId(), request.Active, ct);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : Failure(result);
    }

    [HttpPost("{id:int}/review")]
    [Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Moderator)]
    public async Task<ActionResult<TutorOfferResponse>> Review(int id, TutorOfferReviewRequest request, CancellationToken ct)
    {
        var reviewer = UserId();
        var result = await offers.ReviewAsync(id, reviewer, request.Approve, request.ReviewNotes, ct);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : Failure(result);
    }

    private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;
    private static TutorOfferInput ToInput(TutorOfferRequest x) => new(x.Subject, x.Introduction, x.HourlyRate, x.Availability);
    private static TutorOfferResponse ToResponse(TutorOfferItem x) => new(x.Id, x.UserId, x.TutorName, x.Program, x.Department,
        x.ProfileImageUrl, x.Subject, x.Introduction, x.HourlyRate, x.Availability, x.Status.ToString(), x.IsActive,
        x.ReviewNotes, x.ReviewedAt, x.CreatedAt);
    private ActionResult Failure(TutorOfferResult result) => result.NotFound ? NotFound(new ProblemDetails { Detail = result.Error })
        : result.Forbidden ? StatusCode(403, new ProblemDetails { Detail = result.Error })
        : Conflict(new ProblemDetails { Detail = result.Error });
}
