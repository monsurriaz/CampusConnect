using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Students;
using CampusConnect.Facade.Notifications;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.Tutoring;

public sealed class TutorSessionService(ApplicationDbContext dbContext, IUserNotificationService notifications) : ITutorSessionService
{
    public Task<IReadOnlyList<TutorSessionRequestItem>> GetMineAsync(string studentUserId, CancellationToken cancellationToken = default) =>
        LoadListAsync(studentUserId, student: true, cancellationToken);

    public Task<IReadOnlyList<TutorSessionRequestItem>> GetInboxAsync(string tutorUserId, CancellationToken cancellationToken = default) =>
        LoadListAsync(tutorUserId, student: false, cancellationToken);

    public async Task<TutorSessionOperationResult> CreateAsync(
        int tutorOfferId, string studentUserId, CreateTutorSessionInput input,
        CancellationToken cancellationToken = default)
    {
        var offer = await dbContext.TutorOffers.AsNoTracking().SingleOrDefaultAsync(x => x.TutorOfferId == tutorOfferId
            && x.Status == TutorOfferStatus.Approved && x.IsActive, cancellationToken);
        if (offer is null) return new(null, "This tutoring offer is not available for requests.", NotFound: true);
        var tutorUserId = offer.UserId;
        if (tutorUserId == studentUserId)
            return new(null, "You cannot request a session with yourself.", Forbidden: true);
        if (input.RequestedFor <= DateTimeOffset.UtcNow)
            return new(null, "Choose a future date and time for the session.");
        if (!await IsVerifiedAsync(studentUserId, cancellationToken))
            return new(null, "Only verified students can request tutoring sessions.", Forbidden: true);

        if (!await IsVerifiedAsync(tutorUserId, cancellationToken))
            return new(null, "This tutor is not currently available for session requests.", NotFound: true);

        var subject = input.Subject?.Trim();
        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 120)
            return new(null, "Enter a subject of 1 to 120 characters.");
        if (input.Message?.Length > 1000)
            return new(null, "Keep your message under 1,000 characters.");

