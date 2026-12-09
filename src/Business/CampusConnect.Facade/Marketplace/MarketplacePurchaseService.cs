using System.Data;
using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Marketplace;
using CampusConnect.Facade.Notifications;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.Marketplace;

public sealed class MarketplacePurchaseService(ApplicationDbContext db, IUserNotificationService notifications) : IMarketplacePurchaseService
{
    public Task<IReadOnlyList<PurchaseItem>> GetMineAsync(string userId, CancellationToken ct = default) =>
        Project(db.MarketplacePurchases.Where(x => x.BuyerUserId == userId).OrderByDescending(x => x.CreatedAt), ct);

    public Task<IReadOnlyList<PurchaseItem>> GetInboxAsync(string userId, CancellationToken ct = default) =>
        Project(db.MarketplacePurchases.Where(x => x.SellerUserId == userId).OrderByDescending(x => x.CreatedAt), ct);

    public async Task<PurchaseResult> GetByIdAsync(int purchaseId, string userId, CancellationToken ct = default)
    {
        var item = await db.MarketplacePurchases.Where(x => x.MarketplacePurchaseId == purchaseId
            && (x.BuyerUserId == userId || x.SellerUserId == userId)).Select(x => x.MarketplacePurchaseId).SingleOrDefaultAsync(ct);
        return item == 0 ? new(null, "Purchase order not found.", NotFound: true) : new(await ProjectOne(item, ct), null);
    }

