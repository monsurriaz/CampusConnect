using System.Data;
using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Students;
using CampusConnect.Facade.Notifications;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.Collaborations;

public sealed class CollaborationService(ApplicationDbContext dbContext, IUserNotificationService notifications) : ICollaborationService
{
    public async Task<IReadOnlyList<CollaborationItem>> BrowseAsync(
        string? search, CollaborationKind? kind, string userId,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CollaborationOpportunities.AsNoTracking()
            .Where(item => item.Status == CollaborationStatus.Open || item.Status == CollaborationStatus.Full);
        if (kind.HasValue) query = query.Where(item => item.Kind == kind.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.Title.Contains(term)
                || item.Topic.Contains(term)
                || item.Description.Contains(term)
                || (item.RequiredSkills != null && item.RequiredSkills.Contains(term)));
        }
        query = query.OrderBy(item => item.Status).ThenByDescending(item => item.CreatedAt);
        return await ProjectItems(query, userId).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CollaborationItem>> GetMineAsync(
        string userId, CancellationToken cancellationToken = default) =>
        await ProjectItems(dbContext.CollaborationOpportunities.AsNoTracking()
            .Where(item => item.CreatorUserId == userId
                || dbContext.CollaborationApplications.Any(application =>
                    application.CollaborationOpportunityId == item.CollaborationOpportunityId && application.ApplicantUserId == userId))
            .OrderByDescending(item => item.CreatedAt), userId)
            .ToListAsync(cancellationToken);

    public Task<CollaborationItem?> GetAsync(int id, string userId, CancellationToken cancellationToken = default) =>
        ProjectItems(dbContext.CollaborationOpportunities.AsNoTracking()
            .Where(item => item.CollaborationOpportunityId == id
                && (item.Status != CollaborationStatus.Closed
                || item.CreatorUserId == userId
                || dbContext.CollaborationApplications.Any(application =>
                    application.CollaborationOpportunityId == item.CollaborationOpportunityId && application.ApplicantUserId == userId))), userId)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<CollaborationOperationResult> CreateAsync(
        string userId, CreateCollaborationInput input, CancellationToken cancellationToken = default)
    {
        if (!await IsVerifiedAsync(userId, cancellationToken))
            return new(null, "Only verified students can create study groups or project opportunities.", Forbidden: true);
        if (!Enum.IsDefined(input.Kind)) return new(null, "Choose a valid collaboration type.");
        var title = input.Title?.Trim();
        var topic = input.Topic?.Trim();
        var description = input.Description?.Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length is < 4 or > 120)
            return new(null, "The title must be between 4 and 120 characters.");
        if (string.IsNullOrWhiteSpace(topic) || topic.Length is < 2 or > 120)
            return new(null, "The topic must be between 2 and 120 characters.");
        if (string.IsNullOrWhiteSpace(description) || description.Length is < 10 or > 3000)
            return new(null, "The description must be between 10 and 3,000 characters.");
        if (input.RequiredSkills?.Length > 500 || input.Schedule?.Length > 300)
            return new(null, "Required skills or schedule exceed the allowed length.");
        if (input.MaximumMembers is < 2 or > 50)
            return new(null, "Choose a group size between 2 and 50, including yourself.");

        var opportunity = new CollaborationOpportunity
        {
            CreatorUserId = userId,
            Kind = input.Kind,
            Title = title,
            Topic = topic,
            Description = description,
            RequiredSkills = Clean(input.RequiredSkills),
            Schedule = Clean(input.Schedule),
            MaximumMembers = input.MaximumMembers,
            Status = CollaborationStatus.Open
        };
        dbContext.CollaborationOpportunities.Add(opportunity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadResultAsync(opportunity.CollaborationOpportunityId, userId, cancellationToken);
    }