        var request = new TutorSessionRequest
        {
            TutorOfferId = tutorOfferId,
            TutorUserId = tutorUserId,
            StudentUserId = studentUserId,
            Subject = subject,
            RequestedFor = input.RequestedFor.ToUniversalTime(),
            Message = string.IsNullOrWhiteSpace(input.Message) ? null : input.Message.Trim()
        };
        dbContext.TutorSessionRequests.Add(request);
        notifications.Add(tutorUserId, UserNotificationType.TutorSessionRequest, "New tutoring session request",
            $"A student requested a session for {subject}.", "/tutors/inbox");
        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadResultAsync(request.TutorSessionRequestId, cancellationToken);
    }

    public async Task<TutorSessionOperationResult> RespondAsync(
        int requestId, string tutorUserId, bool accept, string? decisionNote,
        CancellationToken cancellationToken = default)
    {
        var request = await dbContext.TutorSessionRequests.SingleOrDefaultAsync(
            item => item.TutorSessionRequestId == requestId, cancellationToken);
        if (request is null) return new(null, "The tutoring request could not be found.", NotFound: true);
        if (request.TutorUserId != tutorUserId)
            return new(null, "Only the selected tutor can respond to this request.", Forbidden: true);
        if (request.Status != TutorSessionRequestStatus.Pending)
            return new(null, "This request has already been answered.");

        if (accept)
        {
            var requestedStart = request.RequestedFor.AddHours(-1);
            var requestedEnd = request.RequestedFor.AddHours(1);
            var conflict = await dbContext.TutorSessionRequests.AnyAsync(other =>
                other.TutorUserId == tutorUserId
                && other.TutorSessionRequestId != requestId
                && other.Status == TutorSessionRequestStatus.Accepted
                && other.RequestedFor > requestedStart
                && other.RequestedFor < requestedEnd,
                cancellationToken);
            if (conflict) return new(null, "This tutor already has an accepted session during that hour.");
        }

        request.Status = accept ? TutorSessionRequestStatus.Accepted : TutorSessionRequestStatus.Declined;
        request.DecisionNote = string.IsNullOrWhiteSpace(decisionNote) ? null : decisionNote.Trim();
        request.RespondedAt = DateTime.UtcNow;
        notifications.Add(request.StudentUserId, UserNotificationType.TutorSessionRequest,
            accept ? "Your tutoring request was accepted" : "Your tutoring request was declined",
            $"Session for {request.Subject} · {request.Status}.", "/tutors/requests");
        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadResultAsync(requestId, cancellationToken);
    }

    public async Task<TutorSessionOperationResult> CompleteAsync(
        int requestId, string tutorUserId, CancellationToken cancellationToken = default)
    {
        var request = await dbContext.TutorSessionRequests.SingleOrDefaultAsync(
            item => item.TutorSessionRequestId == requestId, cancellationToken);
        if (request is null) return new(null, "The tutoring request could not be found.", NotFound: true);
        if (request.TutorUserId != tutorUserId)
            return new(null, "Only the tutor can complete this session.", Forbidden: true);
        if (request.Status != TutorSessionRequestStatus.Accepted)
            return new(null, "Only accepted sessions can be marked complete.");
        if (request.RequestedFor.AddHours(1) > DateTimeOffset.UtcNow)
            return new(null, "This session can be completed after its scheduled hour has ended.");

        request.Status = TutorSessionRequestStatus.Completed;
        request.RespondedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadResultAsync(requestId, cancellationToken);
    }

    private async Task<IReadOnlyList<TutorSessionRequestItem>> LoadListAsync(
        string userId, bool student, CancellationToken cancellationToken)
    {
        var query =
            from request in dbContext.TutorSessionRequests.AsNoTracking()
            join tutor in dbContext.StudentProfiles.AsNoTracking() on request.TutorUserId equals tutor.UserId
            join learner in dbContext.StudentProfiles.AsNoTracking() on request.StudentUserId equals learner.UserId
            where student ? request.StudentUserId == userId : request.TutorUserId == userId
            orderby request.Status, request.RequestedFor descending
            select new TutorSessionRequestItem(
                request.TutorSessionRequestId, request.TutorOfferId, request.TutorUserId,
                tutor.FirstName + " " + tutor.LastName, request.StudentUserId,
                learner.FirstName + " " + learner.LastName, request.Subject,
                request.RequestedFor, request.Message, request.Status,
                request.DecisionNote, request.CreatedAt, request.RespondedAt);
        return await query.ToListAsync(cancellationToken);
    }

    private async Task<TutorSessionOperationResult> LoadResultAsync(int requestId, CancellationToken cancellationToken)
    {
        var items = await LoadListByIdAsync(requestId, cancellationToken);
        return items is null
            ? new(null, "The tutoring request could not be loaded.", NotFound: true)
            : new(items, null);
    }

    private async Task<TutorSessionRequestItem?> LoadListByIdAsync(int requestId, CancellationToken cancellationToken) =>
        await (from request in dbContext.TutorSessionRequests.AsNoTracking()
               join tutor in dbContext.StudentProfiles.AsNoTracking() on request.TutorUserId equals tutor.UserId
               join learner in dbContext.StudentProfiles.AsNoTracking() on request.StudentUserId equals learner.UserId
               where request.TutorSessionRequestId == requestId
               select new TutorSessionRequestItem(
                   request.TutorSessionRequestId, request.TutorOfferId, request.TutorUserId,
                   tutor.FirstName + " " + tutor.LastName, request.StudentUserId,
                   learner.FirstName + " " + learner.LastName, request.Subject,
                   request.RequestedFor, request.Message, request.Status,
                   request.DecisionNote, request.CreatedAt, request.RespondedAt))
            .SingleOrDefaultAsync(cancellationToken);

    private Task<bool> IsVerifiedAsync(string userId, CancellationToken cancellationToken) =>
        dbContext.StudentVerifications.AnyAsync(item =>
            item.UserId == userId && item.Status == StudentVerificationStatus.Approved,
            cancellationToken);
}