    public async Task<PurchaseResult> CreateAsync(int listingId, string buyerId, PurchaseInput input, CancellationToken ct = default)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () => await CreateCoreAsync(listingId, buyerId, input, ct));
    }

    private async Task<PurchaseResult> CreateCoreAsync(int listingId, string buyerId, PurchaseInput input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var listing = await db.MarketplaceListings.SingleOrDefaultAsync(x => x.MarketplaceListingId == listingId, ct);
        if (listing is null || listing.Status != MarketplaceListingStatus.Available || listing.Mode != MarketplaceListingMode.Sale)
            return new(null, "This item is no longer available.", NotFound: true);
        if (listing.SellerUserId == buyerId) return new(null, "You cannot purchase your own listing.", Forbidden: true);
        if (!Enum.IsDefined(input.PaymentMethod) || string.IsNullOrWhiteSpace(input.TransactionId) || input.TransactionId.Trim().Length > 120)
            return new(null, "Enter a valid payment method and transaction ID.");
        if (input.Quantity < 1 || input.Quantity > 1000) return new(null, "Choose a quantity between 1 and 1,000.");
        if (listing.TrackInventory && (listing.InventoryQuantity ?? 0) < input.Quantity)
            return new(null, "There is not enough stock for that quantity.");
        var alreadyPending = await db.MarketplacePurchases.AnyAsync(x => x.MarketplaceListingId == listingId && x.BuyerUserId == buyerId && x.Status == MarketplacePurchaseStatus.Pending, ct);
        if (alreadyPending) return new(null, "You already have a pending purchase request for this item.");
        var purchase = new MarketplacePurchase { MarketplaceListingId = listingId, BuyerUserId = buyerId, SellerUserId = listing.SellerUserId,
            PaymentMethod = input.PaymentMethod, TransactionId = input.TransactionId.Trim(), Note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim(), Status = MarketplacePurchaseStatus.Pending, Quantity = input.Quantity };
        if (listing.TrackInventory) listing.InventoryQuantity -= input.Quantity;
        db.MarketplacePurchases.Add(purchase);
        await db.SaveChangesAsync(ct);
        notifications.Add(listing.SellerUserId, UserNotificationType.MarketplaceRequest, "New marketplace request",
            $"A student requested {listing.Title}.", $"/marketplace/orders/{purchase.MarketplacePurchaseId}");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(await ProjectOne(purchase.MarketplacePurchaseId, ct), null);
    }

    public async Task<PurchaseResult> RespondAsync(int purchaseId, string sellerId, bool accept, CancellationToken ct = default)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var purchase = await db.MarketplacePurchases.Include(x => x.Listing)
                .SingleOrDefaultAsync(x => x.MarketplacePurchaseId == purchaseId, ct);
            if (purchase is null) return new PurchaseResult(null, "Purchase request not found.", NotFound: true);
            if (purchase.SellerUserId != sellerId) return new PurchaseResult(null, "You cannot respond to this purchase request.", Forbidden: true);
            if (purchase.Status != MarketplacePurchaseStatus.Pending) return new PurchaseResult(null, "This purchase request has already been decided.");
            if (accept && purchase.Listing.Status != MarketplaceListingStatus.Available)
                return new PurchaseResult(null, "This item is no longer available; another request may have been completed.");
            purchase.Status = accept ? MarketplacePurchaseStatus.Accepted : MarketplacePurchaseStatus.Declined;
            purchase.RespondedAt = DateTime.UtcNow;
            if (accept)
            {
                var otherPending = await db.MarketplacePurchases.Where(x => x.MarketplaceListingId == purchase.MarketplaceListingId && x.MarketplacePurchaseId != purchaseId && x.Status == MarketplacePurchaseStatus.Pending).ToListAsync(ct);
                foreach (var other in otherPending)
                {
                    other.Status = MarketplacePurchaseStatus.Declined;
                    other.RespondedAt = DateTime.UtcNow;
                    if (purchase.Listing.TrackInventory)
                        purchase.Listing.InventoryQuantity = (purchase.Listing.InventoryQuantity ?? 0) + other.Quantity;
                    notifications.Add(other.BuyerUserId, UserNotificationType.MarketplaceRequest,
                        "Your marketplace request was declined", $"{purchase.Listing.Title} is no longer available.", $"/marketplace/orders/{other.MarketplacePurchaseId}");
                }
                if (purchase.Listing.TrackInventory && purchase.Listing.InventoryQuantity == 0)
                    purchase.Listing.Status = MarketplaceListingStatus.Sold;
            }
        else if (purchase.Listing.TrackInventory)
            purchase.Listing.InventoryQuantity = (purchase.Listing.InventoryQuantity ?? 0) + purchase.Quantity;
            notifications.Add(purchase.BuyerUserId, UserNotificationType.MarketplaceRequest,
                accept ? "Your marketplace request was accepted" : "Your marketplace request was declined",
                $"{purchase.Listing.Title} · {purchase.Status}.", $"/marketplace/orders/{purchase.MarketplacePurchaseId}");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new PurchaseResult(await ProjectOne(purchaseId, ct), null);
        });
    }

    public async Task<PurchaseResult> MarkDeliveredAsync(int purchaseId, string sellerId, CancellationToken ct = default)
    {
        var purchase = await db.MarketplacePurchases.Include(x => x.Listing)
            .SingleOrDefaultAsync(x => x.MarketplacePurchaseId == purchaseId, ct);
        if (purchase is null) return new(null, "Purchase order not found.", NotFound: true);
        if (purchase.SellerUserId != sellerId) return new(null, "Only the seller can mark this order delivered.", Forbidden: true);
        if (purchase.Status != MarketplacePurchaseStatus.Accepted) return new(null, "Only an accepted order can be marked delivered.");
        purchase.Status = MarketplacePurchaseStatus.Delivered;
        purchase.RespondedAt = DateTime.UtcNow;
        notifications.Add(purchase.BuyerUserId, UserNotificationType.MarketplaceRequest, "Your order was marked delivered",
            $"{purchase.Listing.Title} was marked delivered. The order discussion is now read-only.", $"/marketplace/orders/{purchase.MarketplacePurchaseId}");
        await db.SaveChangesAsync(ct);
        return new(await ProjectOne(purchaseId, ct), null);
    }

    private async Task<IReadOnlyList<PurchaseItem>> Project(IQueryable<MarketplacePurchase> query, CancellationToken ct) =>
        await query.Select(x => new PurchaseItem(x.MarketplacePurchaseId, x.MarketplaceListingId, x.Listing.Title, x.Listing.Price,
            x.BuyerUserId, x.SellerUserId, x.PaymentMethod, x.TransactionId, x.Note, x.Status, x.CreatedAt, x.RespondedAt, x.Quantity)).ToListAsync(ct);

    private async Task<PurchaseItem> ProjectOne(int id, CancellationToken ct) =>
        (await Project(db.MarketplacePurchases.Where(x => x.MarketplacePurchaseId == id), ct)).Single();
}
