using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.Messaging;

public sealed class MessagingService(ApplicationDbContext db) : IMessagingService
{
    public Task<int> GetUnreadCountAsync(string userId, CancellationToken ct = default) =>
        db.DirectMessages.CountAsync(message => message.ReadAt == null && message.SenderUserId != userId
            && db.DirectConversations.Any(conversation => conversation.DirectConversationId == message.DirectConversationId
                && (conversation.ParticipantOneUserId == userId || conversation.ParticipantTwoUserId == userId)), ct);

    public async Task<IReadOnlyList<ConversationSummary>> GetConversationsAsync(string userId, CancellationToken ct = default)
    {
        var conversations = await db.DirectConversations.AsNoTracking()
            .Where(x => x.ParticipantOneUserId == userId || x.ParticipantTwoUserId == userId)
            .OrderByDescending(x => x.LastMessageAt).ToListAsync(ct);
        var result = new List<ConversationSummary>(conversations.Count);
        foreach (var conversation in conversations)
        {
            var otherId = conversation.ParticipantOneUserId == userId ? conversation.ParticipantTwoUserId : conversation.ParticipantOneUserId;
            var profile = await db.StudentProfiles.AsNoTracking().Where(x => x.UserId == otherId)
                .Select(x => new { x.FirstName, x.LastName, x.ProfileImageUrl }).SingleOrDefaultAsync(ct);
            var lastMessage = await db.DirectMessages.AsNoTracking().Where(x => x.DirectConversationId == conversation.DirectConversationId)
                .OrderByDescending(x => x.SentAt).Select(x => x.Body).FirstOrDefaultAsync(ct) ?? string.Empty;
            var unread = await db.DirectMessages.CountAsync(x => x.DirectConversationId == conversation.DirectConversationId && x.SenderUserId != userId && x.ReadAt == null, ct);
            result.Add(new(conversation.DirectConversationId, otherId, profile is null ? "CampusConnect student" : $"{profile.FirstName} {profile.LastName}",
                profile?.ProfileImageUrl, lastMessage, conversation.LastMessageAt, unread,
                conversation.ContextType, conversation.ContextId, conversation.ContextLabel));
        }
        return result;
    }

    public async Task<ConversationDetails?> GetConversationAsync(int id, string userId, CancellationToken ct = default)
    {
        var conversation = await db.DirectConversations.AsNoTracking().SingleOrDefaultAsync(x => x.DirectConversationId == id
            && (x.ParticipantOneUserId == userId || x.ParticipantTwoUserId == userId), ct);
        if (conversation is null) return null;
        var summaries = await GetConversationsAsync(userId, ct);
        var summary = summaries.SingleOrDefault(x => x.Id == id);
        if (summary is null) return null;
        var messages = await (from message in db.DirectMessages.AsNoTracking()
                              join profile in db.StudentProfiles.AsNoTracking() on message.SenderUserId equals profile.UserId
                              where message.DirectConversationId == id
                              orderby message.SentAt
                              select new DirectMessageItem(message.DirectMessageId, message.SenderUserId,
                                  profile.FirstName + " " + profile.LastName, message.Body, message.SentAt, message.ReadAt))
            .ToListAsync(ct);
        return new(summary, messages);
    }

