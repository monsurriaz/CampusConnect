using System.ComponentModel.DataAnnotations;
using CampusConnect.Entities.Enums;
using CampusConnect.Web.UI.Models.Marketplace;

namespace CampusConnect.Web.UI.Models.Resources;

public sealed class ResourceBrowseViewModel
{
    public string? Search { get; init; }
    public MarketplaceCategory? Category { get; init; }
    public IReadOnlyList<MarketplaceApiListing> Offers { get; init; } = [];
}

public sealed class ResourceOfferFormViewModel : IValidatableObject
{
    [Required, StringLength(120, MinimumLength = 4)]
    [Display(Name = "Resource name")]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(3000, MinimumLength = 10)]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [EnumDataType(typeof(MarketplaceCategory))]
    public MarketplaceCategory Category { get; set; }

    [EnumDataType(typeof(ItemCondition))]
    public ItemCondition Condition { get; set; } = ItemCondition.Good;

    [EnumDataType(typeof(MarketplaceListingMode))]
    public MarketplaceListingMode Mode { get; set; } = MarketplaceListingMode.Borrow;

    [Range(typeof(decimal), "0.01", "999999999")]
    [Display(Name = "Rental rate per day (BDT)")]
    public decimal? DailyRentalRate { get; set; }

    [Display(Name = "Track available quantity")]
    public bool TrackInventory { get; set; }

    [Range(0, 1000000)]
    [Display(Name = "Available quantity")]
    public int? InventoryQuantity { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var needsRate = Mode is MarketplaceListingMode.Rent or MarketplaceListingMode.BorrowOrRent;
        if (needsRate && DailyRentalRate is null or <= 0)
            yield return new ValidationResult("Enter the daily rental rate.", [nameof(DailyRentalRate)]);
        if (!needsRate && DailyRentalRate is not null)
            yield return new ValidationResult("Borrow-only offers do not need a rental rate.", [nameof(DailyRentalRate)]);
    }
}

public sealed class ResourceRequestFormViewModel : IValidatableObject
{
    public int ListingId { get; set; }

    [EnumDataType(typeof(ResourceRequestKind))]
    public ResourceRequestKind Kind { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Start date")]
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);

    [DataType(DataType.Date)]
    [Display(Name = "Return date")]
    public DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2);

    [EnumDataType(typeof(ResourcePaymentMethod))]
    [Display(Name = "Payment method")]
    public ResourcePaymentMethod? PaymentMethod { get; set; }

    [MaxLength(100)]
    [Display(Name = "MFS transaction reference")]
    public string? PaymentTransactionId { get; set; }

    [MaxLength(500)]
    [Display(Name = "Message to owner (optional)")]
    public string? Message { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate < StartDate)
            yield return new ValidationResult("Return date must be the same as or after the start date.", [nameof(EndDate)]);
        if (Kind == ResourceRequestKind.Borrow)
        {
            if (PaymentMethod is not null || !string.IsNullOrWhiteSpace(PaymentTransactionId))
                yield return new ValidationResult("Borrow requests do not use payment details.", [nameof(PaymentMethod)]);
            yield break;
        }

        if (PaymentMethod is null)
            yield return new ValidationResult("Choose a payment method for a rental.", [nameof(PaymentMethod)]);
        else if (PaymentMethod != ResourcePaymentMethod.Cash && string.IsNullOrWhiteSpace(PaymentTransactionId))
            yield return new ValidationResult("Enter the MFS transaction reference.", [nameof(PaymentTransactionId)]);
        else if (PaymentMethod == ResourcePaymentMethod.Cash && !string.IsNullOrWhiteSpace(PaymentTransactionId))
            yield return new ValidationResult("A transaction reference is only needed for MFS payments.", [nameof(PaymentTransactionId)]);
    }
}

public sealed record ResourceDetailsViewModel(MarketplaceApiListing Offer, bool IsOwner);

public sealed record ResourceRequestPageViewModel(
    MarketplaceApiListing Offer,
    ResourceRequestFormViewModel Form);

public sealed record ResourceRequestApiInput(
    int ListingId,
    ResourceRequestKind Kind,
    DateOnly StartDate,
    DateOnly EndDate,
    ResourcePaymentMethod? PaymentMethod,
    string? PaymentTransactionId,
    string? Message);

public sealed record ResourceRequestDecisionApiInput(bool Accept, string? DecisionNote);

public sealed record ResourceRequestApiItem(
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
