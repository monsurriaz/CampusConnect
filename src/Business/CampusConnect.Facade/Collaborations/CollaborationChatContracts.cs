namespace CampusConnect.Facade.Collaborations;

public sealed record CollaborationChatMessage(int Id, int OpportunityId, string AuthorUserId, string AuthorName, string Body, DateTime CreatedAt);
public sealed record CollaborationChatResult(IReadOnlyList<CollaborationChatMessage> Messages, string? Error = null, bool NotFound = false, bool Forbidden = false);
public sealed record CollaborationChatOperation(CollaborationChatMessage? Message, string? Error = null, bool NotFound = false, bool Forbidden = false)
{
    public bool Succeeded => Message is not null;
}

public interface ICollaborationChatService
{
    Task<CollaborationChatResult> GetMessagesAsync(int opportunityId, string userId, CancellationToken ct = default);
    Task<CollaborationChatOperation> SendAsync(int opportunityId, string userId, string body, CancellationToken ct = default);
}
