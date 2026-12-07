using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.API.Contracts.StudentVerification;

public sealed class ReviewStudentVerificationRequest : IValidatableObject
{
    public bool Approve { get; init; }

    [MaxLength(1000)]
    public string? ReviewNotes { get; init; }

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
