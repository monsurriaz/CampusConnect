using System.ComponentModel.DataAnnotations;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.API.Contracts.Marketplace;

public sealed class MarketplaceListingRequest
{
    [Required]
    [StringLength(120, MinimumLength = 4)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [StringLength(3000, MinimumLength = 10)]
    public string Description { get; init; } = string.Empty;

    [EnumDataType(typeof(MarketplaceCategory))]
    public MarketplaceCategory Category { get; init; }

    [EnumDataType(typeof(ItemCondition))]
    public ItemCondition Condition { get; init; }

    [Range(typeof(decimal), "0", "999999999")]
    public decimal Price { get; init; }

    [MaxLength(2048)]
    [RegularExpression("^/uploads/marketplace/[A-Za-z0-9_-]+\\.(jpg|png|webp)$")]
    public string? ImageUrl { get; init; }
}
