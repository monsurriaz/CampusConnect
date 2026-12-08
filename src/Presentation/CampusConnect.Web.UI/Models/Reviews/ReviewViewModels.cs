using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.UI.Models.Reviews;

public sealed record StudentReviewApiItem(int Id, string Kind, int ContextId, string ReviewerUserId, string ReviewerName,
    string ReviewedUserId, string ReviewedUserName, int Rating, string? Comment, DateTime CreatedAt);
public sealed record CreateReviewApiInput(int Rating, string? Comment);
public sealed record MarketplacePurchasesPageViewModel(IReadOnlyList<CampusConnect.Web.UI.Models.Marketplace.MarketplacePurchaseApiItem> Purchases,
    IReadOnlySet<int> ReviewedPurchaseIds);
public sealed record TutorSessionsPageViewModel(IReadOnlyList<CampusConnect.Web.UI.Models.Tutoring.TutorSessionApiItem> Sessions,
    IReadOnlySet<int> ReviewedSessionIds);

public sealed class ReviewFormViewModel
{
    public int ContextId { get; set; }
    public string ContextKind { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    [Range(1, 5, ErrorMessage = "Choose a rating from 1 to 5 stars.")]
    [Display(Name = "Your rating")]
    public int Rating { get; set; } = 5;
    [StringLength(2000)] [Display(Name = "Your review (optional)")]
    public string? Comment { get; set; }
}
