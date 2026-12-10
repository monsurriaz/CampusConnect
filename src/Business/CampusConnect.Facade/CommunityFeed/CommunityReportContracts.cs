namespace CampusConnect.Facade.CommunityFeed;

public sealed record CommunityReportItem(int Id, int PostId, string PostTitle, string PostBody, string PostAuthorName,
    string ReporterName, string Reason, string Status, DateTime CreatedAt, string? ReviewNote = null, string? AppealNote = null);
public sealed record CommunityReportResult(CommunityReportItem? Item, string? Error, bool NotFound = false, bool Forbidden = false)
{
    public bool Succeeded => Item is not null;
}
public interface ICommunityReportService
{
    Task<CommunityReportResult> SubmitAsync(int postId, string reporterId, string reason, CancellationToken ct = default);
    Task<IReadOnlyList<CommunityReportItem>> ListAsync(string? status, CancellationToken ct = default);
    Task<CommunityReportResult> ReviewAsync(int reportId, string reviewerId, bool hidePost, string? note, CancellationToken ct = default);
    Task<CommunityReportResult> AppealAsync(int postId, string authorId, string reason, CancellationToken ct = default);
}
