using CampusConnect.Entities.Enums;

namespace CampusConnect.Facade.StudentProfiles;

public sealed record StudentProfileItem(
    string UserId,
    string? Username,
    string FirstName,
    string LastName,
    string? Department,
    string? Program,
    string? AcademicBatch,
    string? Bio,
    string? ProfileImageUrl,
    DateTime? UpdatedAt,
    bool OffersTutoring,
    string? TutoringSubjects,
    string? TutoringIntroduction,
    decimal? TutoringHourlyRate,
    string? TutoringAvailability,
    TutorOfferStatus TutorOfferStatus,
    string? TutorReviewNotes,
    DateTime? TutorReviewedAt);

public sealed record SaveStudentProfileInput(
    string FirstName,
    string LastName,
    string? Username,
    string? Department,
    string? Program,
    string? AcademicBatch,
    string? Bio,
    string? ProfileImageUrl,
    bool OffersTutoring,
    string? TutoringSubjects,
    string? TutoringIntroduction,
    decimal? TutoringHourlyRate,
    string? TutoringAvailability);

public sealed record TutorReviewOperationResult(
    StudentProfileItem? Profile,
    string? Error,
    bool NotFound = false,
    bool InvalidState = false)
{
    public bool Succeeded => Profile is not null;
}

public interface IStudentProfileService
{
    Task<StudentProfileItem?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<StudentProfileItem?> GetPublicByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<bool> IsUsernameAvailableAsync(string userId, string? username, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentProfileItem>> SearchTutorsAsync(string? search, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentProfileItem>> GetPendingTutorsAsync(CancellationToken cancellationToken = default);
    Task<TutorReviewOperationResult> ReviewTutorOfferAsync(string userId, string reviewerUserId, bool approve, string? reviewNotes, CancellationToken cancellationToken = default);
    Task<StudentProfileItem> SaveAsync(string userId, SaveStudentProfileInput input, CancellationToken cancellationToken = default);
}
