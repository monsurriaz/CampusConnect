using CampusConnect.Entities.Common;

namespace CampusConnect.Entities.Events;

public sealed class CampusEvent : BaseEntity
{
    public int CampusEventId { get; set; }
    public string OrganizerUserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Location { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public int? Capacity { get; set; }
    public bool IsPublished { get; set; }
    public ICollection<CampusEventRegistration> Registrations { get; set; } = new List<CampusEventRegistration>();
}
