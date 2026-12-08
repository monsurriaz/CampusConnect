using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Marketplace;
using CampusConnect.Entities.Resources;
using CampusConnect.Facade.Notifications;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.Resources;

public sealed class ResourceRequestService(ApplicationDbContext dbContext, IUserNotificationService notifications) : IResourceRequestService
{
    public async Task<IReadOnlyList<ResourceRequestItem>> GetMineAsync(
        string requesterUserId,
        CancellationToken cancellationToken = default)
    {
        var rows = await (
            from request in dbContext.ResourceRequests.AsNoTracking()
            join listing in dbContext.MarketplaceListings.AsNoTracking()
                on request.MarketplaceListingId equals listing.MarketplaceListingId
            join owner in dbContext.Users.AsNoTracking() on listing.SellerUserId equals owner.Id
            join requester in dbContext.Users.AsNoTracking() on request.RequesterUserId equals requester.Id
            where request.RequesterUserId == requesterUserId
            orderby request.CreatedAt descending
            select new RequestRow(request, listing, owner.Email!, requester.Email!))
            .ToListAsync(cancellationToken);
        return rows.Select(ToItem).ToArray();
    }

    public async Task<IReadOnlyList<ResourceRequestItem>> GetInboxAsync(
        string ownerUserId,
        CancellationToken cancellationToken = default)
    {
        var rows = await (
            from request in dbContext.ResourceRequests.AsNoTracking()
            join listing in dbContext.MarketplaceListings.AsNoTracking()
                on request.MarketplaceListingId equals listing.MarketplaceListingId
            join owner in dbContext.Users.AsNoTracking() on listing.SellerUserId equals owner.Id
            join requester in dbContext.Users.AsNoTracking() on request.RequesterUserId equals requester.Id
            where listing.SellerUserId == ownerUserId
            orderby request.Status, request.CreatedAt descending
            select new RequestRow(request, listing, owner.Email!, requester.Email!))
            .ToListAsync(cancellationToken);
        return rows.Select(ToItem).ToArray();
    }

    public async Task<ResourceRequestOperationResult> CreateAsync(
        int listingId,
        string requesterUserId,
        CreateResourceRequestInput input,
        CancellationToken cancellationToken = default)
    {
        var isVerified = await dbContext.StudentVerifications.AnyAsync(item =>
            item.UserId == requesterUserId && item.Status == StudentVerificationStatus.Approved,
            cancellationToken);
        if (!isVerified)
            return new(null, "Only verified students can send borrowing or rental requests.", Forbidden: true);

        var listing = await dbContext.MarketplaceListings.SingleOrDefaultAsync(
            item => item.MarketplaceListingId == listingId,
            cancellationToken);
        if (listing is null || listing.Status != MarketplaceListingStatus.Available)
            return new(null, "This resource is no longer available.", NotFound: true);
        if (listing.SellerUserId == requesterUserId)
            return new(null, "You cannot request your own resource.", Forbidden: true);
        if (!Allows(listing.Mode, input.Kind))
            return new(null, "This listing does not offer that option.", Forbidden: true);
        if (input.StartDate < DateOnly.FromDateTime(DateTime.UtcNow)
            || input.EndDate < input.StartDate)
            return new(null, "Choose valid start and return dates.");
        if (input.Kind == ResourceRequestKind.Rent && listing.DailyRentalRate is not > 0)
            return new(null, "This rental listing does not have a valid daily rate.");
        if (!IsPaymentInputValid(input))
            return new(null, "For rentals, choose a payment method. Enter a transaction reference for MFS payments, or choose Borrow to skip payment details.");

        var isReserved = await dbContext.ResourceRequests.AnyAsync(request =>
            request.MarketplaceListingId == listingId
            && request.Status == ResourceRequestStatus.Accepted
            && request.StartDate <= input.EndDate
            && request.EndDate >= input.StartDate,
            cancellationToken);
        if (isReserved)
            return new(null, "Those dates are already reserved. Choose another date range.");

        var request = new ResourceRequest
        {
            MarketplaceListingId = listingId,
            RequesterUserId = requesterUserId,
            Kind = input.Kind,
            StartDate = input.StartDate,
            EndDate = input.EndDate,
            DailyRateAtRequest = input.Kind == ResourceRequestKind.Rent ? listing.DailyRentalRate : null,
            TotalAmount = input.Kind == ResourceRequestKind.Rent
                ? CalculateTotal(listing.DailyRentalRate!.Value, input.StartDate, input.EndDate)
                : null,
            PaymentMethod = input.Kind == ResourceRequestKind.Rent ? input.PaymentMethod : null,
            PaymentTransactionId = input.Kind == ResourceRequestKind.Rent
                ? input.PaymentTransactionId?.Trim()
                : null,
            Message = input.Message?.Trim()
        };
        dbContext.ResourceRequests.Add(request);
        notifications.Add(listing.SellerUserId, UserNotificationType.ResourceRequest, "New borrow or rent request",
            $"A student requested {listing.Title}.", "/resources/inbox");
        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadResultAsync(request.ResourceRequestId, cancellationToken);
    }

