using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace CampusConnect.Web.API.Contracts.StudentProfiles;

public sealed partial class SaveStudentProfileRequest : IValidatableObject
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string FirstName { get; init; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    public string LastName { get; init; } = string.Empty;

    [MaxLength(150)]
    public string? Department { get; init; }

    [MaxLength(150)]
    public string? Program { get; init; }

    [MaxLength(50)]
    public string? AcademicBatch { get; init; }

    [MaxLength(1000)]
    public string? Bio { get; init; }

    [MaxLength(2048)]
    public string? ProfileImageUrl { get; init; }

    public bool OffersTutoring { get; init; }

    [MaxLength(300)]
    public string? TutoringSubjects { get; init; }

    [MaxLength(1000)]
    public string? TutoringIntroduction { get; init; }

    [Range(typeof(decimal), "0", "999999.99")]
    public decimal? TutoringHourlyRate { get; init; }

    [MaxLength(300)]
    public string? TutoringAvailability { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (OffersTutoring && string.IsNullOrWhiteSpace(TutoringSubjects))
            yield return new ValidationResult("List at least one tutoring subject.", [nameof(TutoringSubjects)]);
        if (OffersTutoring && string.IsNullOrWhiteSpace(TutoringIntroduction))
            yield return new ValidationResult("Add a short tutoring introduction.", [nameof(TutoringIntroduction)]);
        if (ProfileImageUrl is not null && !ProfileImagePattern().IsMatch(ProfileImageUrl))
            yield return new ValidationResult("Choose a valid profile photo path.", [nameof(ProfileImageUrl)]);
    }

    [GeneratedRegex("^/uploads/profiles/[A-Za-z0-9-]+/[A-Za-z0-9_-]+\\.(jpg|png|webp)$", RegexOptions.IgnoreCase)]
    private static partial Regex ProfileImagePattern();
}
