using CampusConnect.Entities.Authorization;
using CampusConnect.Entities.Students;
using Microsoft.AspNetCore.Identity;

namespace CampusConnect.DataAccess.Identity;

public class ApplicationUser : IdentityUser
{
    public StudentProfile? StudentProfile { get; set; }

    public ICollection<StudentVerification> StudentVerifications { get; set; }
        = new HashSet<StudentVerification>();

    public ICollection<UserPermission> UserPermissions { get; set; }
        = new HashSet<UserPermission>();

    public ICollection<UserPermission> GrantedPermissions { get; set; }
        = new HashSet<UserPermission>();
}