namespace CampusConnect.Facade.Events;

public sealed record CampusEventInput(string Title, string Description, string? Location, DateTimeOffset StartsAt, DateTimeOffset? EndsAt, int? Capacity, bool IsPublished);
public sealed record CampusEventItem(int Id, string Title, string Description, string? Location, DateTime StartsAt, DateTime? EndsAt,
    int? Capacity, bool IsPublished, string OrganizerName, int RegisteredCount, bool IsRegistered);
public sealed record CampusEventAttendee(string UserId, string Name, string Email, DateTime RegisteredAt);
public sealed record CampusEventResult(CampusEventItem? Item, string? Error, bool NotFound = false, bool Forbidden = false)
{
    public bool Succeeded => Item is not null;
}
public interface ICampusEventService
{
    Task<IReadOnlyList<CampusEventItem>> ListAsync(string userId, bool isAdmin, CancellationToken ct = default);
    Task<IReadOnlyList<CampusEventItem>> GetMineAsync(string userId, CancellationToken ct = default);
    Task<IReadOnlyList<CampusEventAttendee>> GetAttendeesAsync(int id, CancellationToken ct = default);
    Task<CampusEventResult> GetAsync(int id, string userId, bool isAdmin, CancellationToken ct = default);
    Task<CampusEventResult> SaveAsync(int? id, string userId, CampusEventInput input, CancellationToken ct = default);
    Task<CampusEventResult> RegisterAsync(int id, string userId, CancellationToken ct = default);
    Task<CampusEventResult> CancelRegistrationAsync(int id, string userId, CancellationToken ct = default);
    Task<CampusEventResult> DeleteAsync(int id, CancellationToken ct = default);
}
