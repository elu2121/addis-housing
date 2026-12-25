using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Tests;

public class StayRequestTests
{
    private static async Task<(AppDbContext Db, StayRequestService Service, Guid OwnerId, Guid Seeker1Id, Guid Seeker2Id, Guid HouseId, Guid DormId)> CreateSutAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);

        var ownerId = Guid.NewGuid();
        var seeker1Id = Guid.NewGuid();
        var seeker2Id = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);

        db.Users.AddRange(
            new User { Id = ownerId, FullName = "Owner", Email = "owner@test.local", Phone = "+251911000001", IsOwner = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = seeker1Id, FullName = "Seeker 1", Email = "s1@test.local", Phone = "+251911000002", IsSeeker = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = seeker2Id, FullName = "Seeker 2", Email = "s2@test.local", Phone = "+251911000003", IsSeeker = true, IsActive = true, CreatedAtUtc = now });

        var houseId = Guid.NewGuid();
        var dormId = Guid.NewGuid();
        db.Listings.AddRange(
            new Listing
            {
                Id = houseId,
                OwnerId = ownerId,
                Title = "Whole House",
                Description = "Desc",
                PropertyTypeId = 1,
                NeighborhoodId = 1,
                Purpose = ListingPurpose.ForRent,
                PriceEtb = 2500m,
                PriceType = PriceType.PerDay,
                Bedrooms = 2,
                Bathrooms = 1,
                AreaSqm = 80m,
                Capacity = 4,
                MinimumStayDays = 2,
                AvailableFrom = today,
                AvailableUntil = today.AddDays(30),
                PosterType = PosterType.Owner,
                Status = ListingStatus.Approved,
                Tier = ListingTier.Free,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            },
            new Listing
            {
                Id = dormId,
                OwnerId = ownerId,
                Title = "Campus Dorm",
                Description = "Desc",
                PropertyTypeId = 1,
                NeighborhoodId = 1,
                Purpose = ListingPurpose.ForRent,
                PriceEtb = 500m,
                PriceType = PriceType.PerDay,
                Bedrooms = 1,
                Bathrooms = 1,
                AreaSqm = 40m,
                IsDorm = true,
                DormTotalBeds = 4,
                AvailableFrom = today,
                AvailableUntil = today.AddDays(30),
                PosterType = PosterType.Owner,
                Status = ListingStatus.Approved,
                Tier = ListingTier.Free,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });
        await db.SaveChangesAsync();

        return (db, new StayRequestService(db), ownerId, seeker1Id, seeker2Id, houseId, dormId);
    }

    [Fact]
    public async Task WholeHouse_RejectsOverlap_AllowsCheckoutDayTurnaround()
    {
        var (_, svc, ownerId, s1, s2, houseId, _) = await CreateSutAsync();
        var d0 = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2);

        var r1 = await svc.CreateAsync(s1, new CreateStayRequestDto { ListingId = houseId, CheckIn = d0, CheckOut = d0.AddDays(3), People = 2 });
        Assert.True(r1.Succeeded);
        Assert.Null(r1.Data!.OwnerContact); // hidden while Pending

        var a1 = await svc.AcceptAsync(ownerId, r1.Data.Id);
        Assert.True(a1.Succeeded);
        Assert.NotNull(a1.Data!.OwnerContact); // revealed after Accepted
        Assert.NotNull(a1.Data.SeekerContact);

        // Overlapping request must fail on Accept
        var rOverlap = await svc.CreateAsync(s2, new CreateStayRequestDto { ListingId = houseId, CheckIn = d0.AddDays(1), CheckOut = d0.AddDays(4), People = 2 });
        var aOverlap = await svc.AcceptAsync(ownerId, rOverlap.Data!.Id);
        Assert.False(aOverlap.Succeeded);
        Assert.Equal(409, aOverlap.StatusCode);

        // Starting on previous checkout day must succeed
        var rNext = await svc.CreateAsync(s2, new CreateStayRequestDto { ListingId = houseId, CheckIn = d0.AddDays(3), CheckOut = d0.AddDays(5), People = 2 });
        var aNext = await svc.AcceptAsync(ownerId, rNext.Data!.Id);
        Assert.True(aNext.Succeeded);
    }

    [Fact]
    public async Task Dorm_EnforcesPerNightBedCapacity()
    {
        var (_, svc, ownerId, s1, s2, _, dormId) = await CreateSutAsync();
        var d0 = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2);

        var r1 = await svc.CreateAsync(s1, new CreateStayRequestDto { ListingId = dormId, CheckIn = d0, CheckOut = d0.AddDays(3), People = 3 });
        Assert.True((await svc.AcceptAsync(ownerId, r1.Data!.Id)).Succeeded);

        // 3 + 2 = 5 > 4 beds -> rejected on Accept
        var rTooMany = await svc.CreateAsync(s2, new CreateStayRequestDto { ListingId = dormId, CheckIn = d0.AddDays(1), CheckOut = d0.AddDays(2), People = 2 });
        var aTooMany = await svc.AcceptAsync(ownerId, rTooMany.Data!.Id);
        Assert.False(aTooMany.Succeeded);
        Assert.Equal(409, aTooMany.StatusCode);

        // 3 + 1 = 4 <= 4 beds -> allowed
        var rFit = await svc.CreateAsync(s2, new CreateStayRequestDto { ListingId = dormId, CheckIn = d0.AddDays(1), CheckOut = d0.AddDays(2), People = 1 });
        Assert.True((await svc.AcceptAsync(ownerId, rFit.Data!.Id)).Succeeded);
    }

    [Fact]
    public async Task PermissionsAndValidation_Enforced()
    {
        var (_, svc, ownerId, s1, s2, houseId, _) = await CreateSutAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // Past date rejected
        Assert.Equal(400, (await svc.CreateAsync(s1, new CreateStayRequestDto { ListingId = houseId, CheckIn = today.AddDays(-1), CheckOut = today.AddDays(2), People = 1 })).StatusCode);
        // Own listing rejected
        Assert.Equal(400, (await svc.CreateAsync(ownerId, new CreateStayRequestDto { ListingId = houseId, CheckIn = today.AddDays(1), CheckOut = today.AddDays(3), People = 1 })).StatusCode);
        // Below minimum stay (2 days) rejected
        Assert.Equal(400, (await svc.CreateAsync(s1, new CreateStayRequestDto { ListingId = houseId, CheckIn = today.AddDays(1), CheckOut = today.AddDays(2), People = 1 })).StatusCode);

        var created = await svc.CreateAsync(s1, new CreateStayRequestDto { ListingId = houseId, CheckIn = today.AddDays(1), CheckOut = today.AddDays(4), People = 2 });
        // Non-owner cannot accept
        Assert.Equal(403, (await svc.AcceptAsync(s2, created.Data!.Id)).StatusCode);
        // Non-requester cannot cancel
        Assert.Equal(403, (await svc.CancelAsync(s2, created.Data!.Id)).StatusCode);
        // Requester can cancel while Pending
        Assert.True((await svc.CancelAsync(s1, created.Data!.Id)).Succeeded);
    }
}
