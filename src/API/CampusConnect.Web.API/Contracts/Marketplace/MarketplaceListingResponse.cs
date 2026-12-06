using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.API.Contracts.Marketplace;

public sealed record MarketplaceListingResponse(
    int Id,
    string SellerUserId,
    string SellerEmail,
    string Title,
    string Description,
    MarketplaceCategory Category,
    ItemCondition Condition,
    decimal Price,
    string? ImageUrl,
    MarketplaceListingStatus Status,
    DateTime CreatedAt,
    string? ReviewNotes,
    DateTime? ReviewedAt);
