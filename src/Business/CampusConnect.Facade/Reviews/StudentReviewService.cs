using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Students;
using CampusConnect.Facade.Notifications;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.Reviews;

public sealed class StudentReviewService(ApplicationDbContext db, IUserNotificationService notifications) : IStudentReviewService
{
    public Task<IReadOnlyList<StudentReviewItem>> GetForUserAsync(string userId, CancellationToken ct = default) =>
        Project(db.StudentReviews.AsNoTracking().Where(x => x.ReviewedUserId == userId).OrderByDescending(x => x.CreatedAt), ct);

    public Task<IReadOnlyList<StudentReviewItem>> GetMineAsync(string userId, CancellationToken ct = default) =>
        Project(db.StudentReviews.AsNoTracking().Where(x => x.ReviewerUserId == userId).OrderByDescending(x => x.CreatedAt), ct);

    public async Task<ReviewOperationResult> CreateForPurchaseAsync(int purchaseId, string reviewerId, CreateReviewInput input, CancellationToken ct = default)
    {
        var purchase = await db.MarketplacePurchases.AsNoTracking().SingleOrDefaultAsync(x => x.MarketplacePurchaseId == purchaseId, ct);
        if (purchase is null) return new(null, "The purchase could not be found.", NotFound: true);
        if (purchase.BuyerUserId != reviewerId) return new(null, "Only the buyer can review this purchase.", Forbidden: true);
        if (purchase.Status != MarketplacePurchaseStatus.Accepted) return new(null, "You can review a purchase after the seller accepts it.");
        if (await db.StudentReviews.AnyAsync(x => x.MarketplacePurchaseId == purchaseId, ct)) return new(null, "You already reviewed this purchase.");
        return await CreateAsync(reviewerId, purchase.SellerUserId, purchaseId, null, "Marketplace", input, ct);
    }

    public async Task<ReviewOperationResult> CreateForTutorSessionAsync(int sessionId, string reviewerId, CreateReviewInput input, CancellationToken ct = default)
    {
        var session = await db.TutorSessionRequests.AsNoTracking().SingleOrDefaultAsync(x => x.TutorSessionRequestId == sessionId, ct);
        if (session is null) return new(null, "The tutoring session could not be found.", NotFound: true);
        if (session.StudentUserId != reviewerId) return new(null, "Only the student who requested the session can review it.", Forbidden: true);
        if (session.Status != TutorSessionRequestStatus.Completed) return new(null, "You can review the tutor after the session is completed.");
        if (await db.StudentReviews.AnyAsync(x => x.TutorSessionRequestId == sessionId, ct)) return new(null, "You already reviewed this session.");
        return await CreateAsync(reviewerId, session.TutorUserId, null, sessionId, "Tutoring", input, ct);
    }

    private async Task<ReviewOperationResult> CreateAsync(string reviewerId, string targetId, int? purchaseId, int? sessionId,
        string kind, CreateReviewInput input, CancellationToken ct)
    {
        if (!await IsVerifiedAsync(reviewerId, ct)) return new(null, "Approved student verification is required to leave a review.", Forbidden: true);
        if (reviewerId == targetId) return new(null, "You cannot review yourself.", Forbidden: true);
        if (input.Rating is < 1 or > 5) return new(null, "Choose a rating from 1 to 5 stars.");
        if (input.Comment?.Trim().Length > 2000) return new(null, "Keep your review under 2,000 characters.");
        if (!await db.StudentProfiles.AnyAsync(x => x.UserId == targetId, ct)) return new(null, "The student profile could not be found.", NotFound: true);
        var review = new StudentReview
        {
            ReviewerUserId = reviewerId,
            ReviewedUserId = targetId,
            MarketplacePurchaseId = purchaseId,
            TutorSessionRequestId = sessionId,
            Rating = input.Rating,
            Comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim()
        };
        db.StudentReviews.Add(review);
        notifications.Add(targetId, UserNotificationType.Review, "You received a new review",
            $"A student left you a {input.Rating}-star {kind.ToLowerInvariant()} review.", $"/profiles/{targetId}");
        await db.SaveChangesAsync(ct);
        var result = await Project(db.StudentReviews.AsNoTracking().Where(x => x.StudentReviewId == review.StudentReviewId), ct);
        return new(result.Single(), null);
    }

    private IQueryable<StudentReviewItem> Query(IQueryable<StudentReview> reviews) =>
        from review in reviews
        join reviewer in db.StudentProfiles.AsNoTracking() on review.ReviewerUserId equals reviewer.UserId
        join target in db.StudentProfiles.AsNoTracking() on review.ReviewedUserId equals target.UserId
        select new StudentReviewItem(review.StudentReviewId, review.MarketplacePurchaseId != null ? "Marketplace" : "Tutoring",
            review.MarketplacePurchaseId ?? review.TutorSessionRequestId!.Value, review.ReviewerUserId,
            reviewer.FirstName + " " + reviewer.LastName, review.ReviewedUserId,
            target.FirstName + " " + target.LastName, review.Rating, review.Comment, review.CreatedAt);

    private async Task<IReadOnlyList<StudentReviewItem>> Project(IQueryable<StudentReview> query, CancellationToken ct) => await Query(query).ToListAsync(ct);
    private Task<bool> IsVerifiedAsync(string userId, CancellationToken ct) =>
        db.StudentVerifications.AnyAsync(x => x.UserId == userId && x.Status == StudentVerificationStatus.Approved, ct);
}
