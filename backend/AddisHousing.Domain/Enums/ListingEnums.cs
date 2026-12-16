namespace AddisHousing.Domain.Enums;

public enum ListingPurpose
{
    ForRent = 1,
    ForSale = 2
}

public enum PriceType
{
    PerMonth = 1,
    PerWeek = 2,
    PerDay = 3,
    TotalForSale = 4
}

public enum PosterType
{
    Owner = 1,
    Agent = 2
}

public enum ListingStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Suspended = 4,
    Rented = 5,
    Sold = 6,
    Inactive = 7
}

public enum ListingTier
{
    Free = 0,
    Featured = 1,
    Premium = 2
}
