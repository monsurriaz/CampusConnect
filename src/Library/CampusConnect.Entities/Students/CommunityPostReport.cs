using CampusConnect.Entities.Common;

namespace CampusConnect.Entities.Students;

public sealed class CommunityPostReport : BaseEntity
{
    public int CommunityPostReportId { get; set; }
    public int CommunityPostId { get; set; }
    public string ReporterUserId { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public string? ReviewerUserId { get; set; }
    public string? ReviewNote { get; set; }
    public string? AppealNote { get; set; }
    public DateTime? ReviewedAt { get; set; }
}
