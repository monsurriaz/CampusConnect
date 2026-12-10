using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Entities.Enums;

public enum CommunityPostVisibility
{
    VerifiedStudents = 0,
    [Display(Name = "Friends")]
    Connections = 1,
    Public = 2
}
