using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Students;
using CampusConnect.Facade.Notifications;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.CommunityFeed;

public sealed class CommunityFeedService(ApplicationDbContext db, IUserNotificationService notifications) : ICommunityFeedService
{
    public async Task<IReadOnlyList<CommunityPostItem>> BrowseAsync(CommunityPostKind? kind, CommunityFeedSortMode sort, string? viewerUserId = null, CancellationToken ct = default)
    {
        var isVerified = viewerUserId is not null && await IsVerifiedAsync(viewerUserId, ct);
        var connectedAuthorIds = viewerUserId is null
            ? Array.Empty<string>()
            : await db.StudentConnectionRequests.AsNoTracking().Where(x => x.Status == StudentConnectionStatus.Accepted
                    && (x.RequesterUserId == viewerUserId || x.RecipientUserId == viewerUserId))
                .Select(x => x.RequesterUserId == viewerUserId ? x.RecipientUserId : x.RequesterUserId).ToArrayAsync(ct);
        var query = db.CommunityPosts.AsNoTracking().Where(x => x.Status != CommunityPostStatus.Closed && x.Status != CommunityPostStatus.Hidden
            && (x.Visibility == CommunityPostVisibility.Public
                || viewerUserId != null && (x.AuthorUserId == viewerUserId
                    || isVerified && x.Visibility == CommunityPostVisibility.VerifiedStudents
                    || isVerified && x.Visibility == CommunityPostVisibility.Connections && connectedAuthorIds.Contains(x.AuthorUserId))));
        if (kind.HasValue) query = query.Where(x => x.Kind == kind.Value);
        query = sort switch
        {
            CommunityFeedSortMode.LatestActivity => query.OrderByDescending(x => db.CommunityPostReplies
                .Where(reply => reply.CommunityPostId == x.CommunityPostId)
                .Select(reply => (DateTime?)reply.CreatedAt).Max() ?? x.CreatedAt).ThenByDescending(x => x.CreatedAt),
            CommunityFeedSortMode.Relevant => query.OrderByDescending(x => db.CommunityPostReplies.Count(reply => reply.CommunityPostId == x.CommunityPostId))
                .ThenByDescending(x => x.CreatedAt),
            _ => query.OrderByDescending(x => x.CreatedAt)
        };
        return await Project(query, ct);
    }

    public Task<IReadOnlyList<CommunityPostItem>> GetMineAsync(string userId, CancellationToken ct = default) =>
        Project(db.CommunityPosts.AsNoTracking().Where(x => x.AuthorUserId == userId).OrderByDescending(x => x.CreatedAt), ct);

    public async Task<CommunityPostDetails?> GetAsync(int id, string? viewerId, CancellationToken ct = default)
    {
        var entity = await db.CommunityPosts.AsNoTracking().SingleOrDefaultAsync(x => x.CommunityPostId == id, ct);
        if (entity is null || entity.Status == CommunityPostStatus.Hidden && entity.AuthorUserId != viewerId
            || !await CanViewAsync(entity, viewerId, ct)) return null;
        var post = await Project(db.CommunityPosts.AsNoTracking().Where(x => x.CommunityPostId == id), ct);
        if (post.Count == 0) return null;
        var replies = await (from reply in db.CommunityPostReplies.AsNoTracking()
                             join profile in db.StudentProfiles.AsNoTracking() on reply.AuthorUserId equals profile.UserId
                             where reply.CommunityPostId == id
                             orderby reply.CreatedAt
                             select new CommunityReplyItem(reply.CommunityPostReplyId, reply.CommunityPostId,
                                 reply.AuthorUserId, profile.FirstName + " " + profile.LastName,
                                 reply.Body, reply.CreatedAt)).ToListAsync(ct);
        return new(post[0], replies);
    }

