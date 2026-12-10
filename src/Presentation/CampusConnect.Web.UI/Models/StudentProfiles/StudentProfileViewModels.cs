using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.UI.Models.StudentProfiles;

public sealed class StudentProfileEditViewModel : IValidatableObject
{
    [Required, StringLength(100, MinimumLength = 1)]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    [RegularExpression("^[A-Za-z0-9][A-Za-z0-9._-]{2,29}$", ErrorMessage = "Use 3–30 letters, numbers, dots, dashes, or underscores; start with a letter or number.")]
    [StringLength(30, MinimumLength = 3)]
    [Display(Name = "Public username")]
    public string? Username { get; set; }

    [StringLength(150)]
    public string? Department { get; set; }

    [StringLength(150)]
    [Display(Name = "Academic program")]
    public string? Program { get; set; }

    [StringLength(50)]
    [Display(Name = "Academic batch")]
    public string? AcademicBatch { get; set; }

    [StringLength(1000)]
    [Display(Name = "About you")]
    public string? Bio { get; set; }

    [Display(Name = "Offer peer tutoring")]
    public bool OffersTutoring { get; set; }

    [StringLength(300)]
    [Display(Name = "Subjects you can tutor")]
    public string? TutoringSubjects { get; set; }

    [StringLength(1000)]
    [Display(Name = "Tutoring introduction")]
    public string? TutoringIntroduction { get; set; }

    [Range(typeof(decimal), "0", "999999.99")]
    [Display(Name = "Hourly rate in BDT (leave blank for free tutoring)")]
    public decimal? TutoringHourlyRate { get; set; }

    [StringLength(300)]
    [Display(Name = "Availability")]
    public string? TutoringAvailability { get; set; }

    [Display(Name = "Profile photo")]
    public IFormFile? Photo { get; set; }

    public string? ProfileImageUrl { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (OffersTutoring && string.IsNullOrWhiteSpace(TutoringSubjects))
            yield return new ValidationResult("List at least one tutoring subject.", [nameof(TutoringSubjects)]);
        if (OffersTutoring && string.IsNullOrWhiteSpace(TutoringIntroduction))
            yield return new ValidationResult("Add a short tutoring introduction.", [nameof(TutoringIntroduction)]);
    }
}

public sealed record StudentProfileApiItem(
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

public sealed record StudentProfileLookupApiResponse(bool Exists, StudentProfileApiItem? Profile);

public sealed record StudentProfileApiInput(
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

public sealed record StudentProfilePageViewModel(StudentProfileApiItem? Profile, bool Exists, bool IsOwner, string? RequestedUserId,
    IReadOnlyList<CampusConnect.Web.UI.Models.Tutoring.TutorOfferApiItem>? TutorOffers = null, bool IsVerified = false,
    IReadOnlyList<CampusConnect.Web.UI.Models.Reviews.StudentReviewApiItem>? Reviews = null,
    string? ConnectionState = null, bool ConnectionIsIncoming = false);

public sealed record TutorDirectoryViewModel(string? Search, IReadOnlyList<CampusConnect.Web.UI.Models.Tutoring.TutorOfferApiItem> Tutors, string? ErrorMessage);

public sealed record ReviewTutorApiInput(bool Approve, string? ReviewNotes);

public sealed class TutorReviewViewModel
{
    public IReadOnlyList<CampusConnect.Web.UI.Models.Tutoring.TutorOfferApiItem> PendingOffers { get; init; } = [];
}

public sealed class ReviewTutorOfferViewModel : System.ComponentModel.DataAnnotations.IValidatableObject
{
    [System.ComponentModel.DataAnnotations.Required]
    public int OfferId { get; set; }

    public bool Approve { get; set; }

    [System.ComponentModel.DataAnnotations.MaxLength(1000)]
    public string? ReviewNotes { get; set; }

    public IEnumerable<System.ComponentModel.DataAnnotations.ValidationResult> Validate(
        System.ComponentModel.DataAnnotations.ValidationContext validationContext)
    {
        if (!Approve && string.IsNullOrWhiteSpace(ReviewNotes))
            yield return new System.ComponentModel.DataAnnotations.ValidationResult(
                "Add a reason before rejecting a tutor offer.", [nameof(ReviewNotes)]);
    }
}
