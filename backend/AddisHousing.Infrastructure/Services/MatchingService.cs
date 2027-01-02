using System.Text.Json;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Infrastructure.Services;

public class MatchingService : IMatchingService
{
    private readonly AppDbContext _dbContext;

    public MatchingService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> MatchForHousingNeedAsync(Guid housingNeedId, CancellationToken cancellationToken = default)
    {
        var need = await _dbContext.HousingNeeds
            .Include(x => x.PropertyTypes)
            .Include(x => x.Neighborhoods)
            .Include(x => x.Facilities).ThenInclude(f => f.Facility)
            .FirstOrDefaultAsync(x => x.Id == housingNeedId, cancellationToken);

        if (need is null || !need.IsActive || !need.IsCompleteForMatching)
        {
            return 0;
        }

        var approvedListings = await _dbContext.Listings
            .Include(x => x.Neighborhood)
            .Include(x => x.Facilities).ThenInclude(f => f.Facility)
            .Where(x => x.Status == ListingStatus.Approved)
            .ToListAsync(cancellationToken);

        return await EvaluateAndCreateAlertsAsync([need], approvedListings, cancellationToken);
    }

    public async Task<int> MatchForListingAsync(Guid listingId, CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings
            .Include(x => x.Neighborhood)
            .Include(x => x.Facilities).ThenInclude(f => f.Facility)
            .FirstOrDefaultAsync(x => x.Id == listingId && x.Status == ListingStatus.Approved, cancellationToken);

        if (listing is null)
        {
            return 0;
        }

        var activeNeeds = await _dbContext.HousingNeeds
            .Include(x => x.PropertyTypes)
            .Include(x => x.Neighborhoods)
            .Include(x => x.Facilities).ThenInclude(f => f.Facility)
            .Where(x => x.IsActive && x.IsCompleteForMatching)
            .ToListAsync(cancellationToken);

        return await EvaluateAndCreateAlertsAsync(activeNeeds, [listing], cancellationToken);
    }

    private async Task<int> EvaluateAndCreateAlertsAsync(
        List<HousingNeed> needs,
        List<Listing> listings,
        CancellationToken cancellationToken)
    {
        var createdCount = 0;

        var needIds = needs.Select(n => n.Id).ToList();
        var existingByNeed = (await _dbContext.MatchAlerts
            .Where(x => needIds.Contains(x.HousingNeedId))
            .Select(x => new { x.HousingNeedId, x.ListingId })
            .ToListAsync(cancellationToken))
            .GroupBy(x => x.HousingNeedId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.ListingId).ToHashSet());

        foreach (var need in needs)
        {
            if (!existingByNeed.TryGetValue(need.Id, out var existingListingIds))
            {
                existingListingIds = [];
                existingByNeed[need.Id] = existingListingIds;
            }

            foreach (var listing in listings)
            {
                if (existingListingIds.Contains(listing.Id))
                {
                    continue;
                }

                if (!IsEligible(need, listing))
                {
                    continue;
                }

                var listingFacilityIds = listing.Facilities.Select(f => f.FacilityId).ToHashSet();
                var requiredFacilities = need.Facilities.Where(f => f.IsRequired).Select(f => f.Facility.NameEn).ToList();
                var preferredMatched = need.Facilities
                    .Where(f => !f.IsRequired && listingFacilityIds.Contains(f.FacilityId))
                    .Select(f => f.Facility.NameEn)
                    .ToList();

                var parametersJson = JsonSerializer.Serialize(new
                {
                    neighborhood = listing.Neighborhood.NameEn,
                    maxBudgetEtb = need.MaxBudgetEtb,
                    minBedrooms = need.MinBedrooms ?? 0,
                    requiredFacilities,
                    preferredFacilitiesMatched = preferredMatched
                });

                var now = DateTime.UtcNow;
                _dbContext.MatchAlerts.Add(new MatchAlert
                {
                    Id = Guid.NewGuid(),
                    HousingNeedId = need.Id,
                    ListingId = listing.Id,
                    Type = "MatchFound",
                    ParametersJson = parametersJson,
                    IsRead = false,
                    CreatedAtUtc = now
                });

                _dbContext.Notifications.Add(new Notification
                {
                    Id = Guid.NewGuid(),
                    UserId = need.SeekerId,
                    Type = "MatchFound",
                    ParametersJson = parametersJson,
                    LinkUrl = $"/listings/{listing.Id}",
                    IsRead = false,
                    CreatedAtUtc = now
                });

                existingListingIds.Add(listing.Id);
                createdCount++;
            }
        }

        if (createdCount > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return createdCount;
    }

    private static bool IsEligible(HousingNeed need, Listing listing)
    {
        if (need.Purpose.HasValue && listing.Purpose != need.Purpose.Value)
            return false;

        // Derived price type: ForRent -> PerMonth, ForSale -> TotalForSale
        if (need.Purpose == ListingPurpose.ForRent && listing.PriceType != PriceType.PerMonth)
            return false;
        if (need.Purpose == ListingPurpose.ForSale && listing.PriceType != PriceType.TotalForSale)
            return false;

        if (!need.PropertyTypes.Any(pt => pt.PropertyTypeId == listing.PropertyTypeId))
            return false;

        if (!need.Neighborhoods.Any(n => n.NeighborhoodId == listing.NeighborhoodId))
            return false;

        if (need.MinBedrooms.HasValue && listing.Bedrooms < need.MinBedrooms.Value)
            return false;

        if (need.MaxBudgetEtb.HasValue && listing.PriceEtb > need.MaxBudgetEtb.Value)
            return false;

        if (need.MinBudgetEtb.HasValue && listing.PriceEtb < need.MinBudgetEtb.Value)
            return false;

        if (need.MoveInFrom.HasValue && listing.AvailableUntil.HasValue && listing.AvailableUntil.Value < need.MoveInFrom.Value)
            return false;

        if (need.MoveInUntil.HasValue && listing.AvailableFrom > need.MoveInUntil.Value)
            return false;

        var listingFacilityIds = listing.Facilities.Select(f => f.FacilityId).ToHashSet();
        var requiredFacilityIds = need.Facilities.Where(f => f.IsRequired).Select(f => f.FacilityId);
        if (requiredFacilityIds.Any(reqId => !listingFacilityIds.Contains(reqId)))
            return false;

        return true;
    }
}
