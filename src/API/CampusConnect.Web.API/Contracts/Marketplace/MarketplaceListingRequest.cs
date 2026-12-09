using System.ComponentModel.DataAnnotations;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.API.Contracts.Marketplace;

public sealed class MarketplaceListingRequest : IValidatableObject
{
    [Required]
    [StringLength(120, MinimumLength = 4)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [StringLength(3000, MinimumLength = 10)]
    public string Description { get; init; } = string.Empty;

    [EnumDataType(typeof(MarketplaceListingKind))]
    public MarketplaceListingKind Kind { get; init; } = MarketplaceListingKind.Product;

    [EnumDataType(typeof(MarketplaceServiceCategory))]
    public MarketplaceServiceCategory? ServiceCategory { get; init; }

    [EnumDataType(typeof(MarketplaceCategory))]
    public MarketplaceCategory Category { get; init; }

    [EnumDataType(typeof(ItemCondition))]
    public ItemCondition Condition { get; init; }

    [Range(typeof(decimal), "0", "999999999")]
    public decimal Price { get; init; }

    [EnumDataType(typeof(MarketplaceListingMode))]
    public MarketplaceListingMode Mode { get; init; } = MarketplaceListingMode.Sale;

    [Range(typeof(decimal), "0.01", "999999999")]
    public decimal? DailyRentalRate { get; init; }

    [MaxLength(2048)]
    [RegularExpression("^/uploads/marketplace/[A-Za-z0-9_-]+\\.(jpg|png|webp)$")]
    public string? ImageUrl { get; init; }

    public bool TrackInventory { get; init; }
    [Range(0, 1000000)] public int? InventoryQuantity { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var requiresRate = Mode is MarketplaceListingMode.Rent or MarketplaceListingMode.BorrowOrRent;
        if (requiresRate && DailyRentalRate is null or <= 0)
            yield return new ValidationResult("Enter a daily rental rate.", [nameof(DailyRentalRate)]);
        if (!requiresRate && DailyRentalRate is not null)
            yield return new ValidationResult("A daily rate is only used for rental offers.", [nameof(DailyRentalRate)]);
        if (Kind == MarketplaceListingKind.Service && ServiceCategory is null)
            yield return new ValidationResult("Choose a service type.", [nameof(ServiceCategory)]);
        if (Kind == MarketplaceListingKind.Product && ServiceCategory is not null)
            yield return new ValidationResult("Service type is only used for service listings.", [nameof(ServiceCategory)]);
        if (TrackInventory && InventoryQuantity is null)
            yield return new ValidationResult("Enter the available quantity, or turn off inventory tracking to keep selling without a stock limit.", [nameof(InventoryQuantity)]);
        if (!TrackInventory && InventoryQuantity is not null)
            yield return new ValidationResult("Quantity is only used when inventory tracking is enabled.", [nameof(InventoryQuantity)]);
    }
}
