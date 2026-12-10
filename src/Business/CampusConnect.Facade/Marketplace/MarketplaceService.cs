using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Marketplace;
using CampusConnect.Facade.Notifications;
using CampusConnect.Framework.Constants;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.Marketplace;

public sealed class MarketplaceService(ApplicationDbContext dbContext, IAdminNotificationService adminNotifications) : IMarketplaceService
{
    public async Task<IReadOnlyList<MarketplaceListingItem>> BrowseAsync(
        string? search,
        MarketplaceCategory? category,
        CancellationToken cancellationToken = default)
    {
        var query = from listing in dbContext.MarketplaceListings.AsNoTracking()
                    join seller in dbContext.Users.AsNoTracking() on listing.SellerUserId equals seller.Id
                    where listing.Status == MarketplaceListingStatus.Available
                        && listing.Mode == MarketplaceListingMode.Sale
                    select new { Listing = listing, SellerEmail = seller.Email! };
        if (category.HasValue)
        {
            query = query.Where(item => item.Listing.Category == category.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.Listing.Title.Contains(term)
                || item.Listing.Description.Contains(term));
        }

        var matches = await query
            .OrderByDescending(item => item.Listing.CreatedAt)
            .ToListAsync(cancellationToken);
        return matches.Select(item => ToItem(item.Listing, item.SellerEmail)).ToArray();
    }

