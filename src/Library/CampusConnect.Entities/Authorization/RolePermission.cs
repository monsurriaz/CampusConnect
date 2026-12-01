namespace CampusConnect.Entities.Authorization;

public class RolePermission
{
    public string RoleId { get; set; } = string.Empty;

    public int PermissionId { get; set; }

    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;

    public Permission Permission { get; set; } = null!;
}