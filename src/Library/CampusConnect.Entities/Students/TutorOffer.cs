using CampusConnect.Entities.Common;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Entities.Students;

public sealed class TutorOffer : BaseEntity
{
    public int TutorOfferId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Introduction { get; set; } = string.Empty;
    public decimal? HourlyRate { get; set; }
    public string? Availability { get; set; }
    public TutorOfferStatus Status { get; set; } = TutorOfferStatus.PendingReview;
    public bool IsActive { get; set; } = true;
    public string? ReviewNotes { get; set; }
    public string? ReviewerUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
}
