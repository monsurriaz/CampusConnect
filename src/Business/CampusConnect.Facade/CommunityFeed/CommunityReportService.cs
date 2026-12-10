using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Students;
using CampusConnect.Facade.Notifications;
using CampusConnect.Framework.Constants;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.CommunityFeed;

public sealed class CommunityReportService(ApplicationDbContext db, IAdminNotificationService adminNotifications,
    IUserNotificationService userNotifications) : ICommunityReportService
{
    public async Task<CommunityReportResult> SubmitAsync(int postId, string reporterId, string reason, CancellationToken ct = default)
    {
        if (!await db.StudentVerifications.AnyAsync(x => x.UserId == reporterId && x.Status == StudentVerificationStatus.Approved, ct))
            return new(null, "Approved student verification is required to report content.", Forbidden: true);
        var post = await db.CommunityPosts.SingleOrDefaultAsync(x => x.CommunityPostId == postId && x.Status != CommunityPostStatus.Hidden, ct);
        if (post is null) return new(null, "Post not found.", NotFound: true);
        var clean = reason?.Trim();
        if (string.IsNullOrWhiteSpace(clean) || clean.Length is < 8 or > 1000) return new(null, "Explain the concern in 8–1,000 characters.");
        if (post.AuthorUserId == reporterId) return new(null, "You cannot report your own post.");
        var existing = await db.CommunityPostReports.SingleOrDefaultAsync(x => x.CommunityPostId == postId && x.ReporterUserId == reporterId, ct);
        if (existing is not null) return new(null, existing.Status == "Pending" ? "You already reported this post." : "You have already submitted a report for this post.");
        var report = new CommunityPostReport { CommunityPostId = postId, ReporterUserId = reporterId, Reason = clean };
        db.CommunityPostReports.Add(report);
        await db.SaveChangesAsync(ct);
        await adminNotifications.NotifyAllAdminsAsync("Campus post reported", $"A student reported “{post.Title}”.", "/admin/reports", ApplicationPermissions.CommunityReportManage, ct);
        return new(await LoadAsync(report.CommunityPostReportId, ct), null);
    }
    public async Task<IReadOnlyList<CommunityReportItem>> ListAsync(string? status, CancellationToken ct = default)
    {
        var query = db.CommunityPostReports.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status) && status != "All") query = query.Where(x => x.Status == status);
        return await Project(query.OrderBy(x => x.Status == "Pending" ? 0 : 1).ThenByDescending(x => x.CreatedAt), ct);
    }
    public async Task<CommunityReportResult> ReviewAsync(int reportId, string reviewerId, bool hidePost, string? note, CancellationToken ct = default)
    {
        var item = await db.CommunityPostReports.SingleOrDefaultAsync(x => x.CommunityPostReportId == reportId, ct);
        if (item is null) return new(null, "Report not found.", NotFound: true);
        if (item.Status is not ("Pending" or "AppealPending")) return new(null, "This report has already been reviewed.");
        if (note?.Trim().Length > 1000) return new(null, "Review note must be 1,000 characters or fewer.");
        var post = await db.CommunityPosts.SingleAsync(x => x.CommunityPostId == item.CommunityPostId, ct);
        var appealReview = item.Status == "AppealPending";
        item.Status = appealReview ? hidePost ? "AppealRejected" : "AppealAccepted" : hidePost ? "ActionTaken" : "Dismissed";
        item.ReviewerUserId = reviewerId;
        item.ReviewNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim(); item.ReviewedAt = DateTime.UtcNow;
        if (!appealReview && hidePost)
        {
            post.Status = CommunityPostStatus.Hidden;
            userNotifications.Add(post.AuthorUserId, UserNotificationType.CommunityModeration, "Your campus post was hidden",
                $"“{post.Title}” was hidden after a moderation review. Open the post to submit an appeal.", $"/community/{post.CommunityPostId}");
        }
        else if (!appealReview)
        {
            userNotifications.Add(item.ReporterUserId, UserNotificationType.CommunityModeration, "Your report was reviewed",
                $"The report about “{post.Title}” was reviewed and dismissed.", $"/community/{post.CommunityPostId}");
        }
        else
        {
            if (!hidePost) post.Status = CommunityPostStatus.Open;
            userNotifications.Add(post.AuthorUserId, UserNotificationType.CommunityModeration,
                hidePost ? "Your post appeal was declined" : "Your post appeal was accepted",
                hidePost ? $"The appeal for “{post.Title}” was reviewed and the post remains hidden. Moderator note: {item.ReviewNote ?? "No note provided."}" : $"“{post.Title}” has been restored to the campus feed.",
                hidePost ? "/community/mine" : $"/community/{post.CommunityPostId}");
            if (!hidePost)
            {
                var reporters = await db.CommunityPostReports.Where(x => x.CommunityPostId == post.CommunityPostId)
                    .Select(x => x.ReporterUserId).Distinct().ToListAsync(ct);
                foreach (var reporter in reporters)
                    userNotifications.Add(reporter, UserNotificationType.CommunityModeration, "A reported post was restored",
                        $"“{post.Title}” was restored after the author’s appeal.", $"/community/{post.CommunityPostId}");
            }
        }
        await db.SaveChangesAsync(ct);
        return new(await LoadAsync(reportId, ct), null);
    }

    public async Task<CommunityReportResult> AppealAsync(int postId, string authorId, string reason, CancellationToken ct = default)
    {
        var appeal = reason?.Trim();
        if (string.IsNullOrWhiteSpace(appeal) || appeal.Length is < 10 or > 1000)
            return new(null, "Explain your appeal in 10–1,000 characters.");
        var post = await db.CommunityPosts.SingleOrDefaultAsync(x => x.CommunityPostId == postId, ct);
        if (post is null || post.Status != CommunityPostStatus.Hidden) return new(null, "This post is not available for appeal.", NotFound: true);
        if (post.AuthorUserId != authorId) return new(null, "Only the post author can appeal this decision.", Forbidden: true);
        var report = await db.CommunityPostReports.Where(x => x.CommunityPostId == postId && x.Status == "ActionTaken")
            .OrderByDescending(x => x.ReviewedAt).FirstOrDefaultAsync(ct);
        if (report is null) return new(null, "There is no moderation decision available to appeal.");
        report.AppealNote = appeal;
        report.Status = "AppealPending";
        await db.SaveChangesAsync(ct);
        await adminNotifications.NotifyAllAdminsAsync("Campus post appeal received", $"The author appealed the moderation decision for “{post.Title}”.", "/admin/reports", ApplicationPermissions.CommunityReportManage, ct);
        return new(await LoadAsync(report.CommunityPostReportId, ct), null);
    }
    private async Task<CommunityReportItem?> LoadAsync(int id, CancellationToken ct) =>
        (await Project(db.CommunityPostReports.AsNoTracking().Where(x => x.CommunityPostReportId == id), ct)).SingleOrDefault();
    private async Task<IReadOnlyList<CommunityReportItem>> Project(IQueryable<CommunityPostReport> reports, CancellationToken ct) =>
        await (from report in reports
               join post in db.CommunityPosts.AsNoTracking() on report.CommunityPostId equals post.CommunityPostId
               join author in db.StudentProfiles.AsNoTracking() on post.AuthorUserId equals author.UserId
               join reporter in db.StudentProfiles.AsNoTracking() on report.ReporterUserId equals reporter.UserId
               select new CommunityReportItem(report.CommunityPostReportId, post.CommunityPostId, post.Title, post.Body,
                   author.FirstName + " " + author.LastName, reporter.FirstName + " " + reporter.LastName,
                   report.Reason, report.Status, report.CreatedAt, report.ReviewNote, report.AppealNote)).ToListAsync(ct);
}
