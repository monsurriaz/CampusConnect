using CampusConnect.Entities.Common;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Entities.Students;

public sealed class CollaborationOpportunity : BaseEntity
{
    public int CollaborationOpportunityId { get; set; }
    public string CreatorUserId { get; set; } = string.Empty;
    public CollaborationKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? RequiredSkills { get; set; }
    public string? Schedule { get; set; }
    public int MaximumMembers { get; set; }
    public CollaborationStatus Status { get; set; } = CollaborationStatus.Open;
}
