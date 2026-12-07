using CampusConnect.Entities.Enums;

namespace CampusConnect.Facade.Resources;

public sealed record CreateResourceRequestInput(
    ResourceRequestKind Kind,
    DateOnly StartDate,
    DateOnly EndDate,
    ResourcePaymentMethod? PaymentMethod,
    string? PaymentTransactionId,
    string? Message);

public sealed record ResourceRequestItem(
    int Id,
    int ListingId,
    string ListingTitle,
    MarketplaceListingMode ListingMode,
    string OwnerUserId,
    string OwnerEmail,
    string RequesterUserId,
    string RequesterEmail,
    ResourceRequestKind Kind,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal? DailyRate,
    decimal? TotalAmount,
    ResourcePaymentMethod? PaymentMethod,
    string? PaymentTransactionId,
    string? Message,
    ResourceRequestStatus Status,
    string? DecisionNote,
    DateTime RequestedAt,
    DateTime? RespondedAt);

public sealed record ResourceRequestOperationResult(
    ResourceRequestItem? Item,
    string? Error,
    bool NotFound = false,
    bool Forbidden = false)
{
    public bool Succeeded => Item is not null;
}

public interface IResourceRequestService
{
    Task<IReadOnlyList<ResourceRequestItem>> GetMineAsync(
        string requesterUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ResourceRequestItem>> GetInboxAsync(
        string ownerUserId,
        CancellationToken cancellationToken = default);

    Task<ResourceRequestOperationResult> CreateAsync(
        int listingId,
        string requesterUserId,
        CreateResourceRequestInput input,
        CancellationToken cancellationToken = default);

    Task<ResourceRequestOperationResult> RespondAsync(
        int requestId,
        string ownerUserId,
        bool accept,
        string? decisionNote,
        CancellationToken cancellationToken = default);

    Task<ResourceRequestOperationResult> CompleteAsync(
        int requestId,
        string ownerUserId,
        CancellationToken cancellationToken = default);
}
