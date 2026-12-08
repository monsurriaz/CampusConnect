using CampusConnect.Entities.Common;

namespace CampusConnect.Entities.Students;

public sealed class DirectConversation : BaseEntity
{
    public int DirectConversationId { get; set; }
    public string ParticipantOneUserId { get; set; } = string.Empty;
    public string ParticipantTwoUserId { get; set; } = string.Empty;
    public DateTime LastMessageAt { get; set; }
    public ICollection<DirectMessage> Messages { get; set; } = new List<DirectMessage>();
}
