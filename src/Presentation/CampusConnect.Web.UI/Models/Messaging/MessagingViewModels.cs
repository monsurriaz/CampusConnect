using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.UI.Models.Messaging;

public sealed record ConversationApiItem(int Id, string OtherUserId, string OtherUserName, string? OtherProfileImageUrl,
    string LastMessage, DateTime LastMessageAt, int UnreadCount, string? ContextType = null, int? ContextId = null, string? ContextLabel = null, bool IsOpen = true);
public sealed record MessageApiItem(int Id, string SenderUserId, string SenderName, string Body, DateTime SentAt, DateTime? ReadAt);
public sealed record ConversationDetailsApiItem(ConversationApiItem Conversation, IReadOnlyList<MessageApiItem> Messages);
public sealed record ConversationListViewModel(IReadOnlyList<ConversationApiItem> Conversations, string? ErrorMessage);
public sealed record ConversationPageViewModel(ConversationApiItem Conversation, IReadOnlyList<MessageApiItem> Messages,
    string CurrentUserId, string? ErrorMessage = null);

public sealed class ComposeMessageViewModel
{
    [Required, StringLength(450)] public string RecipientUserId { get; set; } = string.Empty;
    public string? RecipientName { get; set; }
    public string? ContextType { get; set; }
    public int? ContextId { get; set; }
    public string? ContextLabel { get; set; }
    [Required, StringLength(4000, MinimumLength = 1)] public string Body { get; set; } = string.Empty;
}
public sealed record StartConversationApiInput(string RecipientUserId, string Body, string? ContextType = null, int? ContextId = null);
public sealed record SendMessageApiInput(string Body);
public sealed record MessageReadApiItem(bool Updated);
public sealed record UnreadMessageCountApiItem(int Count);
