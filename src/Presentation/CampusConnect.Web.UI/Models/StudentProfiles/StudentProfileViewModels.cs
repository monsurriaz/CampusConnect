using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.UI.Models.StudentProfiles;

public sealed class StudentProfileEditViewModel
{
    [Required, StringLength(100, MinimumLength = 1)]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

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

    [Display(Name = "Profile photo")]
    public IFormFile? Photo { get; set; }

    public string? ProfileImageUrl { get; set; }
}

public sealed record StudentProfileApiItem(
    string UserId,
    string FirstName,
    string LastName,
    string? Department,
    string? Program,
    string? AcademicBatch,
    string? Bio,
    string? ProfileImageUrl,
    DateTime? UpdatedAt);

public sealed record StudentProfileLookupApiResponse(bool Exists, StudentProfileApiItem? Profile);

public sealed record StudentProfileApiInput(
    string FirstName,
    string LastName,
    string? Department,
    string? Program,
    string? AcademicBatch,
    string? Bio,
    string? ProfileImageUrl);

public sealed record StudentProfilePageViewModel(StudentProfileApiItem? Profile, bool Exists, bool IsOwner, string? RequestedUserId);
