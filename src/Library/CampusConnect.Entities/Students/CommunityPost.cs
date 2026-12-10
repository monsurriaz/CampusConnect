using CampusConnect.Entities.Common;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Entities.Students;

public sealed class CommunityPost : BaseEntity
{
    public int CommunityPostId { get; set; }
    public string AuthorUserId { get; set; } = string.Empty;
    public CommunityPostKind Kind { get; set; }
    public CommunityPostVisibility Visibility { get; set; } = CommunityPostVisibility.VerifiedStudents;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public CommunityPostStatus Status { get; set; } = CommunityPostStatus.Open;
}
