using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.UI.Models.Marketplace;

public sealed class MarketplaceReviewQueueViewModel
{
    public IReadOnlyList<MarketplaceApiListing> Requests { get; init; } = [];
}

public sealed class ReviewMarketplaceListingViewModel : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int ListingId { get; set; }

    public bool Approve { get; set; }

    [MaxLength(1000)]
    [Display(Name = "Review note")]
    public string? ReviewNotes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Approve && string.IsNullOrWhiteSpace(ReviewNotes))
        {
            yield return new ValidationResult(
                "Add a reason before rejecting a listing.",
                [nameof(ReviewNotes)]);
        }
    }
}

public sealed record MarketplaceApiReviewRequest(bool Approve, string? ReviewNotes);
