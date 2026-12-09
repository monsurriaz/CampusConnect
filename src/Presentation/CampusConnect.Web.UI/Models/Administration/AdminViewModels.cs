using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.UI.Models.Administration;

public sealed record AdminUserApiItem(string UserId, string Email, string DisplayName, IReadOnlyList<string> Roles, bool IsSuspended, bool IsVerified);
public sealed record AdminReportApiItem(int Id, int PostId, string PostTitle, string PostBody, string PostAuthorName, string ReporterName, string Reason, string Status, DateTime CreatedAt, string? ReviewNote = null, string? AppealNote = null);
public sealed record AdminActionApiInput(bool Value);
public sealed record AdminActionApiItem(bool Updated);
public sealed record AdminReportReviewApiInput(bool HidePost, string? Note);
public sealed record AdminUserListViewModel(string? Search, IReadOnlyList<AdminUserApiItem> Users, string? ErrorMessage);
public sealed record AdminReportListViewModel(IReadOnlyList<AdminReportApiItem> Reports, string? ErrorMessage);

public sealed class CampusEventFormViewModel
{
    public int? Id { get; set; }
    [Required, StringLength(160)] public string Title { get; set; } = string.Empty;
    [Required, StringLength(4000, MinimumLength = 10)] public string Description { get; set; } = string.Empty;
    [StringLength(200)] public string? Location { get; set; }
    [Required, Display(Name = "Starts at")] public DateTime StartsAt { get; set; } = DateTime.Now.AddDays(7);
    [Display(Name = "Ends at")] public DateTime? EndsAt { get; set; }
    [Range(1, 100000)] public int? Capacity { get; set; }
    public bool IsPublished { get; set; } = true;
}
public sealed record CampusEventApiItem(int Id, string Title, string Description, string? Location, DateTime StartsAt, DateTime? EndsAt,
    int? Capacity, bool IsPublished, string OrganizerName, int RegisteredCount, bool IsRegistered);
public sealed record CampusEventActionApiItem(bool Updated);
public sealed record CampusEventAttendeeApiItem(string UserId, string Name, string Email, DateTime RegisteredAt);
public sealed record CampusEventAttendeesViewModel(int EventId, string EventTitle, IReadOnlyList<CampusEventAttendeeApiItem> Attendees, string? ErrorMessage);
public sealed record CampusEventListViewModel(IReadOnlyList<CampusEventApiItem> Events, bool IsAdmin, string? ErrorMessage, string? StatusMessage);
public sealed record CampusEventDetailsViewModel(CampusEventApiItem Event, bool IsAdmin, string? ErrorMessage, string? StatusMessage);
public sealed record CampusEventFormApiInput(string Title, string Description, string? Location, DateTimeOffset StartsAt, DateTimeOffset? EndsAt, int? Capacity, bool IsPublished);
