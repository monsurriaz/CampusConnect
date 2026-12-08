using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Students;
using CampusConnect.Facade.Notifications;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.Collaborations;

public sealed class CollaborationChatService(ApplicationDbContext db, IUserNotificationService notifications) : ICollaborationChatService
{
    public async Task<CollaborationChatResult> GetMessagesAsync(int opportunityId, string userId, CancellationToken ct = default)
    {
        if (!await IsMemberAsync(opportunityId, userId, ct)) return new([], "Only the creator and accepted collaborators can use this group chat.", NotFound: !await db.CollaborationOpportunities.AnyAsync(x => x.CollaborationOpportunityId == opportunityId, ct), Forbidden: true);
        var messages = await (from message in db.CollaborationMessages.AsNoTracking()
                              join profile in db.StudentProfiles.AsNoTracking() on message.AuthorUserId equals profile.UserId
                              where message.CollaborationOpportunityId == opportunityId
                              orderby message.CreatedAt descending, message.CollaborationMessageId descending
                              select new CollaborationChatMessage(message.CollaborationMessageId, message.CollaborationOpportunityId,
                                  message.AuthorUserId, profile.FirstName + " " + profile.LastName, message.Body, message.CreatedAt))
            .Take(200).ToListAsync(ct);
        messages.Reverse();
        return new(messages);
    }

    public async Task<CollaborationChatOperation> SendAsync(int opportunityId, string userId, string body, CancellationToken ct = default)
    {
        if (!await IsMemberAsync(opportunityId, userId, ct)) return new(null, "Only the creator and accepted collaborators can use this group chat.", NotFound: !await db.CollaborationOpportunities.AnyAsync(x => x.CollaborationOpportunityId == opportunityId, ct), Forbidden: true);
        if (string.IsNullOrWhiteSpace(body) || body.Trim().Length > 2000) return new(null, "Write a message of 1–2,000 characters.");
        var message = new CollaborationMessage { CollaborationOpportunityId = opportunityId, AuthorUserId = userId, Body = body.Trim() };
        db.CollaborationMessages.Add(message);
        var opportunity = await db.CollaborationOpportunities.AsNoTracking().SingleAsync(x => x.CollaborationOpportunityId == opportunityId, ct);
        var recipients = await db.CollaborationApplications.AsNoTracking()
            .Where(x => x.CollaborationOpportunityId == opportunityId && x.Status == CollaborationApplicationStatus.Accepted)
            .Select(x => x.ApplicantUserId).Distinct().ToListAsync(ct);
        recipients.Add(opportunity.CreatorUserId);
        foreach (var recipient in recipients.Distinct().Where(x => x != userId))
            notifications.Add(recipient, UserNotificationType.CollaborationMessage, "New collaboration message",
                "A member posted in your group conversation.", $"/collaborations/{opportunityId}");
        await db.SaveChangesAsync(ct);
        var saved = await (from savedMessage in db.CollaborationMessages.AsNoTracking()
                           join profile in db.StudentProfiles.AsNoTracking() on savedMessage.AuthorUserId equals profile.UserId
                           where savedMessage.CollaborationMessageId == message.CollaborationMessageId
                           select new CollaborationChatMessage(savedMessage.CollaborationMessageId,
                               savedMessage.CollaborationOpportunityId, savedMessage.AuthorUserId,
                               profile.FirstName + " " + profile.LastName, savedMessage.Body, savedMessage.CreatedAt))
            .SingleAsync(ct);
        return new(saved);
    }

    private async Task<bool> IsMemberAsync(int opportunityId, string userId, CancellationToken ct)
    {
        if (await db.CollaborationOpportunities.AnyAsync(x => x.CollaborationOpportunityId == opportunityId && x.CreatorUserId == userId, ct)) return true;
        return await db.CollaborationApplications.AnyAsync(x => x.CollaborationOpportunityId == opportunityId
            && x.ApplicantUserId == userId && x.Status == CollaborationApplicationStatus.Accepted, ct);
    }
}
