using System.Security.Claims;
using CampusConnect.Facade.StudentProfiles;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.StudentProfiles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController]
[Route("api/profiles")]
[Authorize(Roles = ApplicationRoles.Student + "," + ApplicationRoles.Administrator)]
public sealed class StudentProfilesController(IStudentProfileService profiles) : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<StudentProfileLookupResponse>> Mine(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        return Ok(ToLookup(profile));
    }

    [Authorize(Roles = ApplicationRoles.Student + "," + ApplicationRoles.Administrator)]
    [HttpPut("me")]
    public async Task<ActionResult<StudentProfileResponse>> SaveMine(
        SaveStudentProfileRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (request.ProfileImageUrl is not null
            && !request.ProfileImageUrl.StartsWith($"/uploads/profiles/{userId}/", StringComparison.Ordinal))
            return BadRequest(new ProblemDetails { Detail = "A profile photo must belong to the signed-in account." });
        if (!await profiles.IsUsernameAvailableAsync(userId, request.Username, cancellationToken))
            return Conflict(new ProblemDetails { Detail = "That username is already in use. Choose another one." });
        var saved = await profiles.SaveAsync(userId, new(
            request.FirstName, request.LastName, request.Username, request.Department, request.Program,
            request.AcademicBatch, request.Bio, request.ProfileImageUrl,
            request.OffersTutoring, request.TutoringSubjects, request.TutoringIntroduction,
            request.TutoringHourlyRate, request.TutoringAvailability), cancellationToken);
        return Ok(ToResponse(saved));
    }

    [AllowAnonymous]
    [HttpGet("tutors")]
    public async Task<ActionResult<IReadOnlyList<StudentProfileResponse>>> Tutors(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var results = await profiles.SearchTutorsAsync(search, cancellationToken);
        return Ok(results.Select(ToResponse).ToArray());
    }

    [Authorize(Policy = ApplicationPermissions.ListingModerate)]
    [HttpGet("tutors/pending")]
    public async Task<ActionResult<IReadOnlyList<StudentProfileResponse>>> PendingTutors(
        CancellationToken cancellationToken)
    {
        var results = await profiles.GetPendingTutorsAsync(cancellationToken);
        return Ok(results.Select(ToResponse).ToArray());
    }

    [Authorize(Policy = ApplicationPermissions.ListingModerate)]
    [HttpPost("tutors/{userId}/review")]
    public async Task<ActionResult<StudentProfileResponse>> ReviewTutorOffer(
        string userId,
        ReviewTutorOfferRequest request,
        CancellationToken cancellationToken)
    {
        var reviewerUserId = GetUserId();
        if (reviewerUserId is null) return Unauthorized();
        var result = await profiles.ReviewTutorOfferAsync(
            userId, reviewerUserId, request.Approve, request.ReviewNotes, cancellationToken);
        if (result.NotFound) return NotFound(new ProblemDetails { Detail = result.Error });
        if (!result.Succeeded)
            return Conflict(new ProblemDetails { Detail = result.Error ?? "The tutor offer could not be reviewed." });
        return Ok(ToResponse(result.Profile!));
    }

    [AllowAnonymous]
    [HttpGet("{userId}")]
    public async Task<ActionResult<StudentProfileLookupResponse>> GetPublic(
        string userId,
        CancellationToken cancellationToken)
    {
        var profile = await profiles.GetPublicByUserIdAsync(userId, cancellationToken);
        return Ok(ToLookup(profile));
    }

    private string? GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private static StudentProfileResponse ToResponse(StudentProfileItem item) => new(
        item.UserId, item.Username, item.FirstName, item.LastName, item.Department, item.Program,
        item.AcademicBatch, item.Bio, item.ProfileImageUrl, item.UpdatedAt,
        item.OffersTutoring, item.TutoringSubjects, item.TutoringIntroduction,
        item.TutoringHourlyRate, item.TutoringAvailability,
        item.TutorOfferStatus.ToString(), item.TutorReviewNotes, item.TutorReviewedAt);

    private static StudentProfileLookupResponse ToLookup(StudentProfileItem? item)
    {
        var isComplete = item is not null
            && !string.IsNullOrWhiteSpace(item.FirstName)
            && !string.IsNullOrWhiteSpace(item.LastName);
        return new(isComplete, isComplete ? ToResponse(item!) : null);
    }
}
