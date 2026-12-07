namespace CampusConnect.Facade.StudentProfiles;

public sealed record StudentProfileItem(
    string UserId,
    string FirstName,
    string LastName,
    string? Department,
    string? Program,
    string? AcademicBatch,
    string? Bio,
    string? ProfileImageUrl,
    DateTime? UpdatedAt);

public sealed record SaveStudentProfileInput(
    string FirstName,
    string LastName,
    string? Department,
    string? Program,
    string? AcademicBatch,
    string? Bio,
    string? ProfileImageUrl);

public interface IStudentProfileService
{
    Task<StudentProfileItem?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<StudentProfileItem> SaveAsync(string userId, SaveStudentProfileInput input, CancellationToken cancellationToken = default);
}
