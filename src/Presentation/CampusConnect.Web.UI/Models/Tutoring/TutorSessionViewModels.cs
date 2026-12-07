using System.ComponentModel.DataAnnotations;
using CampusConnect.Web.UI.Models.StudentProfiles;

namespace CampusConnect.Web.UI.Models.Tutoring;

public sealed class TutorSessionRequestFormViewModel
{
    [Required, StringLength(120, MinimumLength = 1)]
    public string Subject { get; set; } = string.Empty;

    [Display(Name = "Preferred session time")]
    public DateTime RequestedFor { get; set; } = DateTime.Now.AddDays(1);

    [StringLength(1000)]
    [Display(Name = "Message to the tutor (optional)")]
    public string? Message { get; set; }
}

public sealed record TutorSessionPageViewModel(StudentProfileApiItem Tutor, TutorSessionRequestFormViewModel Form);

public sealed record TutorSessionApiInput(string Subject, DateTimeOffset RequestedFor, string? Message);
public sealed record TutorSessionDecisionApiInput(bool Accept, string? DecisionNote);

public sealed record TutorSessionApiItem(
    int Id,
    string TutorUserId,
    string TutorName,
    string StudentUserId,
    string StudentName,
    string Subject,
    DateTimeOffset RequestedFor,
    string? Message,
    string Status,
    string? DecisionNote,
    DateTime RequestedAt,
    DateTime? RespondedAt);
