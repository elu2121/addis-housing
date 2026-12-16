using System.ComponentModel.DataAnnotations;

namespace AddisHousing.Application.DTOs.Auth;

public class UpdateProfileRequest
{
    [Required]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(en|am)$", ErrorMessage = "PreferredLanguage must be 'en' or 'am'.")]
    public string PreferredLanguage { get; set; } = "en";

    public bool IsSeeker { get; set; }
    public bool IsOwner { get; set; }
}
