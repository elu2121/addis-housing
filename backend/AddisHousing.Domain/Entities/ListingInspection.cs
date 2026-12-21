using AddisHousing.Domain.Enums;

namespace AddisHousing.Domain.Entities;

public class ListingInspection
{
    public Guid Id { get; set; }
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;
    public Guid CheckerId { get; set; }
    public User Checker { get; set; } = null!;

    public DateOnly VisitDate { get; set; }
    public bool AvailabilityConfirmed { get; set; }
    public bool PriceConfirmed { get; set; }
    public bool RightToTransactConfirmed { get; set; }
    public decimal? OldAreaSqm { get; set; }
    public decimal? NewAreaSqm { get; set; }
    public bool? OldAvailabilityConfirmed { get; set; }
    public bool? NewAvailabilityConfirmed { get; set; }
    public string? CorrectionReason { get; set; }
    public string? Notes { get; set; }
    public InspectionStatus Status { get; set; } = InspectionStatus.Assigned;
    public string? RejectionReason { get; set; }
    public DateTime? InspectedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
