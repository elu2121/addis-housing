using System.ComponentModel.DataAnnotations;
using AddisHousing.Domain.Enums;

namespace AddisHousing.Application.DTOs.Inquiries;

public class CreateInquiryRequest
{
    [Required]
    public Guid ListingId { get; set; }

    [Required]
    public DateOnly IntendedMoveInDate { get; set; }

    [Required]
    public bool BudgetConfirmed { get; set; }

    [Range(1, 50)]
    public int OccupantsCount { get; set; }

    [Required]
    [MaxLength(100)]
    public string IntendedDuration { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Message { get; set; }
}

public class UpdateInquiryStatusRequest
{
    [Required]
    public InquiryStatus Status { get; set; }
}

public class SeekerInquiryDto
{
    public Guid Id { get; set; }
    public Guid ListingId { get; set; }
    public string ListingTitle { get; set; } = string.Empty;
    public DateOnly IntendedMoveInDate { get; set; }
    public bool BudgetConfirmed { get; set; }
    public int OccupantsCount { get; set; }
    public string IntendedDuration { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

public class OwnerInquiryDto
{
    public Guid Id { get; set; }
    public Guid ListingId { get; set; }
    public string SeekerFirstName { get; set; } = string.Empty;
    public DateOnly IntendedMoveInDate { get; set; }
    public bool BudgetConfirmed { get; set; }
    public int OccupantsCount { get; set; }
    public string IntendedDuration { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? SeekerPhone { get; set; } // Hidden until Shortlisted, Contacted, or Selected
    public string? SeekerEmail { get; set; } // Hidden until Shortlisted, Contacted, or Selected
    public DateTime CreatedAtUtc { get; set; }
}
