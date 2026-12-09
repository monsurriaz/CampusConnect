using CampusConnect.Entities.Enums;

namespace CampusConnect.Facade.Marketplace;

public sealed record MarketplaceListingItem(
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

public sealed record MarketplaceListingInput(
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
    bool TrackInventory = false,
    int? InventoryQuantity = null);

public sealed record MarketplaceOperationResult(
    MarketplaceListingItem? Item,
    string? Error,
    bool NotFound = false,
    bool Forbidden = false)
{
    public bool Succeeded => Item is not null;
}

public interface IMarketplaceService
{
    Task<IReadOnlyList<MarketplaceListingItem>> BrowseAsync(
        string? search,
        MarketplaceCategory? category,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MarketplaceListingItem>> BrowseResourcesAsync(
        string? search,
        MarketplaceCategory? category,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MarketplaceListingItem>> GetMineAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MarketplaceListingItem>> GetMyResourcesAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MarketplaceListingItem>> GetPendingReviewAsync(
        CancellationToken cancellationToken = default);

    Task<MarketplaceListingItem?> GetByIdAsync(
        int listingId,
        string requesterUserId,
        CancellationToken cancellationToken = default);

    Task<MarketplaceOperationResult> CreateAsync(
        string userId,
        MarketplaceListingInput input,
        CancellationToken cancellationToken = default);

    Task<MarketplaceOperationResult> UpdateAsync(
        int listingId,
        string userId,
        MarketplaceListingInput input,
        CancellationToken cancellationToken = default);

    Task<MarketplaceOperationResult> SetStatusAsync(
        int listingId,
        string userId,
        MarketplaceListingStatus status,
        bool isModerator,
        CancellationToken cancellationToken = default);

    Task<MarketplaceOperationResult> ReviewAsync(
        int listingId,
        string reviewerUserId,
        bool approve,
        string? reviewNotes,
        CancellationToken cancellationToken = default);
}
