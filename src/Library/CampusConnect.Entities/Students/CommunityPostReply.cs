using CampusConnect.Entities.Common;

namespace CampusConnect.Entities.Students;

public sealed class CommunityPostReply : BaseEntity
{
    public int CommunityPostReplyId { get; set; }
    public int CommunityPostId { get; set; }
    public CommunityPost Post { get; set; } = null!;
    public string AuthorUserId { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}
