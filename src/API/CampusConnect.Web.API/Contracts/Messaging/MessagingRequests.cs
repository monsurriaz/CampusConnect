using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.API.Contracts.Messaging;

public sealed record StartConversationRequest(
    [Required, StringLength(450)] string RecipientUserId,
    [Required, StringLength(4000, MinimumLength = 1)] string Body,
    string? ContextType = null,
    int? ContextId = null);
public sealed record OpenServiceConversationRequest([Required, StringLength(40)] string ContextType, [Range(1, int.MaxValue)] int ContextId);

public sealed record SendMessageRequest([Required, StringLength(4000, MinimumLength = 1)] string Body);

public sealed record ConversationResponse(int Id, string OtherUserId, string OtherUserName, string? OtherProfileImageUrl,
    string LastMessage, DateTime LastMessageAt, int UnreadCount, string? ContextType = null, int? ContextId = null, string? ContextLabel = null, bool IsOpen = true);

public sealed record MessageResponse(int Id, string SenderUserId, string SenderName, string Body, DateTime SentAt, DateTime? ReadAt);

public sealed record ConversationDetailsResponse(ConversationResponse Conversation, IReadOnlyList<MessageResponse> Messages);
public sealed record MessageReadResponse(bool Updated);
public sealed record UnreadMessageCountResponse(int Count);
