namespace CampusConnect.Web.API.Contracts.Tutoring;

public sealed record TutorSessionRequestResponse(
    int Id,
    int? TutorOfferId,
    string TutorUserId,
    string TutorName,
    string StudentUserId,
    string StudentName,
    string Subject,
    DateTimeOffset RequestedFor,
    string? Message,
    string Status,
    string? DecisionNote,
    DateTime RequestedAt,
    DateTime? RespondedAt);
