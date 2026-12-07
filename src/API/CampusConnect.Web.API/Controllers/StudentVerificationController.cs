using System.Security.Claims;
using CampusConnect.Facade.StudentVerification;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.StudentVerification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController]
[Route("api/student-verifications")]
public sealed class StudentVerificationController(
    IStudentVerificationService verificationService) : ControllerBase
{
    [Authorize(Policy = ApplicationPermissions.StudentVerificationViewOwn)]
    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<StudentVerificationResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentVerificationResponse>>> GetMine(
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var items = await verificationService.GetMineAsync(userId, cancellationToken);
        return Ok(items.Select(ToResponse).ToArray());
    }

    [Authorize(Policy = ApplicationPermissions.StudentVerificationSubmit)]
    [HttpPost]
    [ProducesResponseType<StudentVerificationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StudentVerificationResponse>> Submit(
        SubmitStudentVerificationRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await verificationService.SubmitAsync(
            userId,
            request.StudentIdNumber,
            request.UniversityEmail,
            cancellationToken);

        if (!result.Succeeded)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "A verification request could not be submitted.",
                Detail = result.Error
            });
        }

        return Ok(ToResponse(result.Item!));
    }

    [Authorize(Policy = ApplicationPermissions.StudentVerificationReview)]
    [HttpGet("pending")]
    [ProducesResponseType<IReadOnlyList<PendingStudentVerificationResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PendingStudentVerificationResponse>>> GetPending(
        CancellationToken cancellationToken)
    {
        var items = await verificationService.GetPendingAsync(cancellationToken);
        return Ok(items.Select(item => new PendingStudentVerificationResponse(
            item.Id,
            item.UserId,
            item.Email,
            item.StudentIdNumber,
            item.UniversityEmail,
            item.SubmittedAt)).ToArray());
    }

    [Authorize(Policy = ApplicationPermissions.StudentVerificationReview)]
    [HttpPost("{verificationId:int}/review")]
    [ProducesResponseType<StudentVerificationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StudentVerificationResponse>> Review(
        int verificationId,
        ReviewStudentVerificationRequest request,
        CancellationToken cancellationToken)
    {
        var reviewerUserId = GetUserId();
        if (reviewerUserId is null)
        {
            return Unauthorized();
        }

        var result = await verificationService.ReviewAsync(
            verificationId,
            reviewerUserId,
            request.Approve,
            request.ReviewNotes,
            cancellationToken);

        if (!result.Succeeded)
        {
            var status = result.NotFound
                ? StatusCodes.Status404NotFound
                : StatusCodes.Status409Conflict;
            return Problem(
                statusCode: status,
                title: "The verification request could not be reviewed.",
                detail: result.Error);
        }

        return Ok(ToResponse(result.Item!));
    }

    private string? GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private static StudentVerificationResponse ToResponse(StudentVerificationItem item) =>
        new(
            item.Id,
            item.StudentIdNumber,
            item.UniversityEmail,
            item.Status,
            item.SubmittedAt,
            item.ReviewedAt,
            item.ReviewNotes);
}
