using System.ComponentModel.DataAnnotations;

namespace AddisHousing.Application.DTOs.Auth;

public class RegisterRequest
{
    [Required]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress]
    [MaxLength(256)]
    public string? Email { get; set; }

    [MaxLength(32)]
    public string? Phone { get; set; }

    [Required]
    [MinLength(8)]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(en|am)$", ErrorMessage = "PreferredLanguage must be 'en' or 'am'.")]
    public string PreferredLanguage { get; set; } = "en";

    public bool IsSeeker { get; set; }
    public bool IsOwner { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "You must agree to the Terms of Use.")]
    public bool AcceptTerms { get; set; }
}
