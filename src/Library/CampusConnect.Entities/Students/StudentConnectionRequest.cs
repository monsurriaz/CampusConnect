using CampusConnect.Entities.Common;

namespace CampusConnect.Entities.Students;

public enum StudentConnectionStatus { Pending, Accepted, Declined }

public sealed class StudentConnectionRequest : BaseEntity
{
    public int StudentConnectionRequestId { get; set; }
    public string RequesterUserId { get; set; } = string.Empty;
    public string RecipientUserId { get; set; } = string.Empty;
    public StudentConnectionStatus Status { get; set; } = StudentConnectionStatus.Pending;
    public DateTime? RespondedAt { get; set; }
}
