using CampusConnect.Entities.Common;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Entities.Students;

public class StudentVerification : BaseEntity
{
    public int StudentVerificationId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string StudentIdNumber { get; set; } = string.Empty;

    public string? UniversityEmail { get; set; }

    public string? EvidenceFileUrl { get; set; }

    public StudentVerificationStatus Status { get; set; }
        = StudentVerificationStatus.Pending;

    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ReviewedAt { get; set; }

    public string? ReviewedByUserId { get; set; }

    public string? ReviewNotes { get; set; }
}