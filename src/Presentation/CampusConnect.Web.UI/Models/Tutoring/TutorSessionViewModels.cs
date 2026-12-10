using System.ComponentModel.DataAnnotations;
using CampusConnect.Web.UI.Models.StudentProfiles;
using CampusConnect.Web.UI.Models.Messaging;

namespace CampusConnect.Web.UI.Models.Tutoring;

public sealed class TutorSessionRequestFormViewModel
{
    [Required, StringLength(120, MinimumLength = 1)]
    public string Subject { get; set; } = string.Empty;

    [Display(Name = "Preferred session time")]
    public DateTimeOffset RequestedFor { get; set; } = DateTimeOffset.Now.AddDays(1);

    [StringLength(1000)]
    [Display(Name = "Message to the tutor (optional)")]
    public string? Message { get; set; }
}

public sealed record TutorSessionApiInput(string Subject, DateTimeOffset RequestedFor, string? Message);
public sealed record TutorSessionDecisionApiInput(bool Accept, string? DecisionNote);

public sealed record TutorSessionApiItem(
    int Id,
    int? TutorOfferId,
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

public sealed record TutorSessionConversationPageViewModel(TutorSessionApiItem Session, ConversationApiItem? Conversation,
    IReadOnlyList<MessageApiItem> Messages, string CurrentUserId, bool IsTutor);
