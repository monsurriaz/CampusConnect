using CampusConnect.Entities.Common;

namespace CampusConnect.Entities.Authorization;

public class Permission : BaseEntity
{
    public int PermissionId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Module { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<RolePermission> RolePermissions { get; set; }
        = new HashSet<RolePermission>();

    public ICollection<UserPermission> UserPermissions { get; set; }
        = new HashSet<UserPermission>();
}