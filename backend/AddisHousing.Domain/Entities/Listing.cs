using AddisHousing.Domain.Enums;

namespace AddisHousing.Domain.Entities;

public class Listing
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public User Owner { get; set; } = null!;

    public int PropertyTypeId { get; set; }
    public PropertyType PropertyType { get; set; } = null!;

    public int NeighborhoodId { get; set; }
    public Neighborhood Neighborhood { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ListingPurpose Purpose { get; set; }
    public decimal PriceEtb { get; set; }
    public PriceType PriceType { get; set; }
    public int Bedrooms { get; set; }
    public int Bathrooms { get; set; }
    public decimal AreaSqm { get; set; }
    public decimal? LandAreaSqm { get; set; }
    public decimal? BuildingAreaSqm { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int PriceChangeCount { get; set; }
    public DateTime? PriceUpdatedAtUtc { get; set; }
    public decimal? PendingPriceEtb { get; set; }
    public DateOnly AvailableFrom { get; set; }
    public DateOnly? AvailableUntil { get; set; }
    public int? Capacity { get; set; }
    public int? MinimumStayDays { get; set; }
    public PosterType PosterType { get; set; }
    public ListingStatus Status { get; set; } = ListingStatus.Pending;
    public ListingTier Tier { get; set; } = ListingTier.Free;
    public bool IsExpress { get; set; }
    public DateTime? ExpressInspectionDeadlineUtc { get; set; }
    public DateTime? ExpressBoostUntilUtc { get; set; }
    public bool ExpressRefundNeeded { get; set; }
    public int PeriodDays { get; set; } = 15;
    public bool IsPaid { get; set; }
    public InspectionStatus InspectionStatus { get; set; } = InspectionStatus.None;
    public Guid? AssignedCheckerId { get; set; }
    public bool ResubmitUsed { get; set; }
    public DateTime? RejectedAtUtc { get; set; }
    public DateTime? ResubmitDeadlineUtc { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public DateTime? ExpiryReminderSentAtUtc { get; set; }
    public DateTime? AvailabilityConfirmedAtUtc { get; set; }
    public DateTime? AvailabilityReminderSentAtUtc { get; set; }
    public bool IsHiddenForUnconfirmedAvailability { get; set; }
    public bool RequiresNewInspectionOnRenew { get; set; }
    public bool IsDorm { get; set; }
    public int? DormTotalBeds { get; set; }
    public decimal? DormPricePerBed { get; set; }
    public string? DormGenderPolicy { get; set; }
    public string? DormAllowedPurposes { get; set; }
    public string? OwnerFullName { get; set; }
    public string? OwnerNationalIdPending { get; set; }
    public string? OwnerNationalIdLast4 { get; set; }
    public string? HouseNumber { get; set; }
    public bool OwnerConsentAccepted { get; set; }
    public RegistryStatus RegistryStatus { get; set; } = RegistryStatus.None;
    public string? RegistryResultNote { get; set; }
    public DateTime? RegistryRequestedAtUtc { get; set; }
    public DateTime? RegistryRespondedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    public ICollection<ListingPhoto> Photos { get; set; } = new List<ListingPhoto>();
    public ICollection<ListingFacility> Facilities { get; set; } = new List<ListingFacility>();
}

public class ListingPhoto
{
    public Guid Id { get; set; }
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;
    public string StoragePath { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
}

public class ListingFacility
{
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;
    public int FacilityId { get; set; }
    public Facility Facility { get; set; } = null!;
}
