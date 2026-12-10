using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.API.Contracts.Marketplace;

public sealed record MarketplaceListingResponse(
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
    DateTime? ReviewedAt,
    bool TrackInventory = false,
    int? InventoryQuantity = null);
