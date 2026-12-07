using CampusConnect.Entities.Common;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Entities.Resources;

public sealed class ResourceRequest : BaseEntity
{
    public int ResourceRequestId { get; set; }
    public int MarketplaceListingId { get; set; }
    public string RequesterUserId { get; set; } = string.Empty;
    public ResourceRequestKind Kind { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal? DailyRateAtRequest { get; set; }
    public decimal? TotalAmount { get; set; }
    public ResourcePaymentMethod? PaymentMethod { get; set; }
    public string? PaymentTransactionId { get; set; }
    public string? Message { get; set; }
    public ResourceRequestStatus Status { get; set; } = ResourceRequestStatus.Pending;
    public string? DecisionNote { get; set; }
    public DateTime? RespondedAt { get; set; }
}
