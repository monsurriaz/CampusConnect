using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.API.Contracts.Resources;

public sealed record ResourceRequestResponse(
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
