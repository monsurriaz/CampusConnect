using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.API.Contracts.StudentVerification;

public sealed record StudentVerificationResponse(
    int Id,
    string StudentIdNumber,
    string? UniversityEmail,
    StudentVerificationStatus Status,
    DateTime SubmittedAt,
    DateTime? ReviewedAt,
    string? ReviewNotes);

public sealed record PendingStudentVerificationResponse(
    int Id,
    string UserId,
    string? Email,
    string StudentIdNumber,
    string? UniversityEmail,
    DateTime SubmittedAt);
