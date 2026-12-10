using System.ComponentModel.DataAnnotations;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.UI.Models.Collaborations;

public sealed class CollaborationFormViewModel
{
    public int? Id { get; set; }

    [EnumDataType(typeof(CollaborationKind))]
    [Display(Name = "Opportunity type")]
    public CollaborationKind Kind { get; set; }

    [Required, StringLength(120, MinimumLength = 4)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(120, MinimumLength = 2)]
    [Display(Name = "Subject or project topic")]
    public string Topic { get; set; } = string.Empty;

    [Required, StringLength(3000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Skills or experience needed")]
    public string? RequiredSkills { get; set; }

    [StringLength(300)]
    [Display(Name = "Schedule or availability")]
    public string? Schedule { get; set; }

    [Range(2, 50)]
    [Display(Name = "Maximum members, including you")]
    public int MaximumMembers { get; set; } = 5;
}

public sealed class CollaborationApplicationFormViewModel
{
    [Required, StringLength(1000, MinimumLength = 10)]
    [Display(Name = "Why would you like to join?")]
    public string Message { get; set; } = string.Empty;
}

public sealed record CollaborationBrowseViewModel(
    string? Search,
    CollaborationKind? Kind,
    IReadOnlyList<CollaborationApiItem> Opportunities,
    string? ErrorMessage);

public sealed record CollaborationDetailsViewModel(
    CollaborationApiItem Opportunity,
    bool IsCreator,
    IReadOnlyList<CollaborationApplicationApiItem> Applications,
    CollaborationApplicationFormViewModel ApplicationForm,
    string? ApplicationsError = null,
    IReadOnlyList<CollaborationChatMessageApiItem>? ChatMessages = null,
    string? ChatError = null);

public sealed record CollaborationChatMessageApiItem(int Id, int OpportunityId, string AuthorUserId, string AuthorName, string Body, DateTime CreatedAt);

public sealed record CollaborationApiItem(
    int Id,
    string CreatorUserId,
    string CreatorName,
    string Kind,
    string Title,
    string Topic,
    string Description,
    string? RequiredSkills,
    string? Schedule,
    int MaximumMembers,
    int MemberCount,
    string Status,
    string? MyApplicationStatus,
    DateTime CreatedAt);

public sealed record CollaborationApplicationApiItem(
    int Id,
    int OpportunityId,
    string ApplicantUserId,
    string ApplicantName,
    string Message,
    string Status,
    string? DecisionNote,
    DateTime AppliedAt,
    DateTime? RespondedAt);

public sealed record CollaborationCreateApiInput(
    CollaborationKind Kind,
    string Title,
    string Topic,
    string Description,
    string? RequiredSkills,
    string? Schedule,
    int MaximumMembers);

public sealed record CollaborationApplyApiInput(string Message);
public sealed record CollaborationDecisionApiInput(bool Accept, string? DecisionNote);
public sealed record CollaborationChatMessageApiInput(string Body);
