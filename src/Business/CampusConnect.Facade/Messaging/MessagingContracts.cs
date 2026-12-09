namespace CampusConnect.Facade.Messaging;

public sealed record SendDirectMessageInput(string Body);
public sealed record StartConversationInput(string RecipientUserId, string Body, string? ContextType = null, int? ContextId = null);
public sealed record ServiceConversationInput(string ContextType, int ContextId);
public sealed record ConversationSummary(int Id, string OtherUserId, string OtherUserName, string? OtherProfileImageUrl,
    string LastMessage, DateTime LastMessageAt, int UnreadCount, string? ContextType = null, int? ContextId = null, string? ContextLabel = null, bool IsOpen = true);
public sealed record DirectMessageItem(int Id, string SenderUserId, string SenderName, string Body, DateTime SentAt, DateTime? ReadAt);
public sealed record ConversationDetails(ConversationSummary Conversation, IReadOnlyList<DirectMessageItem> Messages);
public sealed record UnreadMessageCount(int Count);
public sealed record MessagingResult(ConversationSummary? Item, string? Error, bool Forbidden = false, bool NotFound = false)
{
    public bool Succeeded => Item is not null;
}

public interface IMessagingService
{
    Task<IReadOnlyList<ConversationSummary>> GetConversationsAsync(string userId, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(string userId, CancellationToken ct = default);
    Task<ConversationDetails?> GetConversationAsync(int id, string userId, CancellationToken ct = default);
    Task<MessagingResult> StartConversationAsync(string userId, string recipientUserId, string body, string? contextType = null, int? contextId = null, CancellationToken ct = default);
    Task<MessagingResult> GetOrCreateServiceConversationAsync(string userId, ServiceConversationInput input, CancellationToken ct = default);
    Task<MessagingResult> SendAsync(int conversationId, string userId, string body, CancellationToken ct = default);
    Task<bool> MarkReadAsync(int conversationId, string userId, CancellationToken ct = default);
}
