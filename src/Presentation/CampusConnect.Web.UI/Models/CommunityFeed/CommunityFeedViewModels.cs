using System.ComponentModel.DataAnnotations;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.UI.Models.CommunityFeed;

public sealed record CommunityPostApiItem(int Id, string AuthorUserId, string AuthorName, CommunityPostKind Kind,
    string Title, string Body, string? Location, DateTimeOffset? StartsAt, DateTimeOffset? EndsAt,
    CommunityPostStatus Status, int ReplyCount, DateTime CreatedAt);
public sealed record CommunityReplyApiItem(int Id, int PostId, string AuthorUserId, string AuthorName, string Body, DateTime CreatedAt);
public sealed record CommunityPostDetailsApiItem(CommunityPostApiItem Post, IReadOnlyList<CommunityReplyApiItem> Replies);
public sealed record CommunityPostApiInput(CommunityPostKind Kind, string Title, string Body, string? Location, DateTimeOffset? StartsAt, DateTimeOffset? EndsAt);
public sealed record CommunityReplyApiInput(string Body);

public sealed class CommunityPostFormViewModel
{
    [EnumDataType(typeof(CommunityPostKind))] [Display(Name = "Post type")] public CommunityPostKind Kind { get; set; }
    [Required, StringLength(120, MinimumLength = 4)] public string Title { get; set; } = string.Empty;
    [Required, StringLength(4000, MinimumLength = 10)] [Display(Name = "What would you like to share?")] public string Body { get; set; } = string.Empty;
    [StringLength(200)] public string? Location { get; set; }
    [Display(Name = "Starts at")] public DateTime? StartsAt { get; set; }
    [Display(Name = "Ends at (optional)")] public DateTime? EndsAt { get; set; }
}

public sealed record CommunityFeedPageViewModel(CommunityPostKind? Kind, string Sort, IReadOnlyList<CommunityPostApiItem> Posts, string? ErrorMessage);
public sealed record CommunityPostPageViewModel(CommunityPostDetailsApiItem Details, bool IsOwner, string? ErrorMessage = null, string? StatusMessage = null);
