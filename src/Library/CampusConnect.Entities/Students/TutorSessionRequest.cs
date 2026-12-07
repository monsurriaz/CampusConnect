using CampusConnect.Entities.Common;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Entities.Students;

public sealed class TutorSessionRequest : BaseEntity
{
    public int TutorSessionRequestId { get; set; }
    public int? TutorOfferId { get; set; }
    public string TutorUserId { get; set; } = string.Empty;
    public string StudentUserId { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public DateTimeOffset RequestedFor { get; set; }
    public string? Message { get; set; }
    public TutorSessionRequestStatus Status { get; set; } = TutorSessionRequestStatus.Pending;
    public string? DecisionNote { get; set; }
    public DateTime? RespondedAt { get; set; }
}
