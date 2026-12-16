namespace AddisHousing.Application.DTOs.Auth;

public class UserProfileResponse
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool IsSeeker { get; set; }
    public bool IsOwner { get; set; }
    public bool IsAdmin { get; set; }
    public string VerificationStatus { get; set; } = string.Empty;
    public string PreferredLanguage { get; set; } = "en";
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public UserProfileResponse User { get; set; } = new();
}
