using CampusConnect.Entities.Common;

namespace CampusConnect.Entities.Students;

public sealed class ServiceConversationAccessAudit : BaseEntity
{
    public long ServiceConversationAccessAuditId { get; set; }
    public string StaffUserId { get; set; } = string.Empty;
    public int DirectConversationId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime ViewedAtUtc { get; set; } = DateTime.UtcNow;
}