    public async Task<CommunityOperationResult> CreateAsync(string userId, CommunityPostInput input, CancellationToken ct = default)
    {
        if (!await IsVerifiedAsync(userId, ct)) return new(null, "Approved student verification is required to post in the campus feed.", Forbidden: true);
        if (!await db.StudentProfiles.AnyAsync(x => x.UserId == userId, ct)) return new(null, "Complete your student profile before posting.");
        if (!Enum.IsDefined(input.Kind) || !Enum.IsDefined(input.Visibility)) return new(null, "Choose a valid post type and visibility.");
        var title = input.Title?.Trim(); var body = input.Body?.Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length is < 4 or > 120) return new(null, "Title must be between 4 and 120 characters.");
        if (string.IsNullOrWhiteSpace(body) || body.Length is < 10 or > 4000) return new(null, "Post text must be between 10 and 4,000 characters.");
        if (input.Location?.Trim().Length > 200) return new(null, "Location must be 200 characters or fewer.");
        if (input.Kind is CommunityPostKind.Event or CommunityPostKind.Opportunity)
        {
            if (input.StartsAt is null) return new(null, "Add a date and time for this event or opportunity.");
            if (input.EndsAt is not null && input.EndsAt <= input.StartsAt) return new(null, "The end time must be after the start time.");
        }
        if (input.ImageUrl?.Length > 500 || input.ImageUrl is not null
            && !input.ImageUrl.StartsWith("/uploads/lost-and-found/", StringComparison.Ordinal))
            return new(null, "Choose a valid image.");
        var post = new CommunityPost { AuthorUserId = userId, Kind = input.Kind, Title = title, Body = body,
            Location = Clean(input.Location), StartsAt = input.StartsAt?.ToUniversalTime().UtcDateTime,
            EndsAt = input.EndsAt?.ToUniversalTime().UtcDateTime, ImageUrl = input.ImageUrl, Status = CommunityPostStatus.Open, Visibility = input.Visibility };
        db.CommunityPosts.Add(post);
        await db.SaveChangesAsync(ct);
        if (post.Kind == CommunityPostKind.SOS)
        {
            var verifiedStudentIds = db.StudentVerifications.AsNoTracking()
                .Where(x => x.Status == StudentVerificationStatus.Approved && x.UserId != userId)
                .Select(x => x.UserId).Distinct();
            var studentIds = post.Visibility == CommunityPostVisibility.Connections
                ? await (from connection in db.StudentConnectionRequests.AsNoTracking()
                    where connection.Status == StudentConnectionStatus.Accepted
                        && (connection.RequesterUserId == userId || connection.RecipientUserId == userId)
                    let peerId = connection.RequesterUserId == userId ? connection.RecipientUserId : connection.RequesterUserId
                    where verifiedStudentIds.Contains(peerId)
                    select peerId).Distinct().ToListAsync(ct)
                : await verifiedStudentIds.ToListAsync(ct);
            foreach (var studentId in studentIds)
                notifications.Add(studentId, UserNotificationType.CommunitySOS, "Campus SOS alert",
                    $"{post.Title}: {body}", $"/community/{post.CommunityPostId}");
            await db.SaveChangesAsync(ct);
        }
        return new((await Project(db.CommunityPosts.AsNoTracking().Where(x => x.CommunityPostId == post.CommunityPostId), ct)).Single(), null);
    }

    public async Task<CommunityReplyResult> ReplyAsync(int id, string userId, string body, CancellationToken ct = default)
    {
        if (!await IsVerifiedAsync(userId, ct)) return new(null, "Approved student verification is required to reply.", Forbidden: true);
        var post = await db.CommunityPosts.SingleOrDefaultAsync(x => x.CommunityPostId == id, ct);
        if (post is null || post.Status is CommunityPostStatus.Closed or CommunityPostStatus.Hidden) return new(null, "This post is no longer open for replies.", NotFound: true);
        if (!await CanViewAsync(post, userId, ct)) return new(null, "You do not have access to this post.", NotFound: true);
        if (string.IsNullOrWhiteSpace(body) || body.Trim().Length is < 2 or > 2000) return new(null, "Reply must be between 2 and 2,000 characters.");
        var reply = new CommunityPostReply { CommunityPostId = id, AuthorUserId = userId, Body = body.Trim() };
        db.CommunityPostReplies.Add(reply);
        if (post.AuthorUserId != userId)
            notifications.Add(post.AuthorUserId, UserNotificationType.CommunityReply, "New reply to your campus post",
                reply.Body.Length > 180 ? reply.Body[..180] + "…" : reply.Body, $"/community/{id}");
        await db.SaveChangesAsync(ct);
        var item = await (from result in db.CommunityPostReplies.AsNoTracking()
                          join profile in db.StudentProfiles.AsNoTracking() on result.AuthorUserId equals profile.UserId
                          where result.CommunityPostReplyId == reply.CommunityPostReplyId
                          select new CommunityReplyItem(result.CommunityPostReplyId, result.CommunityPostId,
                              result.AuthorUserId, profile.FirstName + " " + profile.LastName, result.Body, result.CreatedAt)).SingleAsync(ct);
        return new(item, null);
    }

    public async Task<CommunityOperationResult> ResolveAsync(int id, string userId, CancellationToken ct = default)
    {
        var post = await db.CommunityPosts.SingleOrDefaultAsync(x => x.CommunityPostId == id, ct);
        if (post is null) return new(null, "Post not found.", NotFound: true);
        if (post.AuthorUserId != userId) return new(null, "Only the author can resolve their post.", Forbidden: true);
        if (post.Kind is not (CommunityPostKind.Help or CommunityPostKind.SOS or CommunityPostKind.LostAndFound)) return new(null, "This post type cannot be resolved.");
        post.Status = CommunityPostStatus.Resolved;
        await db.SaveChangesAsync(ct);
        return new((await Project(db.CommunityPosts.AsNoTracking().Where(x => x.CommunityPostId == id), ct)).Single(), null);
    }

    private IQueryable<CommunityPostItem> Query(IQueryable<CommunityPost> posts) =>
        from post in posts
        join profile in db.StudentProfiles.AsNoTracking() on post.AuthorUserId equals profile.UserId
        let replies = db.CommunityPostReplies.Count(x => x.CommunityPostId == post.CommunityPostId)
        select new CommunityPostItem(post.CommunityPostId, post.AuthorUserId,
            profile.FirstName + " " + profile.LastName, post.Kind, post.Title, post.Body,
            post.Location, post.StartsAt, post.EndsAt, post.ImageUrl, post.Status, replies, post.CreatedAt, post.Visibility);
    private async Task<IReadOnlyList<CommunityPostItem>> Project(IQueryable<CommunityPost> posts, CancellationToken ct) => await Query(posts).ToListAsync(ct);
    private Task<bool> IsVerifiedAsync(string userId, CancellationToken ct) => db.StudentVerifications.AnyAsync(x => x.UserId == userId && x.Status == StudentVerificationStatus.Approved, ct);
    private async Task<bool> CanViewAsync(CommunityPost post, string? viewerUserId, CancellationToken ct)
    {
        if (post.Visibility == CommunityPostVisibility.Public || viewerUserId == post.AuthorUserId) return true;
        if (viewerUserId is null || !await IsVerifiedAsync(viewerUserId, ct)) return false;
        if (post.Visibility == CommunityPostVisibility.VerifiedStudents) return true;
        return post.Visibility == CommunityPostVisibility.Connections
            && await db.StudentConnectionRequests.AnyAsync(x => x.Status == StudentConnectionStatus.Accepted
                && ((x.RequesterUserId == viewerUserId && x.RecipientUserId == post.AuthorUserId)
                    || (x.RecipientUserId == viewerUserId && x.RequesterUserId == post.AuthorUserId)), ct);
    }
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
