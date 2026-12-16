using System.ComponentModel.DataAnnotations;
using AddisHousing.Domain.Enums;

namespace AddisHousing.Application.DTOs.Matching;

public class FacilityPreferenceDto
{
    [Required]
    public int FacilityId { get; set; }
    public bool IsRequired { get; set; }
}

public class UpsertHousingNeedRequest
{
    public ListingPurpose? Purpose { get; set; }
    public int? MinBedrooms { get; set; }
    public decimal? MinBudgetEtb { get; set; }
    public decimal? MaxBudgetEtb { get; set; }
    public DateOnly? MoveInFrom { get; set; }
    public DateOnly? MoveInUntil { get; set; }
    public bool IsActive { get; set; } = true;
    public List<int> PropertyTypeIds { get; set; } = [];
    public List<int> NeighborhoodIds { get; set; } = [];
    public List<FacilityPreferenceDto> Facilities { get; set; } = [];
}

public class HousingNeedDto
{
    public Guid Id { get; set; }
    public string? Purpose { get; set; }
    public int? MinBedrooms { get; set; }
    public decimal? MinBudgetEtb { get; set; }
    public decimal? MaxBudgetEtb { get; set; }
    public DateOnly? MoveInFrom { get; set; }
    public DateOnly? MoveInUntil { get; set; }
    public bool IsActive { get; set; }
    public bool IsCompleteForMatching { get; set; }
    public List<int> PropertyTypeIds { get; set; } = [];
    public List<int> NeighborhoodIds { get; set; } = [];
    public List<FacilityPreferenceDto> Facilities { get; set; } = [];
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public class MatchAlertDto
{
    public Guid Id { get; set; }
    public Guid HousingNeedId { get; set; }
    public Guid ListingId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string ParametersJson { get; set; } = "{}";
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class NotificationDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string ParametersJson { get; set; } = "{}";
    public string? LinkUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
