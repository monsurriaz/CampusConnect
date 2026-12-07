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

    [Authorize(Roles = ApplicationRoles.Student)]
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
        var saved = await profiles.SaveAsync(userId, new(
            request.FirstName, request.LastName, request.Department, request.Program,
            request.AcademicBatch, request.Bio, request.ProfileImageUrl), cancellationToken);
        return Ok(ToResponse(saved));
    }

    [HttpGet("{userId}")]
    public async Task<ActionResult<StudentProfileLookupResponse>> GetPublic(
        string userId,
        CancellationToken cancellationToken)
    {
        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        return Ok(ToLookup(profile));
    }

    private string? GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private static StudentProfileResponse ToResponse(StudentProfileItem item) => new(
        item.UserId, item.FirstName, item.LastName, item.Department, item.Program,
        item.AcademicBatch, item.Bio, item.ProfileImageUrl, item.UpdatedAt);

    private static StudentProfileLookupResponse ToLookup(StudentProfileItem? item)
    {
        var isComplete = item is not null
            && !string.IsNullOrWhiteSpace(item.FirstName)
            && !string.IsNullOrWhiteSpace(item.LastName);
        return new(isComplete, isComplete ? ToResponse(item!) : null);
    }
}
