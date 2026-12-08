using CampusConnect.Entities.Common;

namespace CampusConnect.Entities.Students;

public sealed class StudentReview : BaseEntity
{
    public int StudentReviewId { get; set; }
    public string ReviewerUserId { get; set; } = string.Empty;
    public string ReviewedUserId { get; set; } = string.Empty;
    public int? MarketplacePurchaseId { get; set; }
    public int? TutorSessionRequestId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
}
