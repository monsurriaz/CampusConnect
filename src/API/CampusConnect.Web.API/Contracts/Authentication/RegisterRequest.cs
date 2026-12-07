using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.API.Contracts.Authentication;

public sealed class RegisterRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [StringLength(100, MinimumLength = 1)]
    public string? FirstName { get; init; }

    [StringLength(100, MinimumLength = 1)]
    public string? LastName { get; init; }

    [Required]
    [MinLength(8)]
    public string Password { get; init; } = string.Empty;
}
