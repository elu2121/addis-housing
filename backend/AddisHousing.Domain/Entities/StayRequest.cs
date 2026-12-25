using AddisHousing.Domain.Enums;

namespace AddisHousing.Domain.Entities;

public class StayRequest
{
    public Guid Id { get; set; }
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;

    public Guid SeekerId { get; set; }
    public User Seeker { get; set; } = null!;

    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public int People { get; set; }
    public string? Message { get; set; }
    public StayRequestStatus Status { get; set; } = StayRequestStatus.Pending;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
