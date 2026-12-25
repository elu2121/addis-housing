using System.ComponentModel.DataAnnotations;
using AddisHousing.Domain.Enums;

namespace AddisHousing.Application.DTOs.Listings;

public class ReferenceItemDto
{
    public int Id { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string NameAm { get; set; } = string.Empty;
    public string? SubCity { get; set; }
}

public class CreateListingRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(4000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public ListingPurpose Purpose { get; set; }

    [Required]
    public int PropertyTypeId { get; set; }

    [Required]
    public int NeighborhoodId { get; set; }

    [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than 0.")]
    public decimal PriceEtb { get; set; }

    [Required]
    public PriceType PriceType { get; set; }

    [Range(0, 50)]
    public int Bedrooms { get; set; }

    [Range(0, 20)]
    public int Bathrooms { get; set; }

    [Range(0.01, 1000000, ErrorMessage = "Area in square meters must be greater than 0.")]
    public decimal AreaSqm { get; set; }

    public decimal? LandAreaSqm { get; set; }
    public decimal? BuildingAreaSqm { get; set; }
    [Range(1, 1000, ErrorMessage = "Capacity must be at least 1.")]
    public int? Capacity { get; set; }
    [Range(1, 365, ErrorMessage = "Minimum stay must be at least 1 day.")]
    public int? MinimumStayDays { get; set; }

    [Range(-90, 90)]
    public double? Latitude { get; set; }

    [Range(-180, 180)]
    public double? Longitude { get; set; }

    [Required]
    public DateOnly AvailableFrom { get; set; }

    public DateOnly? AvailableUntil { get; set; }

    [Required]
    public PosterType PosterType { get; set; }

    public bool IsDorm { get; set; }
    public int? DormTotalBeds { get; set; }
    public decimal? DormPricePerBed { get; set; }
    [MaxLength(20)]
    public string? DormGenderPolicy { get; set; }
    [MaxLength(200)]
    public string? DormAllowedPurposes { get; set; }

    [MaxLength(200)]
    public string? OwnerFullName { get; set; }
    [MaxLength(50)]
    public string? OwnerNationalId { get; set; }
    [MaxLength(50)]
    public string? HouseNumber { get; set; }
    public bool OwnerConsentAccepted { get; set; }

    public List<int> FacilityIds { get; set; } = [];
}

public class UpdateListingRequest : CreateListingRequest
{
}

public class UpdateListingStatusRequest
{
    [Required]
    public ListingStatus Status { get; set; }
}

public class ListingSearchQuery
{
    public ListingPurpose? Purpose { get; set; }
    public int? PropertyTypeId { get; set; }
    public int? NeighborhoodId { get; set; }
    public decimal? MinPriceEtb { get; set; }
    public decimal? MaxPriceEtb { get; set; }
    public int? MinBedrooms { get; set; }
    public int? MinBathrooms { get; set; }
    public decimal? MinAreaSqm { get; set; }
    public decimal? MaxAreaSqm { get; set; }
    public DateOnly? CheckIn { get; set; }
    public DateOnly? CheckOut { get; set; }
    public int? People { get; set; }
    public ListingTier? Tier { get; set; }
    public List<int>? FacilityIds { get; set; }
    public string? SortBy { get; set; } // default: tier priority then newest; "price_asc" | "price_desc"
}

public class ListingSummaryDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string PropertyType { get; set; } = string.Empty;
    public string PropertyTypeNameAm { get; set; } = string.Empty;
    public string Neighborhood { get; set; } = string.Empty;
    public string NeighborhoodNameAm { get; set; } = string.Empty;
    public decimal PriceEtb { get; set; }
    public string PriceType { get; set; } = string.Empty;
    public int Bedrooms { get; set; }
    public int Bathrooms { get; set; }
    public decimal AreaSqm { get; set; }
    public decimal? LandAreaSqm { get; set; }
    public decimal? BuildingAreaSqm { get; set; }
    [Range(1, 1000, ErrorMessage = "Capacity must be at least 1.")]
    public int? Capacity { get; set; }
    [Range(1, 365, ErrorMessage = "Minimum stay must be at least 1 day.")]
    public int? MinimumStayDays { get; set; }
    public DateTime? PriceUpdatedAtUtc { get; set; }
    public string Tier { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string PosterType { get; set; } = string.Empty;
    public string? PrimaryPhotoUrl { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
}

public class ListingDetailDto : ListingSummaryDto
{
    public string Description { get; set; } = string.Empty;
    public DateOnly AvailableFrom { get; set; }
    public DateOnly? AvailableUntil { get; set; }
    public string? RejectionReason { get; set; }
    public int PriceChangeCount { get; set; }
    public decimal? PendingPriceEtb { get; set; }
    public DateTime? ResubmitDeadlineUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public DateTime? AvailabilityConfirmedAtUtc { get; set; }
    public bool IsHiddenForUnconfirmedAvailability { get; set; }
    public bool IsDorm { get; set; }
    public int? DormTotalBeds { get; set; }
    public decimal? DormPricePerBed { get; set; }
    public string? DormGenderPolicy { get; set; }
    public string? DormAllowedPurposes { get; set; }
    public string? OwnerFullName { get; set; }
    public string? OwnerNationalIdLast4 { get; set; }
    public string? HouseNumber { get; set; }
    public string RegistryStatus { get; set; } = string.Empty;
    public string? RegistryResultNote { get; set; }
    public bool OwnerVerified { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public bool IsApproximateLocation { get; set; }
    public int? ApproxRadiusMeters { get; set; }
    public string? OwnerPhone { get; set; } // Masked for unauthenticated guests (FR-INQ-04)
    public string SafetyNoticeEn { get; set; } = string.Empty;
    public string SafetyNoticeAm { get; set; } = string.Empty;
    public List<string> PhotoUrls { get; set; } = [];
    public List<ReferenceItemDto> Facilities { get; set; } = [];
}
