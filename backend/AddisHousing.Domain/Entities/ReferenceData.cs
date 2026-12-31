namespace AddisHousing.Domain.Entities;

public class Neighborhood
{
    public int Id { get; set; }
    public string SubCity { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string NameAm { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public class NearbyNeighborhood
{
    public int NeighborhoodId { get; set; }
    public Neighborhood Neighborhood { get; set; } = null!;
    public int NearbyNeighborhoodId { get; set; }
    public Neighborhood Nearby { get; set; } = null!;
}

public class PropertyType
{
    public int Id { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string NameAm { get; set; } = string.Empty;
}

public class Facility
{
    public int Id { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string NameAm { get; set; } = string.Empty;
}
