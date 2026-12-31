using AddisHousing.Domain.Enums;

namespace AddisHousing.Domain.Entities;

public class User
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsSeeker { get; set; }
    public bool IsOwner { get; set; }
    public bool IsAdmin { get; set; }
    public bool IsChecker { get; set; }
    public bool IsTrustedOrganization { get; set; }
    public string? TrustedOrgName { get; set; }
    public Guid? TrustedOrgApprovedByAdminId { get; set; }
    public DateTime? TrustedOrgApprovedAtUtc { get; set; }
    public string? TrustedOrgApprovalReason { get; set; }
    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.None;
    public string PreferredLanguage { get; set; } = "en";
    public bool IsEmailVerified { get; set; } = true;
    public bool IsPhoneVerified { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public int? NeighborhoodId { get; set; }
    public Neighborhood? Neighborhood { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
