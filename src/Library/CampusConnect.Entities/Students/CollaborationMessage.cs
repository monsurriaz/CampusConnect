using CampusConnect.Entities.Common;

namespace CampusConnect.Entities.Students;

public sealed class CollaborationMessage : BaseEntity
{
    public int CollaborationMessageId { get; set; }
    public int CollaborationOpportunityId { get; set; }
    public string AuthorUserId { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}
