using CampusConnect.Entities.Common;

namespace CampusConnect.Entities.Authorization;

public sealed class AuthenticationRefreshToken : BaseEntity
{
    public int AuthenticationRefreshTokenId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}
