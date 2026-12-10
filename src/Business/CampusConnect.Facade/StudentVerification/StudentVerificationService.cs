using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using CampusConnect.Facade.Notifications;
using CampusConnect.Framework.Constants;
using StudentVerificationEntity = CampusConnect.Entities.Students.StudentVerification;

namespace CampusConnect.Facade.StudentVerification;

public sealed class StudentVerificationService(ApplicationDbContext dbContext, IAdminNotificationService adminNotifications)
    : IStudentVerificationService
{
    public async Task<IReadOnlyList<StudentVerificationItem>> GetMineAsync(
        string userId,
        CancellationToken cancellationToken = default) =>
        await dbContext.StudentVerifications
            .AsNoTracking()
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.SubmittedAt)
            .Select(item => new StudentVerificationItem(
                item.StudentVerificationId,
                item.StudentIdNumber,
                item.UniversityEmail,
                item.Status,
                item.SubmittedAt,
                item.ReviewedAt,
                item.ReviewNotes))
            .ToListAsync(cancellationToken);

    public async Task<StudentVerificationOperationResult> SubmitAsync(
        string userId,
        string studentIdNumber,
        string? universityEmail,
        CancellationToken cancellationToken = default)
    {
        var hasPendingRequest = await dbContext.StudentVerifications
            .AsNoTracking()
            .AnyAsync(item => item.UserId == userId
                && item.Status == StudentVerificationStatus.Pending,
                cancellationToken);

        if (hasPendingRequest)
        {
            return new(null, "You already have a request waiting for review.");
        }

        var hasApprovedRequest = await dbContext.StudentVerifications
            .AsNoTracking()
            .AnyAsync(item => item.UserId == userId
                && item.Status == StudentVerificationStatus.Approved,
                cancellationToken);

        if (hasApprovedRequest)
        {
            return new(null, "Your student status is already verified.");
        }

        var item = new StudentVerificationEntity
        {
            UserId = userId,
            StudentIdNumber = studentIdNumber.Trim(),
            UniversityEmail = string.IsNullOrWhiteSpace(universityEmail)
                ? null
                : universityEmail.Trim(),
            Status = StudentVerificationStatus.Pending,
            SubmittedAt = DateTime.UtcNow
        };

        dbContext.StudentVerifications.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        await adminNotifications.NotifyAllAdminsAsync("Student verification needs review",
            "A student submitted a verification request.", "/admin/verifications", ApplicationPermissions.StudentVerificationReview, cancellationToken);

        return new(new StudentVerificationItem(
            item.StudentVerificationId,
            item.StudentIdNumber,
            item.UniversityEmail,
            item.Status,
            item.SubmittedAt,
            item.ReviewedAt,
            item.ReviewNotes), null);
    }

    public async Task<IReadOnlyList<PendingStudentVerification>> GetPendingAsync(
        CancellationToken cancellationToken = default) =>
        await (from item in dbContext.StudentVerifications.AsNoTracking()
               join user in dbContext.Users.AsNoTracking() on item.UserId equals user.Id
               where item.Status == StudentVerificationStatus.Pending
               orderby item.SubmittedAt
               select new PendingStudentVerification(
                   item.StudentVerificationId,
                   item.UserId,
                   user.Email,
                   item.StudentIdNumber,
                   item.UniversityEmail,
                   item.SubmittedAt))
            .ToListAsync(cancellationToken);

    public async Task<StudentVerificationOperationResult> ReviewAsync(
        int verificationId,
        string reviewerUserId,
        bool approve,
        string? reviewNotes,
        CancellationToken cancellationToken = default)
    {
        var item = await dbContext.StudentVerifications
            .FirstOrDefaultAsync(
                verification => verification.StudentVerificationId == verificationId,
                cancellationToken);

        if (item is null)
        {
            return new(null, "The verification request could not be found.", NotFound: true);
        }

        if (item.Status != StudentVerificationStatus.Pending)
        {
            return new(null, "This verification request has already been reviewed.");
        }

        if (!approve && string.IsNullOrWhiteSpace(reviewNotes))
        {
            return new(null, "Add a reason before rejecting a request.");
        }

        item.Status = approve
            ? StudentVerificationStatus.Approved
            : StudentVerificationStatus.Rejected;
        item.ReviewedAt = DateTime.UtcNow;
        item.ReviewedByUserId = reviewerUserId;
        item.ReviewNotes = string.IsNullOrWhiteSpace(reviewNotes)
            ? null
            : reviewNotes.Trim();

        await dbContext.SaveChangesAsync(cancellationToken);

        return new(new StudentVerificationItem(
            item.StudentVerificationId,
            item.StudentIdNumber,
            item.UniversityEmail,
            item.Status,
            item.SubmittedAt,
            item.ReviewedAt,
            item.ReviewNotes), null);
    }
}
