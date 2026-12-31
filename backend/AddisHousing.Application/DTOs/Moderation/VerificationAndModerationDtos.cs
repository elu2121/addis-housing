using System.ComponentModel.DataAnnotations;
using AddisHousing.Domain.Enums;

namespace AddisHousing.Application.DTOs.Moderation;

public class SubmitVerificationRequest
{
    [Required]
    public VerificationDocumentType DocumentType { get; set; }
}

public class VerificationStatusDto
{
    public Guid? SubmissionId { get; set; }
    public string Status { get; set; } = "None";
    public string? DocumentType { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime? CreatedAtUtc { get; set; }
}

public class ReviewVerificationRequest
{
    [Required]
    public bool Approve { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
}

public class ReportListingRequest
{
    [Required]
    public ReportReason Reason { get; set; }

    [MaxLength(1000)]
    public string? Note { get; set; }
}

public class ModerateListingRequest
{
    [Required]
    public string Action { get; set; } = string.Empty; // Approve | Reject | Suspend | Restore

    [MaxLength(500)]
    public string? Reason { get; set; }
}

public class AssignTierRequest
{
    [Required]
    public ListingTier Tier { get; set; }
}

public class SetUserActiveRequest
{
    [Required]
    public bool IsActive { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
}

public class AdminDashboardDto
{
    public int PendingListingsCount { get; set; }
    public int SuspendedListingsCount { get; set; }
    public int PendingVerificationsCount { get; set; }
    public int OpenReportsCount { get; set; }
    public int PendingRegistryChecksCount { get; set; }
    public int WaitingForCheckerAssignmentCount { get; set; }
    public int InspectionsAwaitingApprovalCount { get; set; }
}

public class AdminListingQueueItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string PosterType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Tier { get; set; } = string.Empty;
    public bool IsPaid { get; set; }
    public string InspectionStatus { get; set; } = string.Empty;
    public Guid? AssignedCheckerId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class AdminVerificationQueueItemDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

public class AdminReportQueueItemDto
{
    public Guid Id { get; set; }
    public Guid ListingId { get; set; }
    public string ListingTitle { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}
