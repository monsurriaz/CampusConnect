using CampusConnect.Entities.Enums;

namespace CampusConnect.Facade.StudentVerification;

public sealed record StudentVerificationItem(
    int Id,
    string StudentIdNumber,
    string? UniversityEmail,
    StudentVerificationStatus Status,
    DateTime SubmittedAt,
    DateTime? ReviewedAt,
    string? ReviewNotes);

public sealed record PendingStudentVerification(
    int Id,
    string UserId,
    string? Email,
    string StudentIdNumber,
    string? UniversityEmail,
    DateTime SubmittedAt);

public sealed record StudentVerificationOperationResult(
    StudentVerificationItem? Item,
    string? Error,
    bool NotFound = false)
{
    public bool Succeeded => Item is not null;
}

public interface IStudentVerificationService
{
    Task<IReadOnlyList<StudentVerificationItem>> GetMineAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<StudentVerificationOperationResult> SubmitAsync(
        string userId,
        string studentIdNumber,
        string? universityEmail,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PendingStudentVerification>> GetPendingAsync(
        CancellationToken cancellationToken = default);

    Task<StudentVerificationOperationResult> ReviewAsync(
        int verificationId,
        string reviewerUserId,
        bool approve,
        string? reviewNotes,
        CancellationToken cancellationToken = default);
}
