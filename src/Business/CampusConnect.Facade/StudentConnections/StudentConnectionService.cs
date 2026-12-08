using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Students;
using CampusConnect.Facade.Notifications;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.StudentConnections;

public sealed class StudentConnectionService(ApplicationDbContext db, IUserNotificationService notifications) : IStudentConnectionService
{
    public async Task<IReadOnlyList<StudentConnectionItem>> SearchAsync(string userId, string? search, CancellationToken ct = default)
    {
        var term = search?.Trim();
        if (string.IsNullOrWhiteSpace(term) || term.Length < 2) return [];
        var people = await db.StudentProfiles.AsNoTracking().Where(p => p.UserId != userId
                && (p.UserId.Contains(term)
                    || db.StudentVerifications.Any(v => v.UserId == p.UserId
                        && v.Status == StudentVerificationStatus.Approved
                        && EF.Functions.Like(v.StudentIdNumber, $"%{term}%"))
                    || EF.Functions.Like(p.FirstName + " " + p.LastName, $"%{term}%")
                    || (p.Department != null && EF.Functions.Like(p.Department, $"%{term}%"))))
            .OrderBy(p => p.FirstName).ThenBy(p => p.LastName).Take(50)
            .Select(p => new { p.UserId, p.FirstName, p.LastName, p.Department, p.Program, p.ProfileImageUrl }).ToListAsync(ct);
        var ids = people.Select(x => x.UserId).ToArray();
        var relationships = await db.StudentConnectionRequests.AsNoTracking()
            .Where(r => r.RequesterUserId == userId && ids.Contains(r.RecipientUserId)
                || r.RecipientUserId == userId && ids.Contains(r.RequesterUserId))
            .ToListAsync(ct);
        return people.Select(p =>
        {
            var relation = relationships.FirstOrDefault(r => r.RequesterUserId == userId && r.RecipientUserId == p.UserId
                || r.RecipientUserId == userId && r.RequesterUserId == p.UserId);
            var incoming = relation?.RecipientUserId == userId;
            return new StudentConnectionItem(relation?.StudentConnectionRequestId ?? 0, p.UserId,
                $"{p.FirstName} {p.LastName}", p.Department, p.Program, p.ProfileImageUrl,
                relation?.Status.ToString() ?? "None", incoming);
        }).ToArray();
    }

    public Task<IReadOnlyList<StudentConnectionItem>> GetIncomingAsync(string userId, CancellationToken ct = default) =>
        ListRequestsAsync(db.StudentConnectionRequests.AsNoTracking().Where(r => r.RecipientUserId == userId && r.Status == StudentConnectionStatus.Pending), true, ct);

    public async Task<IReadOnlyList<StudentConnectionItem>> GetConnectionsAsync(string userId, CancellationToken ct = default)
    {
        var rows = await db.StudentConnectionRequests.AsNoTracking()
            .Where(r => r.Status == StudentConnectionStatus.Accepted && (r.RequesterUserId == userId || r.RecipientUserId == userId))
            .OrderByDescending(r => r.RespondedAt).ToListAsync(ct);
        var ids = rows.Select(r => r.RequesterUserId == userId ? r.RecipientUserId : r.RequesterUserId).Distinct().ToArray();
        var people = await db.StudentProfiles.AsNoTracking().Where(p => ids.Contains(p.UserId))
            .Select(p => new StudentConnectionItem(0, p.UserId, p.FirstName + " " + p.LastName, p.Department, p.Program, p.ProfileImageUrl, "Accepted", false)).ToListAsync(ct);
        return people.OrderBy(x => x.Name).ToArray();
    }

    public async Task<StudentConnectionResult> SendAsync(string userId, string recipientUserId, CancellationToken ct = default)
    {
        if (userId == recipientUserId) return new(false, "You cannot send a connection request to yourself.");
        if (!await db.StudentProfiles.AnyAsync(p => p.UserId == userId, ct)) return new(false, "Complete your student profile before connecting.");
        if (!await db.StudentProfiles.AnyAsync(p => p.UserId == recipientUserId, ct)) return new(false, "That student profile could not be found.", NotFound: true);
        var existing = await db.StudentConnectionRequests.FirstOrDefaultAsync(r =>
            r.RequesterUserId == userId && r.RecipientUserId == recipientUserId
            || r.RequesterUserId == recipientUserId && r.RecipientUserId == userId, ct);
        if (existing is not null)
        {
            if (existing.Status == StudentConnectionStatus.Accepted) return new(false, "You are already connected.");
            if (existing.Status == StudentConnectionStatus.Pending) return new(false, "A connection request already exists.");
            db.StudentConnectionRequests.Remove(existing);
        }
        var request = new StudentConnectionRequest { RequesterUserId = userId, RecipientUserId = recipientUserId };
        db.StudentConnectionRequests.Add(request);
        notifications.Add(recipientUserId, UserNotificationType.StudentConnectionRequest,
            "New student connection request", "A student would like to connect with you.", "/connections");
        await db.SaveChangesAsync(ct);
        return new(true);
    }

    public async Task<StudentConnectionResult> RespondAsync(string userId, int requestId, bool accept, CancellationToken ct = default)
    {
        var request = await db.StudentConnectionRequests.SingleOrDefaultAsync(r => r.StudentConnectionRequestId == requestId, ct);
        if (request is null || request.RecipientUserId != userId) return new(false, "Connection request not found.", NotFound: true);
        if (request.Status != StudentConnectionStatus.Pending) return new(false, "This request has already been answered.");
        request.Status = accept ? StudentConnectionStatus.Accepted : StudentConnectionStatus.Declined;
        request.RespondedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return new(true);
    }

    private async Task<IReadOnlyList<StudentConnectionItem>> ListRequestsAsync(IQueryable<StudentConnectionRequest> requests, bool incoming, CancellationToken ct) =>
        await (from r in requests join p in db.StudentProfiles.AsNoTracking()
            on (incoming ? r.RequesterUserId : r.RecipientUserId) equals p.UserId
            orderby r.CreatedAt descending
            select new StudentConnectionItem(r.StudentConnectionRequestId, p.UserId, p.FirstName + " " + p.LastName,
                p.Department, p.Program, p.ProfileImageUrl, r.Status.ToString(), incoming)).ToListAsync(ct);
}
