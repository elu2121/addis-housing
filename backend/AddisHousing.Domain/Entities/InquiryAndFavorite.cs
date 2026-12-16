using AddisHousing.Domain.Enums;

namespace AddisHousing.Domain.Entities;

public class Inquiry
{
    public Guid Id { get; set; }
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;

    public Guid SeekerId { get; set; }
    public User Seeker { get; set; } = null!;

    public DateOnly IntendedMoveInDate { get; set; }
    public bool BudgetConfirmed { get; set; }
    public int OccupantsCount { get; set; }
    public string IntendedDuration { get; set; } = string.Empty;
    public string? Message { get; set; }
    public InquiryStatus Status { get; set; } = InquiryStatus.New;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public class Favorite
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;

    public DateTime CreatedAtUtc { get; set; }
}
