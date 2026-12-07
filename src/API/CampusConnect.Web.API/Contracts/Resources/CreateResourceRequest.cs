using System.ComponentModel.DataAnnotations;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.API.Contracts.Resources;

public sealed class CreateResourceRequest : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int ListingId { get; init; }

    [EnumDataType(typeof(ResourceRequestKind))]
    public ResourceRequestKind Kind { get; init; }

    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }

    [EnumDataType(typeof(ResourcePaymentMethod))]
    public ResourcePaymentMethod? PaymentMethod { get; init; }

    [MaxLength(100)]
    public string? PaymentTransactionId { get; init; }

    [MaxLength(500)]
    public string? Message { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate < StartDate)
            yield return new ValidationResult("Return date must be the same as or after the start date.", [nameof(EndDate)]);

        if (Kind == ResourceRequestKind.Borrow)
        {
            if (PaymentMethod is not null || !string.IsNullOrWhiteSpace(PaymentTransactionId))
                yield return new ValidationResult("Borrow requests do not include payment details.", [nameof(PaymentMethod)]);
            yield break;
        }

        if (PaymentMethod is null)
        {
            yield return new ValidationResult("Choose a payment method for a rental request.", [nameof(PaymentMethod)]);
        }
        else if (PaymentMethod != ResourcePaymentMethod.Cash && string.IsNullOrWhiteSpace(PaymentTransactionId))
        {
            yield return new ValidationResult("Enter the MFS transaction reference.", [nameof(PaymentTransactionId)]);
        }
        else if (PaymentMethod == ResourcePaymentMethod.Cash && !string.IsNullOrWhiteSpace(PaymentTransactionId))
        {
            yield return new ValidationResult("A transaction reference is only used for MFS payments.", [nameof(PaymentTransactionId)]);
        }
    }
}
