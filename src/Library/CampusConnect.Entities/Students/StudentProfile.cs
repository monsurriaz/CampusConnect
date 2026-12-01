using CampusConnect.Entities.Common;

namespace CampusConnect.Entities.Students;

public class StudentProfile : BaseEntity
{
    public int StudentProfileId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string? Department { get; set; }

    public string? Program { get; set; }

    public string? AcademicBatch { get; set; }

    public string? Bio { get; set; }

    public string? ProfileImageUrl { get; set; }
}