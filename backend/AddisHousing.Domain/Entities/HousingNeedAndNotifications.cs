using AddisHousing.Domain.Enums;

namespace AddisHousing.Domain.Entities;

public class HousingNeed
{
    public Guid Id { get; set; }
    public Guid SeekerId { get; set; }
    public User Seeker { get; set; } = null!;

    public ListingPurpose? Purpose { get; set; }
    public int? MinBedrooms { get; set; }
    public decimal? MinBudgetEtb { get; set; }
    public decimal? MaxBudgetEtb { get; set; }
    public DateOnly? MoveInFrom { get; set; }
    public DateOnly? MoveInUntil { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsCompleteForMatching { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    public ICollection<HousingNeedPropertyType> PropertyTypes { get; set; } = new List<HousingNeedPropertyType>();
    public ICollection<HousingNeedNeighborhood> Neighborhoods { get; set; } = new List<HousingNeedNeighborhood>();
    public ICollection<HousingNeedFacility> Facilities { get; set; } = new List<HousingNeedFacility>();
}

public class HousingNeedPropertyType
{
    public Guid HousingNeedId { get; set; }
    public HousingNeed HousingNeed { get; set; } = null!;
    public int PropertyTypeId { get; set; }
    public PropertyType PropertyType { get; set; } = null!;
}

public class HousingNeedNeighborhood
{
    public Guid HousingNeedId { get; set; }
    public HousingNeed HousingNeed { get; set; } = null!;
    public int NeighborhoodId { get; set; }
    public Neighborhood Neighborhood { get; set; } = null!;
}

public class HousingNeedFacility
{
    public Guid HousingNeedId { get; set; }
    public HousingNeed HousingNeed { get; set; } = null!;
    public int FacilityId { get; set; }
    public Facility Facility { get; set; } = null!;
    public bool IsRequired { get; set; }
}

public class MatchAlert
{
    public Guid Id { get; set; }
    public Guid HousingNeedId { get; set; }
    public HousingNeed HousingNeed { get; set; } = null!;
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;

    public string Type { get; set; } = "MatchFound";
    public string ParametersJson { get; set; } = "{}";
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class Notification
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string Type { get; set; } = string.Empty;
    public string ParametersJson { get; set; } = "{}";
    public string? LinkUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
