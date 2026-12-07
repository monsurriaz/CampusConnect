using System.ComponentModel.DataAnnotations;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.UI.Models.Verification;

public sealed class StudentVerificationViewModel
{
    public IReadOnlyList<StudentVerificationHistoryViewModel> History { get; init; } = [];

    public bool CanSubmit { get; init; } = true;

    public SubmitStudentVerificationViewModel Submission { get; init; } = new();
}

public sealed class SubmitStudentVerificationViewModel
{
    [Required]
    [StringLength(50, MinimumLength = 2)]
    [Display(Name = "Student ID number")]
    public string StudentIdNumber { get; set; } = string.Empty;

    [EmailAddress]
    [MaxLength(256)]
    [Display(Name = "University email (optional)")]
    public string? UniversityEmail { get; set; }
}

public sealed record StudentVerificationHistoryViewModel(
    string StudentIdNumber,
    string? UniversityEmail,
    StudentVerificationStatus Status,
    DateTime SubmittedAt,
    DateTime? ReviewedAt,
    string? ReviewNotes);

public sealed class AdminVerificationQueueViewModel
{
    public IReadOnlyList<PendingVerificationViewModel> Requests { get; init; } = [];
}

public sealed record PendingVerificationViewModel(
    int Id,
    string? Email,
    string StudentIdNumber,
    string? UniversityEmail,
    DateTime SubmittedAt);

public sealed class ReviewVerificationViewModel : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int VerificationId { get; set; }

    public bool Approve { get; set; }

    [MaxLength(1000)]
    [Display(Name = "Reason for rejection")]
    public string? ReviewNotes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Approve && string.IsNullOrWhiteSpace(ReviewNotes))
        {
            yield return new ValidationResult(
                "Add a reason before rejecting a request.",
                [nameof(ReviewNotes)]);
        }
    }
}
