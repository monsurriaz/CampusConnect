using System.ComponentModel.DataAnnotations;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.UI.Models.Marketplace;

public sealed class MarketplaceBrowseViewModel
{
    public string? Search { get; init; }
    public MarketplaceCategory? Category { get; init; }
    public IReadOnlyList<MarketplaceListingViewModel> Listings { get; init; } = [];
    public string? ErrorMessage { get; init; }
}

public sealed class MarketplaceListingViewModel
{
    public int Id { get; init; }
    public string SellerUserId { get; init; } = string.Empty;
    public string SellerEmail { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public MarketplaceListingKind Kind { get; init; }
    public MarketplaceServiceCategory? ServiceCategory { get; init; }
    public MarketplaceCategory Category { get; init; }
    public ItemCondition Condition { get; init; }
    public decimal Price { get; init; }
    public MarketplaceListingMode Mode { get; init; }
    public decimal? DailyRentalRate { get; init; }
    public string? ImageUrl { get; init; }
    public MarketplaceListingStatus Status { get; init; }
    public DateTime CreatedAt { get; init; }
    public string? ReviewNotes { get; init; }
    public DateTime? ReviewedAt { get; init; }
}

public sealed class MarketplaceListingFormViewModel
{
    public int? Id { get; set; }

    [EnumDataType(typeof(MarketplaceListingKind))]
    [Display(Name = "What are you offering?")]
    public MarketplaceListingKind Kind { get; set; } = MarketplaceListingKind.Product;

    [EnumDataType(typeof(MarketplaceServiceCategory))]
    [Display(Name = "Service type")]
    public MarketplaceServiceCategory? ServiceCategory { get; set; }

    [Required, StringLength(120, MinimumLength = 4)]
    [Display(Name = "Listing title")]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(3000, MinimumLength = 10)]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [EnumDataType(typeof(MarketplaceCategory))]
    public MarketplaceCategory Category { get; set; }

    [EnumDataType(typeof(ItemCondition))]
    [Display(Name = "Condition")]
    public ItemCondition Condition { get; set; } = ItemCondition.Good;

    [Range(typeof(decimal), "0", "999999999")]
    [Display(Name = "Price (BDT)")]
    public decimal Price { get; set; }

    public MarketplaceListingMode Mode { get; set; } = MarketplaceListingMode.Sale;

    public decimal? DailyRentalRate { get; set; }

    [Display(Name = "Item photo (optional)")]
    public IFormFile? ImageFile { get; set; }

    public string? ImageUrl { get; set; }
}

public sealed record MarketplaceApiListing(
    int Id,
    string SellerUserId,
    string SellerEmail,
    string Title,
    string Description,
    MarketplaceListingKind Kind,
    MarketplaceServiceCategory? ServiceCategory,
    MarketplaceCategory Category,
    ItemCondition Condition,
    decimal Price,
    MarketplaceListingMode Mode,
    decimal? DailyRentalRate,
    string? ImageUrl,
    MarketplaceListingStatus Status,
    DateTime CreatedAt,
    string? ReviewNotes,
    DateTime? ReviewedAt);

public sealed record MarketplaceApiRequest(
    string Title,
    string Description,
    MarketplaceListingKind Kind,
    MarketplaceServiceCategory? ServiceCategory,
    MarketplaceCategory Category,
    ItemCondition Condition,
    decimal Price,
    MarketplaceListingMode Mode,
    decimal? DailyRentalRate,
    string? ImageUrl);

public sealed record MarketplaceApiStatusRequest(MarketplaceListingStatus Status);

public sealed class MarketplacePurchaseFormViewModel
{
    [EnumDataType(typeof(MarketplacePaymentMethod))] public MarketplacePaymentMethod PaymentMethod { get; set; }
    [Required, StringLength(120, MinimumLength = 3)] [Display(Name = "Transaction ID / reference")] public string TransactionId { get; set; } = string.Empty;
    [StringLength(1000)] [Display(Name = "Message to seller (optional)")] public string? Note { get; set; }
    public int ListingId { get; set; }
    public string ListingTitle { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public MarketplaceListingKind Kind { get; set; }
}

public sealed record MarketplacePurchaseApiItem(int Id, int ListingId, string ListingTitle, decimal Price,
    string BuyerUserId, string SellerUserId, MarketplacePaymentMethod PaymentMethod, string TransactionId,
    string? Note, MarketplacePurchaseStatus Status, DateTime CreatedAt, DateTime? RespondedAt);
public sealed record MarketplacePurchaseApiInput(MarketplacePaymentMethod PaymentMethod, string TransactionId, string? Note);