    public async Task<IReadOnlyList<MarketplaceListingItem>> BrowseResourcesAsync(
        string? search,
        MarketplaceCategory? category,
        CancellationToken cancellationToken = default)
    {
        var query = from listing in dbContext.MarketplaceListings.AsNoTracking()
                    join seller in dbContext.Users.AsNoTracking() on listing.SellerUserId equals seller.Id
                    where listing.Status == MarketplaceListingStatus.Available
                        && listing.Mode != MarketplaceListingMode.Sale
                    select new { Listing = listing, SellerEmail = seller.Email! };
        if (category.HasValue) query = query.Where(item => item.Listing.Category == category.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.Listing.Title.Contains(term)
                || item.Listing.Description.Contains(term));
        }
        var matches = await query.OrderByDescending(item => item.Listing.CreatedAt)
            .ToListAsync(cancellationToken);
        return matches.Select(item => ToItem(item.Listing, item.SellerEmail)).ToArray();
    }

    public async Task<IReadOnlyList<MarketplaceListingItem>> GetMineAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var listings = await (from listing in dbContext.MarketplaceListings.AsNoTracking()
                              join seller in dbContext.Users.AsNoTracking() on listing.SellerUserId equals seller.Id
                              where listing.SellerUserId == userId && listing.Mode == MarketplaceListingMode.Sale
                              orderby listing.CreatedAt descending
                              select new { Listing = listing, SellerEmail = seller.Email! })
            .ToListAsync(cancellationToken);
        return listings.Select(item => ToItem(item.Listing, item.SellerEmail)).ToArray();
    }

    public async Task<IReadOnlyList<MarketplaceListingItem>> GetMyResourcesAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var listings = await (from listing in dbContext.MarketplaceListings.AsNoTracking()
                              join seller in dbContext.Users.AsNoTracking() on listing.SellerUserId equals seller.Id
                              where listing.SellerUserId == userId && listing.Mode != MarketplaceListingMode.Sale
                              orderby listing.CreatedAt descending
                              select new { Listing = listing, SellerEmail = seller.Email! })
            .ToListAsync(cancellationToken);
        return listings.Select(item => ToItem(item.Listing, item.SellerEmail)).ToArray();
    }

    public async Task<IReadOnlyList<MarketplaceListingItem>> GetPendingReviewAsync(
        CancellationToken cancellationToken = default)
    {
        var listings = await (from listing in dbContext.MarketplaceListings.AsNoTracking()
                              join seller in dbContext.Users.AsNoTracking() on listing.SellerUserId equals seller.Id
                              where listing.Status == MarketplaceListingStatus.PendingReview
                              orderby listing.CreatedAt
                              select new { Listing = listing, SellerEmail = seller.Email! })
            .ToListAsync(cancellationToken);
        return listings.Select(item => ToItem(item.Listing, item.SellerEmail)).ToArray();
    }

    public async Task<MarketplaceListingItem?> GetByIdAsync(
        int listingId,
        string requesterUserId,
        CancellationToken cancellationToken = default)
    {
        var item = await (from listing in dbContext.MarketplaceListings.AsNoTracking()
                          join seller in dbContext.Users.AsNoTracking() on listing.SellerUserId equals seller.Id
                          where listing.MarketplaceListingId == listingId
                              && (listing.Status == MarketplaceListingStatus.Available
                                  || listing.SellerUserId == requesterUserId
                                  || dbContext.MarketplacePurchases.Any(purchase => purchase.MarketplaceListingId == listingId
                                      && purchase.BuyerUserId == requesterUserId))
                          select new { Listing = listing, SellerEmail = seller.Email! })
            .SingleOrDefaultAsync(cancellationToken);
        return item is null ? null : ToItem(item.Listing, item.SellerEmail);
    }

    public async Task<MarketplaceOperationResult> CreateAsync(
        string userId,
        MarketplaceListingInput input,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidInput(input)) return new(null, "The listing mode and daily rate are inconsistent.");
        var isVerified = await dbContext.StudentVerifications.AnyAsync(item =>
            item.UserId == userId && item.Status == StudentVerificationStatus.Approved,
            cancellationToken);
        if (!isVerified)
        {
            return new(null, "Only verified students can publish marketplace listings.", Forbidden: true);
        }

        var seller = await dbContext.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new { user.Email })
            .SingleOrDefaultAsync(cancellationToken);
        if (seller?.Email is null)
        {
            return new(null, "The signed-in account could not be found.", Forbidden: true);
        }

        var listing = new MarketplaceListing
        {
            SellerUserId = userId,
            Title = input.Title.Trim(),
            Description = input.Description.Trim(),
            Kind = input.Kind,
            ServiceCategory = input.ServiceCategory,
            Category = input.Category,
            Condition = input.Condition,
            Price = input.Mode == MarketplaceListingMode.Sale ? input.Price : 0,
            Mode = input.Mode,
            DailyRentalRate = input.Mode is MarketplaceListingMode.Rent or MarketplaceListingMode.BorrowOrRent
                ? input.DailyRentalRate : null,
            TrackInventory = input.TrackInventory,
            InventoryQuantity = input.TrackInventory ? input.InventoryQuantity : null,
            ImageUrl = input.ImageUrl,
            Status = MarketplaceListingStatus.PendingReview
        };
        dbContext.MarketplaceListings.Add(listing);
        await dbContext.SaveChangesAsync(cancellationToken);
        await adminNotifications.NotifyAllAdminsAsync("Marketplace listing needs review",
            $"A new listing, “{listing.Title}”, is waiting for approval.", "/admin/listings", ApplicationPermissions.ListingModerate, cancellationToken);
        return new(ToItem(listing, seller.Email), null);
    }

    public async Task<MarketplaceOperationResult> UpdateAsync(
        int listingId,
        string userId,
        MarketplaceListingInput input,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidInput(input)) return new(null, "The listing mode and daily rate are inconsistent.");
        var listing = await dbContext.MarketplaceListings.SingleOrDefaultAsync(
            item => item.MarketplaceListingId == listingId,
            cancellationToken);
        if (listing is null)
        {
            return new(null, "The listing could not be found.", NotFound: true);
        }

        if (listing.SellerUserId != userId
            || listing.Status is MarketplaceListingStatus.Sold or MarketplaceListingStatus.Removed)
        {
            return new(null, "Only the seller can edit a listing that is still under their control.", Forbidden: true);
        }

        listing.Title = input.Title.Trim();
        listing.Description = input.Description.Trim();
        listing.Kind = input.Kind;
        listing.ServiceCategory = input.ServiceCategory;
        listing.Category = input.Category;
        listing.Condition = input.Condition;
        listing.Price = input.Mode == MarketplaceListingMode.Sale ? input.Price : 0;
        listing.Mode = input.Mode;
        listing.DailyRentalRate = input.Mode is MarketplaceListingMode.Rent or MarketplaceListingMode.BorrowOrRent
            ? input.DailyRentalRate : null;
        listing.TrackInventory = input.TrackInventory;
        listing.InventoryQuantity = input.TrackInventory ? input.InventoryQuantity : null;
        if (input.ImageUrl is not null) listing.ImageUrl = input.ImageUrl;
        listing.Status = MarketplaceListingStatus.PendingReview;
        listing.ReviewNotes = null;
        listing.ReviewerUserId = null;
        listing.ReviewedAt = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        await adminNotifications.NotifyAllAdminsAsync("Marketplace listing needs review",
            $"An updated listing, “{listing.Title}”, is waiting for approval.", "/admin/listings", ApplicationPermissions.ListingModerate, cancellationToken);

        var sellerEmail = await dbContext.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => user.Email!)
            .SingleAsync(cancellationToken);
        return new(ToItem(listing, sellerEmail), null);
    }

    public async Task<MarketplaceOperationResult> SetStatusAsync(
        int listingId,
        string userId,
        MarketplaceListingStatus status,
        bool isModerator,
        CancellationToken cancellationToken = default)
    {
        var listing = await dbContext.MarketplaceListings.SingleOrDefaultAsync(
            item => item.MarketplaceListingId == listingId,
            cancellationToken);
        if (listing is null)
        {
            return new(null, "The listing could not be found.", NotFound: true);
        }

        if (!isModerator && listing.SellerUserId != userId)
        {
            return new(null, "Only the seller can change this listing.", Forbidden: true);
        }

        if (listing.Status == MarketplaceListingStatus.Removed && !isModerator)
        {
            return new(null, "This listing is no longer available.", Forbidden: true);
        }

        if (!isModerator
            && (status is not (MarketplaceListingStatus.Sold or MarketplaceListingStatus.Removed)
                || (status == MarketplaceListingStatus.Sold && listing.Status != MarketplaceListingStatus.Available)))
        {
            return new(null, "Sellers can mark available listings as sold or withdraw their own listing.", Forbidden: true);
        }

        if (isModerator && status != MarketplaceListingStatus.Removed)
        {
            return new(null, "Moderators can remove listings through this action.", Forbidden: true);
        }

        if (!isModerator && status == MarketplaceListingStatus.Removed
            && listing.Mode != MarketplaceListingMode.Sale
            && await dbContext.ResourceRequests.AnyAsync(request =>
                request.MarketplaceListingId == listingId
                && (request.Status == ResourceRequestStatus.Pending
                    || request.Status == ResourceRequestStatus.Accepted),
                cancellationToken))
        {
            return new(null, "Resolve pending requests and complete active reservations before withdrawing this resource.");
        }

        listing.Status = status;
        await dbContext.SaveChangesAsync(cancellationToken);
        var sellerEmail = await dbContext.Users.AsNoTracking()
            .Where(user => user.Id == listing.SellerUserId)
            .Select(user => user.Email!)
            .SingleAsync(cancellationToken);
        return new(ToItem(listing, sellerEmail), null);
    }

    public async Task<MarketplaceOperationResult> ReviewAsync(
        int listingId,
        string reviewerUserId,
        bool approve,
        string? reviewNotes,
        CancellationToken cancellationToken = default)
    {
        var listing = await dbContext.MarketplaceListings.SingleOrDefaultAsync(
            item => item.MarketplaceListingId == listingId,
            cancellationToken);
        if (listing is null) return new(null, "The listing could not be found.", NotFound: true);
        if (listing.Status != MarketplaceListingStatus.PendingReview)
            return new(null, "This listing has already been reviewed.");
        if (!approve && string.IsNullOrWhiteSpace(reviewNotes))
            return new(null, "Add a reason before rejecting a listing.");

        listing.Status = approve ? MarketplaceListingStatus.Available : MarketplaceListingStatus.Rejected;
        listing.ReviewNotes = string.IsNullOrWhiteSpace(reviewNotes) ? null : reviewNotes.Trim();
        listing.ReviewerUserId = reviewerUserId;
        listing.ReviewedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var sellerEmail = await dbContext.Users.AsNoTracking()
            .Where(user => user.Id == listing.SellerUserId)
            .Select(user => user.Email!)
            .SingleAsync(cancellationToken);
        return new(ToItem(listing, sellerEmail), null);
    }

    private static bool IsValidInput(MarketplaceListingInput input)
    {
        if (!Enum.IsDefined(input.Mode) || !Enum.IsDefined(input.Kind)) return false;
        if (input.Kind == MarketplaceListingKind.Service)
        {
            if (input.ServiceCategory is null || !Enum.IsDefined(input.ServiceCategory.Value)) return false;
        }
        else if (input.ServiceCategory is not null) return false;
        var needsRentalRate = input.Mode is MarketplaceListingMode.Rent or MarketplaceListingMode.BorrowOrRent;
        if (input.TrackInventory && (input.InventoryQuantity is null or < 0)) return false;
        if (!input.TrackInventory && input.InventoryQuantity is not null) return false;
        if (input.TrackInventory && (input.Mode != MarketplaceListingMode.Sale || input.Kind != MarketplaceListingKind.Product)) return false;
        return needsRentalRate
            ? input.DailyRentalRate is > 0
            : input.DailyRentalRate is null;
    }

    private static MarketplaceListingItem ToItem(MarketplaceListing listing, string sellerEmail) =>
        new(
            listing.MarketplaceListingId,
            listing.SellerUserId,
            sellerEmail,
            listing.Title,
            listing.Description,
            listing.Kind,
            listing.ServiceCategory,
            listing.Category,
            listing.Condition,
            listing.Price,
            listing.Mode,
            listing.DailyRentalRate,
            listing.ImageUrl,
            listing.Status,
            listing.CreatedAt,
            listing.ReviewNotes,
            listing.ReviewedAt,
            listing.TrackInventory,
            listing.InventoryQuantity);
}