    public async Task<MessagingResult> StartConversationAsync(string userId, string recipientUserId, string body,
        string? contextType = null, int? contextId = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(recipientUserId) || recipientUserId == userId) return new(null, "Choose another student to message.");
        if (!await IsVerifiedAsync(userId, ct)) return new(null, "Approved student verification is required to send messages.", Forbidden: true);
        if (!await IsVerifiedAsync(recipientUserId, ct) || !await db.StudentProfiles.AnyAsync(x => x.UserId == recipientUserId, ct))
            return new(null, "Messages can only be sent to verified students with a profile.", NotFound: true);
        var cleanBody = ValidateBody(body);
        if (cleanBody is null) return new(null, "A message must be between 1 and 4,000 characters.");
        var one = string.CompareOrdinal(userId, recipientUserId) < 0 ? userId : recipientUserId;
        var two = one == userId ? recipientUserId : userId;
        string? contextLabel = null;
        if (!string.IsNullOrWhiteSpace(contextType))
        {
            var context = contextType.Trim().ToLowerInvariant();
            if (contextId is null || context is not ("tutoring" or "resource" or "purchase"))
                return new(null, "Choose a valid tutoring, marketplace, or borrow/rent request.");
            if (context == "tutoring")
            {
                var session = await db.TutorSessionRequests.AsNoTracking().SingleOrDefaultAsync(x =>
                    x.TutorSessionRequestId == contextId && x.Status == TutorSessionRequestStatus.Accepted
                    && (x.TutorUserId == userId && x.StudentUserId == recipientUserId
                        || x.StudentUserId == userId && x.TutorUserId == recipientUserId), ct);
                if (session is null) return new(null, "Only students in an accepted tutoring session can start its conversation.", Forbidden: true);
                contextLabel = $"Tutoring · {session.Subject}";
            }
            else if (context == "resource")
            {
                var request = await (from resource in db.ResourceRequests.AsNoTracking()
                    join listing in db.MarketplaceListings.AsNoTracking() on resource.MarketplaceListingId equals listing.MarketplaceListingId
                    where resource.ResourceRequestId == contextId && resource.Status == ResourceRequestStatus.Accepted
                        && (resource.RequesterUserId == userId && listing.SellerUserId == recipientUserId
                            || resource.RequesterUserId == recipientUserId && listing.SellerUserId == userId)
                    select new { listing.Title, resource.Kind }).SingleOrDefaultAsync(ct);
                if (request is null) return new(null, "Only students in an accepted borrow/rent request can start its conversation.", Forbidden: true);
                contextLabel = $"{request.Kind} · {request.Title}";
            }
            else
            {
                var purchase = await db.MarketplacePurchases.AsNoTracking().SingleOrDefaultAsync(x =>
                    x.MarketplacePurchaseId == contextId && x.Status == MarketplacePurchaseStatus.Accepted
                    && (x.BuyerUserId == userId && x.SellerUserId == recipientUserId
                        || x.SellerUserId == userId && x.BuyerUserId == recipientUserId), ct);
                if (purchase is null) return new(null, "Only the buyer and seller of an accepted purchase can start its conversation.", Forbidden: true);
                var title = await db.MarketplaceListings.AsNoTracking().Where(x => x.MarketplaceListingId == purchase.MarketplaceListingId)
                    .Select(x => x.Title).SingleAsync(ct);
                contextLabel = $"Marketplace · {title}";
            }
            contextType = context;
        }
        else if (contextId is not null) return new(null, "Choose a service for this conversation.");
        var conversation = await db.DirectConversations.SingleOrDefaultAsync(x => x.ParticipantOneUserId == one
            && x.ParticipantTwoUserId == two && x.ContextType == contextType && x.ContextId == contextId, ct);
        if (conversation is null)
        {
            conversation = new DirectConversation { ParticipantOneUserId = one, ParticipantTwoUserId = two,
                LastMessageAt = DateTime.UtcNow, ContextType = contextType, ContextId = contextId, ContextLabel = contextLabel };
            db.DirectConversations.Add(conversation);
            await db.SaveChangesAsync(ct);
        }
        return await AddMessageAsync(conversation, userId, recipientUserId, cleanBody, ct);
    }

    public async Task<MessagingResult> SendAsync(int conversationId, string userId, string body, CancellationToken ct = default)
    {
        if (!await IsVerifiedAsync(userId, ct)) return new(null, "Approved student verification is required to send messages.", Forbidden: true);
        var conversation = await db.DirectConversations.SingleOrDefaultAsync(x => x.DirectConversationId == conversationId
            && (x.ParticipantOneUserId == userId || x.ParticipantTwoUserId == userId), ct);
        if (conversation is null) return new(null, "Conversation not found.", NotFound: true);
        var cleanBody = ValidateBody(body);
        if (cleanBody is null) return new(null, "A message must be between 1 and 4,000 characters.");
        var recipientId = conversation.ParticipantOneUserId == userId ? conversation.ParticipantTwoUserId : conversation.ParticipantOneUserId;
        return await AddMessageAsync(conversation, userId, recipientId, cleanBody, ct);
    }

    public async Task<bool> MarkReadAsync(int conversationId, string userId, CancellationToken ct = default)
    {
        var conversation = await db.DirectConversations.SingleOrDefaultAsync(x => x.DirectConversationId == conversationId
            && (x.ParticipantOneUserId == userId || x.ParticipantTwoUserId == userId), ct);
        if (conversation is null) return false;
        var now = DateTime.UtcNow;
        await db.DirectMessages.Where(x => x.DirectConversationId == conversationId && x.SenderUserId != userId && x.ReadAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.ReadAt, now), ct);
        await db.UserNotifications.Where(x => x.UserId == userId && x.Type == UserNotificationType.Message && x.TargetUrl == $"/messages/{conversationId}" && x.ReadAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.ReadAt, now), ct);
        return true;
    }

    private async Task<MessagingResult> AddMessageAsync(DirectConversation conversation, string senderId, string recipientId, string body, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        conversation.LastMessageAt = now;
        db.DirectMessages.Add(new DirectMessage { Conversation = conversation, SenderUserId = senderId, Body = body, SentAt = now });
        var sender = await db.StudentProfiles.AsNoTracking().Where(x => x.UserId == senderId)
            .Select(x => x.FirstName + " " + x.LastName).SingleOrDefaultAsync(ct) ?? "A student";
        await db.SaveChangesAsync(ct);
        var item = (await GetConversationsAsync(senderId, ct)).Single(x => x.Id == conversation.DirectConversationId);
        return new(item, null);
    }

    private Task<bool> IsVerifiedAsync(string userId, CancellationToken ct) =>
        db.StudentVerifications.AnyAsync(x => x.UserId == userId && x.Status == StudentVerificationStatus.Approved, ct);

    private static string? ValidateBody(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return null;
        var value = body.Trim();
        return value.Length is > 0 and <= 4000 ? value : null;
    }
}
