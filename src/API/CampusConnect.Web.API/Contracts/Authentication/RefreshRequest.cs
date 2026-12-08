using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.API.Contracts.Authentication;

public sealed class RefreshRequest
{
    [Required, StringLength(200)]
    public string RefreshToken { get; init; } = string.Empty;
}