    public async Task<ResourceRequestOperationResult> RespondAsync(
        int requestId,
        string ownerUserId,
        bool accept,
        string? decisionNote,
        CancellationToken cancellationToken = default)
    {
        var request = await dbContext.ResourceRequests
            .SingleOrDefaultAsync(item => item.ResourceRequestId == requestId, cancellationToken);
        if (request is null) return new(null, "The request could not be found.", NotFound: true);

        var listing = await dbContext.MarketplaceListings.SingleOrDefaultAsync(
            item => item.MarketplaceListingId == request.MarketplaceListingId,
            cancellationToken);
        if (listing is null || listing.SellerUserId != ownerUserId)
            return new(null, "Only the resource owner can respond to this request.", Forbidden: true);
        if (request.Status != ResourceRequestStatus.Pending)
            return new(null, "This request has already been answered.");
        if (accept)
        {
            if (listing.Status != MarketplaceListingStatus.Available)
                return new(null, "This resource is not currently available.");
            var hasConflict = await dbContext.ResourceRequests.AnyAsync(other =>
                other.ResourceRequestId != requestId
                && other.MarketplaceListingId == request.MarketplaceListingId
                && other.Status == ResourceRequestStatus.Accepted
                && other.StartDate <= request.EndDate
                && other.EndDate >= request.StartDate,
                cancellationToken);
            if (hasConflict)
                return new(null, "Another request has already been accepted for those dates.");
        }

        request.Status = accept ? ResourceRequestStatus.Accepted : ResourceRequestStatus.Declined;
        request.DecisionNote = string.IsNullOrWhiteSpace(decisionNote) ? null : decisionNote.Trim();
        request.RespondedAt = DateTime.UtcNow;
        notifications.Add(request.RequesterUserId, UserNotificationType.ResourceRequest,
            accept ? "Your borrow or rent request was accepted" : "Your borrow or rent request was declined",
            $"{listing.Title} · {request.Status}.", "/resources/requests");
        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadResultAsync(requestId, cancellationToken);
    }

    public async Task<ResourceRequestOperationResult> CompleteAsync(
        int requestId,
        string ownerUserId,
        CancellationToken cancellationToken = default)
    {
        var request = await dbContext.ResourceRequests.SingleOrDefaultAsync(
            item => item.ResourceRequestId == requestId,
            cancellationToken);
        if (request is null) return new(null, "The request could not be found.", NotFound: true);
        var isOwner = await dbContext.MarketplaceListings.AnyAsync(
            listing => listing.MarketplaceListingId == request.MarketplaceListingId
                && listing.SellerUserId == ownerUserId,
            cancellationToken);
        if (!isOwner) return new(null, "Only the resource owner can complete this request.", Forbidden: true);
        if (request.Status != ResourceRequestStatus.Accepted)
            return new(null, "Only accepted requests can be marked returned.");

        request.Status = ResourceRequestStatus.Completed;
        request.RespondedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadResultAsync(requestId, cancellationToken);
    }

    private async Task<ResourceRequestOperationResult> LoadResultAsync(
        int requestId,
        CancellationToken cancellationToken)
    {
        var row = await (
            from request in dbContext.ResourceRequests.AsNoTracking()
            join listing in dbContext.MarketplaceListings.AsNoTracking()
                on request.MarketplaceListingId equals listing.MarketplaceListingId
            join owner in dbContext.Users.AsNoTracking() on listing.SellerUserId equals owner.Id
            join requester in dbContext.Users.AsNoTracking() on request.RequesterUserId equals requester.Id
            where request.ResourceRequestId == requestId
            select new RequestRow(request, listing, owner.Email!, requester.Email!))
            .SingleOrDefaultAsync(cancellationToken);
        return row is null
            ? new(null, "The request could not be loaded.", NotFound: true)
            : new(ToItem(row), null);
    }

    private static ResourceRequestItem ToItem(RequestRow row) => new(
        row.Request.ResourceRequestId,
        row.Listing.MarketplaceListingId,
        row.Listing.Title,
        row.Listing.Mode,
        row.Listing.SellerUserId,
        row.OwnerEmail,
        row.Request.RequesterUserId,
        row.RequesterEmail,
        row.Request.Kind,
        row.Request.StartDate,
        row.Request.EndDate,
        row.Request.DailyRateAtRequest,
        row.Request.TotalAmount,
        row.Request.PaymentMethod,
        row.Request.PaymentTransactionId,
        row.Request.Message,
        row.Request.Status,
        row.Request.DecisionNote,
        row.Request.CreatedAt,
        row.Request.RespondedAt);

    private static bool Allows(MarketplaceListingMode mode, ResourceRequestKind kind) =>
        kind == ResourceRequestKind.Borrow
            ? mode is MarketplaceListingMode.Borrow or MarketplaceListingMode.BorrowOrRent
            : mode is MarketplaceListingMode.Rent or MarketplaceListingMode.BorrowOrRent;

    private static bool IsPaymentInputValid(CreateResourceRequestInput input)
    {
        if (input.Kind == ResourceRequestKind.Borrow)
            return input.PaymentMethod is null && string.IsNullOrWhiteSpace(input.PaymentTransactionId);
        if (input.PaymentMethod is null) return false;
        var isMfs = input.PaymentMethod != ResourcePaymentMethod.Cash;
        return isMfs
            ? !string.IsNullOrWhiteSpace(input.PaymentTransactionId)
            : string.IsNullOrWhiteSpace(input.PaymentTransactionId);
    }

    private static decimal CalculateTotal(decimal rate, DateOnly startDate, DateOnly endDate)
    {
        var days = endDate.DayNumber - startDate.DayNumber + 1;
        return decimal.Round(rate * days, 2, MidpointRounding.AwayFromZero);
    }

    private sealed record RequestRow(
        ResourceRequest Request,
        MarketplaceListing Listing,
        string OwnerEmail,
        string RequesterEmail);
}
