using CampusConnect.Entities.Common;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Entities.Students;

public class StudentProfile : BaseEntity
{
    public int StudentProfileId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    // Stored uppercase for deterministic case-insensitive uniqueness.
    public string? NormalizedUsername { get; set; }

    public string? Department { get; set; }

    public string? Program { get; set; }

    public string? AcademicBatch { get; set; }

    public string? Bio { get; set; }

    public string? ProfileImageUrl { get; set; }

    public bool OffersTutoring { get; set; }

    public string? TutoringSubjects { get; set; }

    public string? TutoringIntroduction { get; set; }

    public decimal? TutoringHourlyRate { get; set; }

    public string? TutoringAvailability { get; set; }

    public TutorOfferStatus TutorOfferStatus { get; set; }

    public string? TutorReviewNotes { get; set; }

    public string? TutorReviewerUserId { get; set; }

    public DateTime? TutorReviewedAt { get; set; }
}
