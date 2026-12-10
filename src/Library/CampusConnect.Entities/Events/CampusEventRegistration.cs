using CampusConnect.Entities.Common;

namespace CampusConnect.Entities.Events;

public sealed class CampusEventRegistration : BaseEntity
{
    public int CampusEventRegistrationId { get; set; }
    public int CampusEventId { get; set; }
    public string StudentUserId { get; set; } = string.Empty;
    public bool IsCancelled { get; set; }
    public CampusEvent CampusEvent { get; set; } = null!;
}
