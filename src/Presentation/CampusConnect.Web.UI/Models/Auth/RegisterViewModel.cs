using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.UI.Models.Auth;

public sealed class RegisterViewModel
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    [Display(Name = "University or personal email")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [MinLength(8, ErrorMessage = "Use at least 8 characters.")]
    [Display(Name = "Create a password")]
    public string Password { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Your passwords don't match yet.")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
