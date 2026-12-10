using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.API.Contracts.CommunityFeed;

public sealed record CreateCommunityReportRequest([Required, StringLength(1000, MinimumLength = 8)] string Reason);
public sealed record ReviewCommunityReportRequest(bool HidePost, [StringLength(1000)] string? Note);
public sealed record CommunityReportResponse(int Id, int PostId, string PostTitle, string PostBody, string PostAuthorName,
    string ReporterName, string Reason, string Status, DateTime CreatedAt, string? ReviewNote = null, string? AppealNote = null);
