using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.Tutoring;

public sealed class TutorOfferService(ApplicationDbContext db) : ITutorOfferService
{
    public Task<IReadOnlyList<TutorOfferItem>> GetMineAsync(string userId, CancellationToken ct = default) =>
        Project(db.TutorOffers.AsNoTracking().Where(x => x.UserId == userId).OrderByDescending(x => x.CreatedAt), ct);

    public Task<TutorOfferItem?> GetByIdAsync(int id, string viewerId, CancellationToken ct = default) =>
        Query(db.TutorOffers.AsNoTracking().Where(x => x.TutorOfferId == id
            && (x.UserId == viewerId || (x.Status == TutorOfferStatus.Approved && x.IsActive
                && db.StudentVerifications.Any(v => v.UserId == x.UserId && v.Status == StudentVerificationStatus.Approved)))))
            .SingleOrDefaultAsync(ct);

    public Task<IReadOnlyList<TutorOfferItem>> GetDirectoryAsync(string? search, CancellationToken ct = default)
    {
        var query = db.TutorOffers.AsNoTracking().Where(x => x.Status == TutorOfferStatus.Approved && x.IsActive
            && db.StudentVerifications.Any(v => v.UserId == x.UserId && v.Status == StudentVerificationStatus.Approved));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Subject.Contains(term) || x.Introduction.Contains(term)
                || db.StudentProfiles.Any(p => p.UserId == x.UserId
                    && (p.FirstName.Contains(term) || p.LastName.Contains(term)
                        || (p.Program != null && p.Program.Contains(term)) || (p.Department != null && p.Department.Contains(term)))));
        }
        return Project(query.OrderBy(x => x.Subject), ct);
    }

    public Task<IReadOnlyList<TutorOfferItem>> GetForStudentAsync(string userId, bool includePending, CancellationToken ct = default) =>
        Project(db.TutorOffers.AsNoTracking().Where(x => x.UserId == userId
            && (includePending || (x.Status == TutorOfferStatus.Approved && x.IsActive))), ct);

    public Task<IReadOnlyList<TutorOfferItem>> GetPendingAsync(CancellationToken ct = default) =>
        Project(db.TutorOffers.AsNoTracking().Where(x => x.IsActive && x.Status == TutorOfferStatus.PendingReview
            && db.StudentVerifications.Any(v => v.UserId == x.UserId && v.Status == StudentVerificationStatus.Approved))
            .OrderBy(x => x.CreatedAt), ct);

    public async Task<TutorOfferResult> CreateAsync(string userId, TutorOfferInput input, CancellationToken ct = default)
    {
        if (!await IsVerifiedAsync(userId, ct)) return new(null, "Tutor offers are unlocked after your student verification is approved.", Forbidden: true);
        if (!await db.StudentProfiles.AnyAsync(x => x.UserId == userId, ct)) return new(null, "Complete your student profile before creating a tutoring offer.");
        var error = Validate(input);
        if (error is not null) return new(null, error);
        var offer = new TutorOffer { UserId = userId, Subject = input.Subject.Trim(), Introduction = input.Introduction.Trim(),
            HourlyRate = input.HourlyRate, Availability = Clean(input.Availability), Status = TutorOfferStatus.PendingReview, IsActive = true };
        db.TutorOffers.Add(offer);
        await db.SaveChangesAsync(ct);
        return new(await LoadAsync(offer.TutorOfferId, ct), null);
    }

    public async Task<TutorOfferResult> UpdateAsync(int id, string userId, TutorOfferInput input, CancellationToken ct = default)
    {
        var offer = await db.TutorOffers.SingleOrDefaultAsync(x => x.TutorOfferId == id, ct);
        if (offer is null) return new(null, "Tutoring offer not found.", NotFound: true);
        if (offer.UserId != userId) return new(null, "You can only edit your own tutoring offers.", Forbidden: true);
        if (!await IsVerifiedAsync(userId, ct)) return new(null, "Your student verification must be approved to manage tutoring offers.", Forbidden: true);
        var error = Validate(input);
        if (error is not null) return new(null, error);
        offer.Subject = input.Subject.Trim(); offer.Introduction = input.Introduction.Trim();
        offer.HourlyRate = input.HourlyRate; offer.Availability = Clean(input.Availability);
        offer.Status = TutorOfferStatus.PendingReview; offer.ReviewNotes = null;
        offer.ReviewerUserId = null; offer.ReviewedAt = null; offer.IsActive = true;
        await db.SaveChangesAsync(ct);
        return new(await LoadAsync(id, ct), null);
    }

    public async Task<TutorOfferResult> SetActiveAsync(int id, string userId, bool active, CancellationToken ct = default)
    {
        var offer = await db.TutorOffers.SingleOrDefaultAsync(x => x.TutorOfferId == id, ct);
        if (offer is null) return new(null, "Tutoring offer not found.", NotFound: true);
        if (offer.UserId != userId) return new(null, "You can only manage your own tutoring offers.", Forbidden: true);
        if (active && offer.Status != TutorOfferStatus.Approved)
            return new(null, "Only an approved offer can be made active. Edit it to submit it for review.");
        offer.IsActive = active;
        await db.SaveChangesAsync(ct);
        return new(await LoadAsync(id, ct), null);
    }

    public async Task<TutorOfferResult> ReviewAsync(int id, string reviewerId, bool approve, string? note, CancellationToken ct = default)
    {
        var offer = await db.TutorOffers.SingleOrDefaultAsync(x => x.TutorOfferId == id, ct);
        if (offer is null || offer.Status != TutorOfferStatus.PendingReview) return new(null, "This offer is not waiting for review.", NotFound: true);
        if (!approve && string.IsNullOrWhiteSpace(note)) return new(null, "Add a reason before rejecting an offer.");
        offer.Status = approve ? TutorOfferStatus.Approved : TutorOfferStatus.Rejected;
        offer.ReviewNotes = Clean(note); offer.ReviewerUserId = reviewerId; offer.ReviewedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return new(await LoadAsync(id, ct), null);
    }

    private IQueryable<TutorOfferItem> Query(IQueryable<TutorOffer> offers) =>
        from offer in offers
        join profile in db.StudentProfiles.AsNoTracking() on offer.UserId equals profile.UserId
        select new TutorOfferItem(offer.TutorOfferId, offer.UserId, profile.FirstName + " " + profile.LastName,
            profile.Program, profile.Department, profile.ProfileImageUrl, offer.Subject, offer.Introduction,
            offer.HourlyRate, offer.Availability, offer.Status, offer.IsActive, offer.ReviewNotes, offer.ReviewedAt, offer.CreatedAt);

    private async Task<IReadOnlyList<TutorOfferItem>> Project(IQueryable<TutorOffer> query, CancellationToken ct) => await Query(query).ToListAsync(ct);
    private Task<TutorOfferItem?> LoadAsync(int id, CancellationToken ct) => Query(db.TutorOffers.AsNoTracking().Where(x => x.TutorOfferId == id)).SingleOrDefaultAsync(ct);
    private Task<bool> IsVerifiedAsync(string userId, CancellationToken ct) => db.StudentVerifications.AnyAsync(x => x.UserId == userId && x.Status == StudentVerificationStatus.Approved, ct);
    private static string? Validate(TutorOfferInput x)
    {
        if (string.IsNullOrWhiteSpace(x.Subject) || x.Subject.Trim().Length > 120) return "Subject must be 1–120 characters.";
        if (string.IsNullOrWhiteSpace(x.Introduction) || x.Introduction.Trim().Length > 1000) return "Introduction must be 1–1,000 characters.";
        if (x.HourlyRate is < 0 or > 999999.99m) return "Enter a valid hourly rate or leave it blank for free tutoring.";
        if (x.Availability?.Length > 300) return "Availability must be 300 characters or fewer.";
        return null;
    }
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
