using CampusConnect.Entities.Enums;

namespace CampusConnect.Facade.Tutoring;

public sealed record CreateTutorSessionInput(string Subject, DateTimeOffset RequestedFor, string? Message);

public sealed record TutorSessionRequestItem(
    int Id,
    int? TutorOfferId,
    string TutorUserId,
    string TutorName,
    string StudentUserId,
    string StudentName,
    string Subject,
    DateTimeOffset RequestedFor,
    string? Message,
    TutorSessionRequestStatus Status,
    string? DecisionNote,
    DateTime RequestedAt,
    DateTime? RespondedAt);

public sealed record TutorSessionOperationResult(
    TutorSessionRequestItem? Item,
    string? Error,
    bool NotFound = false,
    bool Forbidden = false)
{
    public bool Succeeded => Item is not null;
}

public interface ITutorSessionService
{
    Task<IReadOnlyList<TutorSessionRequestItem>> GetMineAsync(string studentUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TutorSessionRequestItem>> GetInboxAsync(string tutorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DateTimeOffset>> GetUnavailableSlotsAsync(int tutorOfferId, CancellationToken cancellationToken = default);
    Task<TutorSessionOperationResult> CreateAsync(int tutorOfferId, string studentUserId, CreateTutorSessionInput input, CancellationToken cancellationToken = default);
    Task<TutorSessionOperationResult> RespondAsync(int requestId, string tutorUserId, bool accept, string? decisionNote, CancellationToken cancellationToken = default);
    Task<TutorSessionOperationResult> CompleteAsync(int requestId, string tutorUserId, CancellationToken cancellationToken = default);
}
