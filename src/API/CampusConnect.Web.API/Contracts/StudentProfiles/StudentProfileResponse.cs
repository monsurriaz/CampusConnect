namespace CampusConnect.Web.API.Contracts.StudentProfiles;

public sealed record StudentProfileResponse(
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
    string TutorOfferStatus,
    string? TutorReviewNotes,
    DateTime? TutorReviewedAt);

public sealed record StudentProfileLookupResponse(bool Exists, StudentProfileResponse? Profile);
