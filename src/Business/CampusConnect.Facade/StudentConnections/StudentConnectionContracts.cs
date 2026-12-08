namespace CampusConnect.Facade.StudentConnections;

public sealed record StudentConnectionItem(int RequestId, string UserId, string Name, string? Department, string? Program, string? ProfileImageUrl, string State, bool IsIncoming);
public sealed record StudentConnectionResult(bool Succeeded, string? Error = null, bool NotFound = false);

public interface IStudentConnectionService
{
    Task<IReadOnlyList<StudentConnectionItem>> SearchAsync(string userId, string? search, CancellationToken ct = default);
    Task<IReadOnlyList<StudentConnectionItem>> GetIncomingAsync(string userId, CancellationToken ct = default);
    Task<IReadOnlyList<StudentConnectionItem>> GetConnectionsAsync(string userId, CancellationToken ct = default);
    Task<StudentConnectionResult> SendAsync(string userId, string recipientUserId, CancellationToken ct = default);
    Task<StudentConnectionResult> RespondAsync(string userId, int requestId, bool accept, CancellationToken ct = default);
}
