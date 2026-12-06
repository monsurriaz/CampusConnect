using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.API.Contracts.StudentVerification;

public sealed class SubmitStudentVerificationRequest
{
    [Required]
    [StringLength(50, MinimumLength = 2)]
    public string StudentIdNumber { get; init; } = string.Empty;

    [EmailAddress]
    [MaxLength(256)]
    public string? UniversityEmail { get; init; }
}
