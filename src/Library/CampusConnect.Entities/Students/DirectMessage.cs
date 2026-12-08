using CampusConnect.Entities.Common;

namespace CampusConnect.Entities.Students;

public sealed class DirectMessage : BaseEntity
{
    public int DirectMessageId { get; set; }
    public int DirectConversationId { get; set; }
    public string SenderUserId { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public DateTime? ReadAt { get; set; }
    public DirectConversation Conversation { get; set; } = null!;
}
