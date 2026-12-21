using System.ComponentModel.DataAnnotations;

namespace AddisHousing.Application.DTOs.Auth;

public class VerifyPhoneRequest
{
    [Required]
    [MaxLength(32)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [StringLength(6, MinimumLength = 6)]
    public string Otp { get; set; } = string.Empty;
}

public class ResendPhoneVerificationRequest
{
    [Required]
    [MaxLength(32)]
    public string Phone { get; set; } = string.Empty;
}
