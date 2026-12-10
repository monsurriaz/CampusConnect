using CampusConnect.Entities.Common;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Entities.Marketplace;

public sealed class MarketplacePurchase : BaseEntity
{
    public int MarketplacePurchaseId { get; set; }
    public int MarketplaceListingId { get; set; }
    public MarketplaceListing Listing { get; set; } = null!;
    public string BuyerUserId { get; set; } = string.Empty;
    public string SellerUserId { get; set; } = string.Empty;
    public MarketplacePaymentMethod PaymentMethod { get; set; }
    public string TransactionId { get; set; } = string.Empty;
    public string? Note { get; set; }
    public int Quantity { get; set; } = 1;
    public MarketplacePurchaseStatus Status { get; set; } = MarketplacePurchaseStatus.Pending;
    public DateTime? RespondedAt { get; set; }
}
