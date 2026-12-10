using CampusConnect.Entities.Enums;

namespace CampusConnect.Facade.Marketplace;

public sealed record PurchaseItem(int Id, int ListingId, string ListingTitle, decimal Price,
    string BuyerUserId, string SellerUserId, MarketplacePaymentMethod PaymentMethod,
    string TransactionId, string? Note, MarketplacePurchaseStatus Status, DateTime CreatedAt, DateTime? RespondedAt, int Quantity = 1);
public sealed record PurchaseInput(MarketplacePaymentMethod PaymentMethod, string TransactionId, string? Note, int Quantity = 1);
public sealed record PurchaseResult(PurchaseItem? Item, string? Error, bool NotFound = false, bool Forbidden = false)
{
    public bool Succeeded => Item is not null;
}
public interface IMarketplacePurchaseService
{
    Task<IReadOnlyList<PurchaseItem>> GetMineAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PurchaseItem>> GetInboxAsync(string userId, CancellationToken cancellationToken = default);
    Task<PurchaseResult> GetByIdAsync(int purchaseId, string userId, CancellationToken cancellationToken = default);
    Task<PurchaseResult> CreateAsync(int listingId, string buyerId, PurchaseInput input, CancellationToken cancellationToken = default);
    Task<PurchaseResult> RespondAsync(int purchaseId, string sellerId, bool accept, CancellationToken cancellationToken = default);
    Task<PurchaseResult> MarkDeliveredAsync(int purchaseId, string sellerId, CancellationToken cancellationToken = default);
}
