using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Students;
using CampusConnect.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.StudentProfiles;

public sealed class StudentProfileService(ApplicationDbContext dbContext) : IStudentProfileService
{
    public async Task<StudentProfileItem?> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.StudentProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        return profile is null ? null : ToItem(profile);
    }

    public async Task<StudentProfileItem?> GetPublicByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.StudentProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        if (profile is null) return null;
        if (!profile.OffersTutoring) return ToItem(profile);

        var isVerified = profile.TutorOfferStatus == TutorOfferStatus.Approved
            && await dbContext.StudentVerifications.AnyAsync(verification =>
                verification.UserId == userId
                && verification.Status == StudentVerificationStatus.Approved,
                cancellationToken);
        var item = ToItem(profile);
        return isVerified ? item : item with
        {
            OffersTutoring = false,
            TutoringSubjects = null,
            TutoringIntroduction = null,
            TutoringHourlyRate = null,
            TutoringAvailability = null,
            TutorOfferStatus = TutorOfferStatus.None,
            TutorReviewNotes = null,
            TutorReviewedAt = null
        };
    }

    public async Task<IReadOnlyList<StudentProfileItem>> SearchTutorsAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.StudentProfiles.AsNoTracking()
            .Where(profile => profile.OffersTutoring
                && profile.TutorOfferStatus == TutorOfferStatus.Approved
                && dbContext.StudentVerifications.Any(verification =>
                    verification.UserId == profile.UserId
                    && verification.Status == StudentVerificationStatus.Approved));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(profile => profile.TutoringSubjects!.Contains(term)
                || profile.TutoringIntroduction!.Contains(term)
                || profile.FirstName.Contains(term)
                || profile.LastName.Contains(term)
                || (profile.Department != null && profile.Department.Contains(term))
                || (profile.Program != null && profile.Program.Contains(term)));
        }

        var profiles = await query.OrderBy(profile => profile.LastName).ThenBy(profile => profile.FirstName)
            .ToListAsync(cancellationToken);
        return profiles.Select(ToItem).ToArray();
    }

    public async Task<IReadOnlyList<StudentProfileItem>> GetPendingTutorsAsync(
        CancellationToken cancellationToken = default)
    {
        var profiles = await dbContext.StudentProfiles.AsNoTracking()
            .Where(profile => profile.OffersTutoring
                && profile.TutorOfferStatus == TutorOfferStatus.PendingReview
                && dbContext.StudentVerifications.Any(verification =>
                    verification.UserId == profile.UserId
                    && verification.Status == StudentVerificationStatus.Approved))
            .OrderBy(profile => profile.CreatedAt)
            .ToListAsync(cancellationToken);
        return profiles.Select(ToItem).ToArray();
    }

    public async Task<TutorReviewOperationResult> ReviewTutorOfferAsync(
        string userId,
        string reviewerUserId,
        bool approve,
        string? reviewNotes,
        CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.StudentProfiles
            .SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        if (profile is null || !profile.OffersTutoring)
            return new(null, "The tutor offer could not be found.", NotFound: true);
        if (profile.TutorOfferStatus != TutorOfferStatus.PendingReview)
            return new(null, "This tutor offer is no longer waiting for review.", InvalidState: true);
        if (!approve && string.IsNullOrWhiteSpace(reviewNotes))
            return new(null, "Add a reason before rejecting a tutor offer.");

        profile.TutorOfferStatus = approve ? TutorOfferStatus.Approved : TutorOfferStatus.Rejected;
        profile.TutorReviewNotes = Clean(reviewNotes);
        profile.TutorReviewerUserId = reviewerUserId;
        profile.TutorReviewedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(ToItem(profile), null);
    }

    public async Task<StudentProfileItem> SaveAsync(
        string userId,
        SaveStudentProfileInput input,
        CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.StudentProfiles
            .SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        if (profile is null)
        {
            profile = new StudentProfile { UserId = userId };
            dbContext.StudentProfiles.Add(profile);
        }

        profile.FirstName = input.FirstName.Trim();
        profile.LastName = input.LastName.Trim();
        profile.Department = Clean(input.Department);
        profile.Program = Clean(input.Program);
        profile.AcademicBatch = Clean(input.AcademicBatch);
        profile.Bio = Clean(input.Bio);
        profile.ProfileImageUrl = Clean(input.ProfileImageUrl);
        var subjects = input.OffersTutoring ? Clean(input.TutoringSubjects) : null;
        var introduction = input.OffersTutoring ? Clean(input.TutoringIntroduction) : null;
        var hourlyRate = input.OffersTutoring ? input.TutoringHourlyRate : null;
        var availability = input.OffersTutoring ? Clean(input.TutoringAvailability) : null;
        var tutorDetailsChanged = profile.OffersTutoring != input.OffersTutoring
            || profile.TutoringSubjects != subjects
            || profile.TutoringIntroduction != introduction
            || profile.TutoringHourlyRate != hourlyRate
            || profile.TutoringAvailability != availability;
        profile.OffersTutoring = input.OffersTutoring;
        profile.TutoringSubjects = subjects;
        profile.TutoringIntroduction = introduction;
        profile.TutoringHourlyRate = hourlyRate;
        profile.TutoringAvailability = availability;
        if (!input.OffersTutoring)
        {
            profile.TutorOfferStatus = TutorOfferStatus.None;
            profile.TutorReviewNotes = null;
            profile.TutorReviewerUserId = null;
            profile.TutorReviewedAt = null;
        }
        else if (tutorDetailsChanged)
        {
            profile.TutorOfferStatus = TutorOfferStatus.PendingReview;
            profile.TutorReviewNotes = null;
            profile.TutorReviewerUserId = null;
            profile.TutorReviewedAt = null;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToItem(profile);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static StudentProfileItem ToItem(StudentProfile profile) => new(
        profile.UserId,
        profile.FirstName,
        profile.LastName,
        profile.Department,
        profile.Program,
        profile.AcademicBatch,
        profile.Bio,
        profile.ProfileImageUrl,
        profile.UpdatedAt,
        profile.OffersTutoring,
        profile.TutoringSubjects,
        profile.TutoringIntroduction,
        profile.TutoringHourlyRate,
        profile.TutoringAvailability,
        profile.TutorOfferStatus,
        profile.TutorReviewNotes,
        profile.TutorReviewedAt);
}
