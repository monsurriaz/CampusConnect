using System.ComponentModel.DataAnnotations;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.API.Contracts.Marketplace;

public sealed class SetMarketplaceListingStatusRequest
{
    [EnumDataType(typeof(MarketplaceListingStatus))]
    public MarketplaceListingStatus Status { get; init; }
}
