namespace CampusConnect.Entities.Authorization;

public class UserPermission
{
    public string UserId { get; set; } = string.Empty;

    public int PermissionId { get; set; }

    public string? GrantedByUserId { get; set; }

    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;

    public Permission Permission { get; set; } = null!;
}