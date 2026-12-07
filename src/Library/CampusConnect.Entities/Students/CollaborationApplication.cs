using CampusConnect.Entities.Common;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Entities.Students;

public sealed class CollaborationApplication : BaseEntity
{
    public int CollaborationApplicationId { get; set; }
    public int CollaborationOpportunityId { get; set; }
    public string ApplicantUserId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public CollaborationApplicationStatus Status { get; set; } = CollaborationApplicationStatus.Pending;
    public string? DecisionNote { get; set; }
    public DateTime? RespondedAt { get; set; }
}
