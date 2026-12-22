namespace AddisHousing.Domain.Entities;

public enum SeekerCheckStatus
{
    PendingPayment = 0,
    PendingAssignment = 1,
    Assigned = 2,
    Completed = 3,
    RefundNeeded = 4
}

public class SeekerAvailabilityCheck
{
    public Guid Id { get; set; }
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;
    public Guid SeekerId { get; set; }
    public User Seeker { get; set; } = null!;
    public Guid? AssignedCheckerId { get; set; }

    public string TxRef { get; set; } = string.Empty;
    public decimal AmountEtb { get; set; }
    public string Currency { get; set; } = "ETB";
    public bool IsPaid { get; set; }
    public SeekerCheckStatus Status { get; set; } = SeekerCheckStatus.PendingPayment;

    public bool? HouseExists { get; set; }
    public bool? AvailableNow { get; set; }
    public bool? OwnerMet { get; set; }
    public bool? PriceConfirmed { get; set; }
    public string? Notes { get; set; }
    public string? PhotoUrlsJson { get; set; }
    public DateTime? CheckedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
