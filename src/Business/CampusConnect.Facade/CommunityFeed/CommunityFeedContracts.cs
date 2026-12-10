using CampusConnect.Entities.Enums;

namespace CampusConnect.Facade.CommunityFeed;

public sealed record CommunityPostInput(CommunityPostKind Kind, string Title, string Body, string? Location, DateTimeOffset? StartsAt, DateTimeOffset? EndsAt, string? ImageUrl = null, CommunityPostVisibility Visibility = CommunityPostVisibility.VerifiedStudents);
public enum CommunityFeedSortMode { Latest, LatestActivity, Relevant }
public sealed record CommunityPostItem(int Id, string AuthorUserId, string AuthorName, CommunityPostKind Kind,
    string Title, string Body, string? Location, DateTimeOffset? StartsAt, DateTimeOffset? EndsAt, string? ImageUrl,
    CommunityPostStatus Status, int ReplyCount, DateTime CreatedAt, CommunityPostVisibility Visibility);
public sealed record CommunityReplyItem(int Id, int PostId, string AuthorUserId, string AuthorName, string Body, DateTime CreatedAt);
public sealed record CommunityPostDetails(CommunityPostItem Post, IReadOnlyList<CommunityReplyItem> Replies);
public sealed record CommunityOperationResult(CommunityPostItem? Item, string? Error, bool NotFound = false, bool Forbidden = false)
{
    public bool Succeeded => Item is not null;
}
public sealed record CommunityReplyResult(CommunityReplyItem? Item, string? Error, bool NotFound = false, bool Forbidden = false)
{
    public bool Succeeded => Item is not null;
}
public interface ICommunityFeedService
{
    Task<IReadOnlyList<CommunityPostItem>> BrowseAsync(CommunityPostKind? kind, CommunityFeedSortMode sort, string? viewerUserId = null, CancellationToken ct = default);
    Task<IReadOnlyList<CommunityPostItem>> GetMineAsync(string userId, CancellationToken ct = default);
    Task<CommunityPostDetails?> GetAsync(int id, string? viewerId, CancellationToken ct = default);
    Task<CommunityOperationResult> CreateAsync(string userId, CommunityPostInput input, CancellationToken ct = default);
    Task<CommunityReplyResult> ReplyAsync(int id, string userId, string body, CancellationToken ct = default);
    Task<CommunityOperationResult> ResolveAsync(int id, string userId, CancellationToken ct = default);
}
