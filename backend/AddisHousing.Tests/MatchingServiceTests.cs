using AddisHousing.Application.DTOs.Matching;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Tests;

public class MatchingServiceTests
{
    private static (AppDbContext Db, MatchingService Matching, HousingNeedService Needs) CreateSut()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var matching = new MatchingService(db);
        var needs = new HousingNeedService(db, matching);
        return (db, matching, needs);
    }

    [Fact]
    public async Task WorkedExample_MatchesListingA_RejectsListingBAndC()
    {
        var (db, matching, needs) = CreateSut();
        var seekerId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        db.Users.AddRange(
            new User { Id = seekerId, FullName = "Seeker", IsSeeker = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = ownerId, FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = now });

        // Neighborhoods from seed: 1=Bole, 2=CMC, 4=Megenagna; PropertyType 2=Apartment; Facilities: 1=Water Tank, 2=Parking
        var listingA = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 4, // Megenagna
            Title = "Listing A",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 22000,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Approved,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Facilities = [new ListingFacility { FacilityId = 1 }, new ListingFacility { FacilityId = 2 }]
        };
        var listingB = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1, // Bole (not in {Megenagna, CMC})
            Title = "Listing B",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 20000,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Approved,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        var listingC = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 2, // CMC
            Title = "Listing C",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 28000, // > 25,000 ETB
            PriceType = PriceType.PerMonth,
            Bedrooms = 3,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Approved,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Listings.AddRange(listingA, listingB, listingC);
        await db.SaveChangesAsync();

        var needResult = await needs.CreateAsync(seekerId, new UpsertHousingNeedRequest
        {
            Purpose = ListingPurpose.ForRent,
            PropertyTypeIds = [2],
            NeighborhoodIds = [4, 2], // Megenagna, CMC
            MinBedrooms = 2,
            MaxBudgetEtb = 25000,
            IsActive = true,
            Facilities =
            [
                new FacilityPreferenceDto { FacilityId = 1, IsRequired = true },
                new FacilityPreferenceDto { FacilityId = 2, IsRequired = true }
            ]
        });

        Assert.True(needResult.Succeeded);
        Assert.True(needResult.Data!.IsCompleteForMatching);

        var alerts = await db.MatchAlerts.ToListAsync();
        Assert.Single(alerts);
        Assert.Equal(listingA.Id, alerts[0].ListingId);
        Assert.Single(db.Notifications);

        // Duplicate prevention (BR-04): running matching again creates 0 new alerts.
        var secondRun = await matching.MatchForHousingNeedAsync(needResult.Data.Id);
        Assert.Equal(0, secondRun);
        Assert.Single(db.MatchAlerts);
    }

    [Fact]
    public async Task IncompleteHousingNeed_IsSavedWithoutRunningMatching()
    {
        var (db, _, needs) = CreateSut();
        var seekerId = Guid.NewGuid();
        db.Users.Add(new User { Id = seekerId, FullName = "Seeker", IsSeeker = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var result = await needs.CreateAsync(seekerId, new UpsertHousingNeedRequest
        {
            Purpose = ListingPurpose.ForRent,
            PropertyTypeIds = [2],
            NeighborhoodIds = [], // missing neighborhood -> incomplete
            MaxBudgetEtb = 25000,
            IsActive = true
        });

        Assert.True(result.Succeeded);
        Assert.False(result.Data!.IsCompleteForMatching);
        Assert.Empty(db.MatchAlerts);
    }

    [Fact]
    public async Task ListingApproval_TriggersMatchAlertsAndNotifications()
    {
        var (db, matching, needs) = CreateSut();
        var seekerId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        db.Users.AddRange(
            new User { Id = seekerId, FullName = "Seeker", IsSeeker = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = ownerId, FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = now });
        await db.SaveChangesAsync();

        await needs.CreateAsync(seekerId, new UpsertHousingNeedRequest
        {
            Purpose = ListingPurpose.ForRent,
            PropertyTypeIds = [2],
            NeighborhoodIds = [1],
            MaxBudgetEtb = 30000,
            IsActive = true
        });

        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Newly Approved",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 25000,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Approved,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var created = await matching.MatchForListingAsync(listing.Id);
        Assert.Equal(1, created);
        Assert.Single(db.MatchAlerts);
        Assert.Single(db.Notifications);
    }
}
