namespace CampusConnect.Web.API.Contracts.Administration;

public sealed record ServiceConversationReviewItem(int Id, string ContextType, int ContextId, string ContextLabel,
    string ParticipantOneName, string ParticipantTwoName, DateTime LastMessageAt, int MessageCount);
public sealed record ServiceConversationMessageItem(int Id, string SenderUserId, string SenderName, string Body, DateTime SentAt);
public sealed record ReviewServiceConversationRequest(string Reason);
public sealed record ServiceConversationReviewResult(ServiceConversationReviewItem Conversation,
    IReadOnlyList<ServiceConversationMessageItem> Messages, string Reason, DateTime ViewedAtUtc);
public sealed record ServiceConversationAuditItem(long Id, string StaffUserId, string StaffName, int ConversationId,
    string ContextLabel, string Reason, DateTime ViewedAtUtc);