    public async Task<CollaborationOperationResult> UpdateAsync(
        int opportunityId, string ownerUserId, UpdateCollaborationInput input,
        CancellationToken cancellationToken = default)
    {
        if (!await IsVerifiedAsync(ownerUserId, cancellationToken))
            return new(null, "Only verified students can edit a study group or project opportunity.", Forbidden: true);
        var opportunity = await dbContext.CollaborationOpportunities.SingleOrDefaultAsync(
            item => item.CollaborationOpportunityId == opportunityId, cancellationToken);
        if (opportunity is null) return new(null, "This collaboration could not be found.", NotFound: true);
        if (opportunity.CreatorUserId != ownerUserId)
            return new(null, "Only the creator can edit this collaboration.", Forbidden: true);
        if (!Enum.IsDefined(input.Kind)) return new(null, "Choose a valid collaboration type.");
        var title = input.Title?.Trim();
        var topic = input.Topic?.Trim();
        var description = input.Description?.Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length is < 4 or > 120)
            return new(null, "The title must be between 4 and 120 characters.");
        if (string.IsNullOrWhiteSpace(topic) || topic.Length is < 2 or > 120)
            return new(null, "The topic must be between 2 and 120 characters.");
        if (string.IsNullOrWhiteSpace(description) || description.Length is < 10 or > 3000)
            return new(null, "The description must be between 10 and 3,000 characters.");
        if (input.RequiredSkills?.Length > 500 || input.Schedule?.Length > 300)
            return new(null, "Required skills or schedule exceed the allowed length.");
        if (input.MaximumMembers is < 2 or > 50)
            return new(null, "Choose a group size between 2 and 50, including yourself.");
        var acceptedMembers = await dbContext.CollaborationApplications.CountAsync(application =>
            application.CollaborationOpportunityId == opportunityId
                && application.Status == CollaborationApplicationStatus.Accepted, cancellationToken) + 1;
        if (input.MaximumMembers < acceptedMembers)
            return new(null, $"This group already has {acceptedMembers} members. The limit cannot be set below that number.");

