using System.ComponentModel.DataAnnotations;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.API.Contracts.Marketplace;

public sealed record CreatePurchaseRequest([Required] MarketplacePaymentMethod PaymentMethod,
    [Required, StringLength(120, MinimumLength = 3)] string TransactionId,
    [StringLength(1000)] string? Note);
public sealed record PurchaseDecisionRequest(bool Accept);
public sealed record PurchaseResponse(int Id, int ListingId, string ListingTitle, decimal Price,
    string BuyerUserId, string SellerUserId, MarketplacePaymentMethod PaymentMethod,
    string TransactionId, string? Note, MarketplacePurchaseStatus Status, DateTime CreatedAt, DateTime? RespondedAt);
