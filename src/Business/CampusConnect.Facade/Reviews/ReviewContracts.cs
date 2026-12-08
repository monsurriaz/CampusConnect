namespace CampusConnect.Facade.Reviews;

public sealed record CreateReviewInput(int Rating, string? Comment);
public sealed record StudentReviewItem(int Id, string Kind, int ContextId, string ReviewerUserId, string ReviewerName,
    string ReviewedUserId, string ReviewedUserName, int Rating, string? Comment, DateTime CreatedAt);
public sealed record ReviewOperationResult(StudentReviewItem? Item, string? Error, bool Forbidden = false, bool NotFound = false)
{
    public bool Succeeded => Item is not null;
}

public interface IStudentReviewService
{
    Task<IReadOnlyList<StudentReviewItem>> GetForUserAsync(string userId, CancellationToken ct = default);
    Task<IReadOnlyList<StudentReviewItem>> GetMineAsync(string userId, CancellationToken ct = default);
    Task<ReviewOperationResult> CreateForPurchaseAsync(int purchaseId, string reviewerId, CreateReviewInput input, CancellationToken ct = default);
    Task<ReviewOperationResult> CreateForTutorSessionAsync(int sessionId, string reviewerId, CreateReviewInput input, CancellationToken ct = default);
}
