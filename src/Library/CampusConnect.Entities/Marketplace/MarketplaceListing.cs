using CampusConnect.Entities.Common;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Entities.Marketplace;

public sealed class MarketplaceListing : BaseEntity
{
    public int MarketplaceListingId { get; set; }
    public string SellerUserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public MarketplaceListingKind Kind { get; set; } = MarketplaceListingKind.Product;
    public MarketplaceServiceCategory? ServiceCategory { get; set; }
    public MarketplaceCategory Category { get; set; }
    public ItemCondition Condition { get; set; }
    public decimal Price { get; set; }

    public MarketplaceListingMode Mode { get; set; } = MarketplaceListingMode.Sale;

    public decimal? DailyRentalRate { get; set; }

    public bool TrackInventory { get; set; }
    public int? InventoryQuantity { get; set; }

    public string? ImageUrl { get; set; }

    public string? ReviewNotes { get; set; }

    public string? ReviewerUserId { get; set; }

    public DateTime? ReviewedAt { get; set; }
    public MarketplaceListingStatus Status { get; set; } = MarketplaceListingStatus.Available;
}
