using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Entities.Enums;

public enum MarketplaceCategory
{
    Textbooks,
    Electronics,
    Computers,
    Stationery,
    Furniture,
    Clothing,
    [Display(Name = "Bags & backpacks")] BagsAndBackpacks,
    [Display(Name = "Civil & engineering")] CivilAndEngineering,
    [Display(Name = "Lab equipment")] LabEquipment,
    [Display(Name = "Tools & equipment")] ToolsAndEquipment,
    [Display(Name = "Sports & outdoor")] SportsAndOutdoor,
    Other
}
