using CampusConnect.Entities.Enums;

namespace CampusConnect.Facade.Tutoring;

public sealed record TutorOfferInput(string Subject, string Introduction, decimal? HourlyRate, string? Availability);
public sealed record TutorOfferItem(int Id, string UserId, string TutorName, string? Program, string? Department,
    string? ProfileImageUrl, string Subject, string Introduction, decimal? HourlyRate, string? Availability,
    TutorOfferStatus Status, bool IsActive, string? ReviewNotes, DateTime? ReviewedAt, DateTime CreatedAt);
public sealed record TutorOfferResult(TutorOfferItem? Item, string? Error, bool NotFound = false, bool Forbidden = false)
{
    public bool Succeeded => Item is not null;
}
public interface ITutorOfferService
{
    Task<IReadOnlyList<TutorOfferItem>> GetMineAsync(string userId, CancellationToken ct = default);
    Task<TutorOfferItem?> GetByIdAsync(int id, string viewerId, CancellationToken ct = default);
    Task<IReadOnlyList<TutorOfferItem>> GetDirectoryAsync(string? search, CancellationToken ct = default);
    Task<IReadOnlyList<TutorOfferItem>> GetForStudentAsync(string userId, bool includePending, CancellationToken ct = default);
    Task<IReadOnlyList<TutorOfferItem>> GetPendingAsync(CancellationToken ct = default);
    Task<TutorOfferResult> CreateAsync(string userId, TutorOfferInput input, CancellationToken ct = default);
    Task<TutorOfferResult> UpdateAsync(int id, string userId, TutorOfferInput input, CancellationToken ct = default);
    Task<TutorOfferResult> SetActiveAsync(int id, string userId, bool active, CancellationToken ct = default);
    Task<TutorOfferResult> ReviewAsync(int id, string reviewerId, bool approve, string? note, CancellationToken ct = default);
}
