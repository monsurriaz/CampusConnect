using System.ComponentModel.DataAnnotations;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.API.Contracts.CommunityFeed;

public sealed record CreateCommunityPostRequest(
    [Required] CommunityPostKind Kind,
    [Required, StringLength(120, MinimumLength = 4)] string Title,
    [Required, StringLength(4000, MinimumLength = 10)] string Body,
    [StringLength(200)] string? Location,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt,
    [StringLength(500)] string? ImageUrl = null,
    CommunityPostVisibility Visibility = CommunityPostVisibility.VerifiedStudents);
public sealed record CreateCommunityReplyRequest([Required, StringLength(2000, MinimumLength = 2)] string Body);
public sealed record CommunityPostResponse(int Id, string AuthorUserId, string AuthorName, CommunityPostKind Kind,
    string Title, string Body, string? Location, DateTimeOffset? StartsAt, DateTimeOffset? EndsAt, string? ImageUrl,
    CommunityPostStatus Status, int ReplyCount, DateTime CreatedAt, CommunityPostVisibility Visibility);
public sealed record CommunityReplyResponse(int Id, int PostId, string AuthorUserId, string AuthorName, string Body, DateTime CreatedAt);
public sealed record CommunityPostDetailsResponse(CommunityPostResponse Post, IReadOnlyList<CommunityReplyResponse> Replies);
