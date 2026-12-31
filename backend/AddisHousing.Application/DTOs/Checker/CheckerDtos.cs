using System.ComponentModel.DataAnnotations;

namespace AddisHousing.Application.DTOs.Checker;

public class CreateCheckerRequest
{
    [Required]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(32)]
    public string? Phone { get; set; }

    [Required]
    [MinLength(8)]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    public int? NeighborhoodId { get; set; }
}

public class AssignCheckerRequest
{
    [Required]
    public Guid CheckerId { get; set; }
}

public class SubmitInspectionRequest
{
    [Required]
    public DateOnly VisitDate { get; set; }

    public bool AvailabilityConfirmed { get; set; }
    public bool PriceConfirmed { get; set; }
    public bool RightToTransactConfirmed { get; set; }
    public bool EnteredHouseConfirmed { get; set; }
    public bool PhotosMatchConfirmed { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public decimal? CorrectedAreaSqm { get; set; }

    /// <summary>
    /// Disallowed: checkers may not edit listing price. Any value triggers HTTP 400.
    /// </summary>
    public decimal? CorrectedPriceEtb { get; set; }

    [MaxLength(500)]
    public string? CorrectionReason { get; set; }

    [Required]
    public bool Approve { get; set; }

    [MaxLength(500)]
    public string? RejectionReason { get; set; }
}

public class CheckerAssignmentDto
{
    public Guid InspectionId { get; set; }
    public Guid ListingId { get; set; }
    public string ListingTitle { get; set; } = string.Empty;
    public string Neighborhood { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public decimal PriceEtb { get; set; }
    public decimal AreaSqm { get; set; }
    public string Status { get; set; } = string.Empty;
    public string PosterType { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string? OwnerPhone { get; set; }
    public bool IsExpress { get; set; }
    public DateTime? ExpressInspectionDeadlineUtc { get; set; }
    public DateTime AssignedAtUtc { get; set; }
    public DateTime? InspectedAtUtc { get; set; }
}
