using System.ComponentModel.DataAnnotations;
namespace CampusConnect.Entities.Enums;
public enum MarketplaceServiceCategory
{
    [Display(Name = "Tutoring")] Tutoring = 1,
    [Display(Name = "Graphic design")] GraphicDesign = 2,
    [Display(Name = "Web development")] WebDevelopment = 3,
    [Display(Name = "Programming help")] ProgrammingHelp = 4,
    [Display(Name = "Photography")] Photography = 5,
    [Display(Name = "Video editing")] VideoEditing = 6,
    [Display(Name = "Writing and editing")] Writing = 7,
    [Display(Name = "Presentation design")] PresentationDesign = 8,
    [Display(Name = "Other service")] Other = 9
}
