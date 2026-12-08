using System.ComponentModel.DataAnnotations;
namespace CampusConnect.Entities.Enums;
public enum MarketplaceListingKind
{
    [Display(Name = "Product or item")] Product = 0,
    [Display(Name = "Service I provide")] Service = 1
}