        opportunity.Kind = input.Kind;
        opportunity.Title = title!;
        opportunity.Topic = topic!;
        opportunity.Description = description!;
        opportunity.RequiredSkills = Clean(input.RequiredSkills);
        opportunity.Schedule = Clean(input.Schedule);
        opportunity.MaximumMembers = input.MaximumMembers;
        if (opportunity.Status != CollaborationStatus.Closed)
            opportunity.Status = acceptedMembers >= input.MaximumMembers ? CollaborationStatus.Full : CollaborationStatus.Open;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadResultAsync(opportunityId, ownerUserId, cancellationToken);
    }

    public async Task<CollaborationOperationResult> ApplyAsync(
        int opportunityId, string userId, string message, CancellationToken cancellationToken = default)
    {
        if (!await IsVerifiedAsync(userId, cancellationToken))
            return new(null, "Only verified students can apply to join a collaboration.", Forbidden: true);
        var opportunity = await dbContext.CollaborationOpportunities.SingleOrDefaultAsync(
            item => item.CollaborationOpportunityId == opportunityId, cancellationToken);
        if (opportunity is null) return new(null, "This collaboration could not be found.", NotFound: true);
        if (opportunity.CreatorUserId == userId)
            return new(null, "You already belong to the collaboration you created.", Forbidden: true);
        if (opportunity.Status != CollaborationStatus.Open)
            return new(null, "This collaboration is no longer accepting applications.");
        if (string.IsNullOrWhiteSpace(message) || message.Trim().Length is < 10 or > 1000)
            return new(null, "Add a message between 10 and 1,000 characters explaining why you want to join.");
        var exists = await dbContext.CollaborationApplications.AnyAsync(application =>
            application.CollaborationOpportunityId == opportunityId && application.ApplicantUserId == userId,
            cancellationToken);
        if (exists) return new(null, "You have already applied to this collaboration.");
        var acceptedCount = await dbContext.CollaborationApplications.CountAsync(application =>
            application.CollaborationOpportunityId == opportunityId
                && application.Status == CollaborationApplicationStatus.Accepted,
            cancellationToken);
        if (acceptedCount + 1 >= opportunity.MaximumMembers)
        {
            opportunity.Status = CollaborationStatus.Full;
            await dbContext.SaveChangesAsync(cancellationToken);
            return new(null, "This collaboration has reached its member limit.");
        }

        dbContext.CollaborationApplications.Add(new CollaborationApplication
        {
            CollaborationOpportunityId = opportunityId,
            ApplicantUserId = userId,
            Message = message.Trim()
        });
        notifications.Add(opportunity.CreatorUserId, UserNotificationType.CollaborationApplication, "New study group application",
            $"A student applied to {opportunity.Title}.", "/collaborations/mine");
        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadResultAsync(opportunityId, userId, cancellationToken);
    }

    public async Task<CollaborationApplicationsResult> GetApplicationsAsync(
        int opportunityId, string ownerUserId, CancellationToken cancellationToken = default)
    {
        var opportunity = await dbContext.CollaborationOpportunities.AsNoTracking()
            .SingleOrDefaultAsync(item => item.CollaborationOpportunityId == opportunityId, cancellationToken);
        if (opportunity is null) return new([], "This collaboration could not be found.", NotFound: true);
        if (opportunity.CreatorUserId != ownerUserId)
            return new([], "Only the creator can review its applications.", Forbidden: true);
        var applications = await (
            from application in dbContext.CollaborationApplications.AsNoTracking()
            join profile in dbContext.StudentProfiles.AsNoTracking()
                on application.ApplicantUserId equals profile.UserId
            where application.CollaborationOpportunityId == opportunityId
            orderby application.Status, application.CreatedAt descending
            select new CollaborationApplicationItem(
                application.CollaborationApplicationId,
                application.CollaborationOpportunityId,
                application.ApplicantUserId,
                profile.FirstName + " " + profile.LastName,
                application.Message,
                application.Status,
                application.DecisionNote,
                application.CreatedAt,
                application.RespondedAt))
            .ToListAsync(cancellationToken);
        return new(applications);
    }

    public async Task<CollaborationOperationResult> DecideAsync(
        int applicationId, string ownerUserId, bool accept, string? decisionNote,
        CancellationToken cancellationToken = default)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        var outcome = await strategy.ExecuteAsync<int, DecisionOutcome>(
            applicationId,
            async (_, currentApplicationId, operationCancellationToken) =>
            {
                // The retry strategy can rerun this delegate. Start each attempt with a clean
                // change tracker so rolled-back entity/notification changes aren't replayed.
                dbContext.ChangeTracker.Clear();
                await using var transaction = await dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable, operationCancellationToken);
                var application = await dbContext.CollaborationApplications.SingleOrDefaultAsync(
                    item => item.CollaborationApplicationId == currentApplicationId, operationCancellationToken);
                if (application is null)
                {
                    await transaction.RollbackAsync(operationCancellationToken);
                    return new(new(null, "This application could not be found.", NotFound: true), null);
                }
                var opportunity = await dbContext.CollaborationOpportunities.SingleOrDefaultAsync(
                    item => item.CollaborationOpportunityId == application.CollaborationOpportunityId,
                    operationCancellationToken);
                if (opportunity is null || opportunity.CreatorUserId != ownerUserId)
                {
                    await transaction.RollbackAsync(operationCancellationToken);
                    return new(new(null, "Only the creator can decide this application.", Forbidden: true), null);
                }
                if (application.Status != CollaborationApplicationStatus.Pending)
                {
                    await transaction.RollbackAsync(operationCancellationToken);
                    return new(new(null, "This application has already been reviewed."), null);
                }
                if (accept)
                {
                    if (opportunity.Status != CollaborationStatus.Open)
                    {
                        await transaction.RollbackAsync(operationCancellationToken);
                        return new(new(null, "This collaboration is no longer open for new members."), null);
                    }
                    var acceptedCount = await dbContext.CollaborationApplications.CountAsync(item =>
                        item.CollaborationOpportunityId == opportunity.CollaborationOpportunityId
                            && item.Status == CollaborationApplicationStatus.Accepted,
                        operationCancellationToken);
                    if (acceptedCount + 1 >= opportunity.MaximumMembers)
                    {
                        opportunity.Status = CollaborationStatus.Full;
                        await dbContext.SaveChangesAsync(operationCancellationToken);
                        await transaction.CommitAsync(operationCancellationToken);
                        return new(new(null, "The member limit has been reached. This collaboration is now full."), null);
                    }
                }
                application.Status = accept
                    ? CollaborationApplicationStatus.Accepted
                    : CollaborationApplicationStatus.Declined;
                application.DecisionNote = Clean(decisionNote);
                application.RespondedAt = DateTime.UtcNow;
                var newMemberCount = await dbContext.CollaborationApplications.CountAsync(item =>
                    item.CollaborationOpportunityId == opportunity.CollaborationOpportunityId
                        && item.Status == CollaborationApplicationStatus.Accepted,
                    operationCancellationToken) + (accept ? 2 : 1);
                if (accept && newMemberCount >= opportunity.MaximumMembers)
                    opportunity.Status = CollaborationStatus.Full;
                notifications.Add(application.ApplicantUserId, UserNotificationType.CollaborationApplication,
                    accept ? "Your study group application was accepted" : "Your study group application was declined",
                    $"{opportunity.Title} · {application.Status}.", $"/collaborations/{opportunity.CollaborationOpportunityId}");
                await dbContext.SaveChangesAsync(operationCancellationToken);
                await transaction.CommitAsync(operationCancellationToken);
                return new(null, opportunity.CollaborationOpportunityId);
            },
            verifySucceeded: null,
            cancellationToken: cancellationToken);
        return outcome.Result ?? await LoadResultAsync(outcome.OpportunityId!.Value, ownerUserId, cancellationToken);
    }

    public async Task<CollaborationOperationResult> CloseAsync(
        int opportunityId, string ownerUserId, CancellationToken cancellationToken = default)
    {
        var opportunity = await dbContext.CollaborationOpportunities.SingleOrDefaultAsync(
            item => item.CollaborationOpportunityId == opportunityId, cancellationToken);
        if (opportunity is null) return new(null, "This collaboration could not be found.", NotFound: true);
        if (opportunity.CreatorUserId != ownerUserId)
            return new(null, "Only the creator can close this collaboration.", Forbidden: true);
        if (opportunity.Status == CollaborationStatus.Closed)
            return new(null, "This collaboration is already closed.");
        opportunity.Status = CollaborationStatus.Closed;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadResultAsync(opportunityId, ownerUserId, cancellationToken);
    }

    private IQueryable<CollaborationItem> ProjectItems(
        IQueryable<CollaborationOpportunity> opportunities, string viewerId) =>
        from opportunity in opportunities
        join creator in dbContext.StudentProfiles.AsNoTracking()
            on opportunity.CreatorUserId equals creator.UserId
        let memberCount = dbContext.CollaborationApplications.Count(application =>
            application.CollaborationOpportunityId == opportunity.CollaborationOpportunityId
                && application.Status == CollaborationApplicationStatus.Accepted) + 1
        let myStatus = dbContext.CollaborationApplications
            .Where(application => application.CollaborationOpportunityId == opportunity.CollaborationOpportunityId
                && application.ApplicantUserId == viewerId)
            .Select(application => (CollaborationApplicationStatus?)application.Status)
            .FirstOrDefault()
        select new CollaborationItem(
            opportunity.CollaborationOpportunityId,
            opportunity.CreatorUserId,
            creator.FirstName + " " + creator.LastName,
            opportunity.Kind,
            opportunity.Title,
            opportunity.Topic,
            opportunity.Description,
            opportunity.RequiredSkills,
            opportunity.Schedule,
            opportunity.MaximumMembers,
            memberCount,
            opportunity.Status,
            myStatus,
            opportunity.CreatedAt);

    private async Task<CollaborationOperationResult> LoadResultAsync(
        int opportunityId, string viewerId, CancellationToken cancellationToken)
    {
        var item = await GetAsync(opportunityId, viewerId, cancellationToken);
        return item is null
            ? new(null, "This collaboration could not be loaded.", NotFound: true)
            : new(item, null);
    }

    private Task<bool> IsVerifiedAsync(string userId, CancellationToken cancellationToken) =>
        dbContext.StudentVerifications.AnyAsync(item =>
            item.UserId == userId && item.Status == StudentVerificationStatus.Approved,
            cancellationToken);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record DecisionOutcome(CollaborationOperationResult? Result, int? OpportunityId);
}
