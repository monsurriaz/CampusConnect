using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.UI.Models.Auth;

public sealed class LoginViewModel
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    [Display(Name = "Email address")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Keep me signed in")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
