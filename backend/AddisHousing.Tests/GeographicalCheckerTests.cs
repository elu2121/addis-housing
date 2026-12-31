using AddisHousing.Api.Controllers;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Xunit;

namespace AddisHousing.Tests;

public class GeographicalCheckerTests
{
    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"AddisHousing_GeoTests_{Guid.NewGuid()}")
            .Options;
        return new AppDbContext(options);
    }

    private static (AppDbContext Db, AdminController Controller, Neighborhood Bole, Neighborhood Megenagna, Neighborhood Piassa, Listing Listing) SeedGeo()
    {
        var db = CreateDb();
        var bole = new Neighborhood { Id = 1, SubCity = "Bole", NameEn = "Bole", NameAm = "ቦሌ", IsActive = true };
        var megenagna = new Neighborhood { Id = 2, SubCity = "Yeka", NameEn = "Megenagna", NameAm = "መገናኛ", IsActive = true };
        var piassa = new Neighborhood { Id = 3, SubCity = "Arada", NameEn = "Piassa", NameAm = "ፒያሳ", IsActive = true };
        db.Neighborhoods.AddRange(bole, megenagna, piassa);
        db.NearbyNeighborhoods.Add(new NearbyNeighborhood { NeighborhoodId = 1, NearbyNeighborhoodId = 2 });

        var owner = new User { Id = Guid.NewGuid(), FullName = "Owner", Email = "o@t.local", IsOwner = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        db.Users.Add(owner);

        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = owner.Id,
            Owner = owner,
            Title = "Bole Apt",
            Purpose = ListingPurpose.ForRent,
            PriceType = PriceType.PerMonth,
            PriceEtb = 20000m,
            NeighborhoodId = 1,
            Neighborhood = bole,
            PropertyTypeId = 1,
            IsPaid = true,
            RegistryStatus = RegistryStatus.Match,
            Status = ListingStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        db.Listings.Add(listing);
        db.SaveChanges();

        var controller = new AdminController(null!, null!, db);
        return (db, controller, bole, megenagna, piassa, listing);
    }

    [Fact]
    public async Task UpdateCheckerLocation_ValidAndInvalid()
    {
        var (db, controller, bole, _, _, _) = SeedGeo();
        var checker = new User { Id = Guid.NewGuid(), FullName = "C1", Email = "c1@t.local", IsChecker = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        db.Users.Add(checker);
        await db.SaveChangesAsync();

        var ok = await controller.UpdateCheckerLocation(checker.Id, new AdminController.UpdateCheckerLocationRequest(bole.Id), default);
        Assert.IsType<OkObjectResult>(ok);
        Assert.Equal(bole.Id, (await db.Users.FindAsync(checker.Id))!.NeighborhoodId);

        var bad = await controller.UpdateCheckerLocation(checker.Id, new AdminController.UpdateCheckerLocationRequest(999), default);
        var problem = Assert.IsType<ObjectResult>(bad);
        Assert.Equal(400, problem.StatusCode);
    }

    [Fact]
    public async Task GetEligibleCheckers_ExactPriority_ExcludesInactiveAndOwner()
    {
        var (db, controller, bole, megenagna, _, listing) = SeedGeo();
        var exactActive = new User { Id = Guid.NewGuid(), FullName = "Exact", Email = "e@t.local", IsChecker = true, IsActive = true, NeighborhoodId = bole.Id, CreatedAtUtc = DateTime.UtcNow };
        var exactInactive = new User { Id = Guid.NewGuid(), FullName = "Inactive", Email = "i@t.local", IsChecker = true, IsActive = false, NeighborhoodId = bole.Id, CreatedAtUtc = DateTime.UtcNow };
        var nearbyActive = new User { Id = Guid.NewGuid(), FullName = "Nearby", Email = "n@t.local", IsChecker = true, IsActive = true, NeighborhoodId = megenagna.Id, CreatedAtUtc = DateTime.UtcNow };
        db.Users.AddRange(exactActive, exactInactive, nearbyActive);
        await db.SaveChangesAsync();

        var res = Assert.IsType<OkObjectResult>(await controller.GetEligibleCheckers(listing.Id, default));
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(res.Value));
        Assert.Equal(1, doc.RootElement.GetProperty("exactLocationCheckers").GetArrayLength());
        Assert.Equal("Exact", doc.RootElement.GetProperty("exactLocationCheckers")[0].GetProperty("FullName").GetString());
        Assert.Equal(0, doc.RootElement.GetProperty("nearbyLocationCheckers").GetArrayLength());
    }

    [Fact]
    public async Task GetEligibleCheckers_FallsBackToNearby_WhenNoExactChecker()
    {
        var (db, controller, _, megenagna, piassa, listing) = SeedGeo();
        var nearby = new User { Id = Guid.NewGuid(), FullName = "Nearby", Email = "n@t.local", IsChecker = true, IsActive = true, NeighborhoodId = megenagna.Id, CreatedAtUtc = DateTime.UtcNow };
        var unrelated = new User { Id = Guid.NewGuid(), FullName = "Far", Email = "f@t.local", IsChecker = true, IsActive = true, NeighborhoodId = piassa.Id, CreatedAtUtc = DateTime.UtcNow };
        db.Users.AddRange(nearby, unrelated);
        await db.SaveChangesAsync();

        var res = Assert.IsType<OkObjectResult>(await controller.GetEligibleCheckers(listing.Id, default));
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(res.Value));
        Assert.Equal(0, doc.RootElement.GetProperty("exactLocationCheckers").GetArrayLength());
        Assert.Equal(1, doc.RootElement.GetProperty("nearbyLocationCheckers").GetArrayLength());
        Assert.Equal("Nearby", doc.RootElement.GetProperty("nearbyLocationCheckers")[0].GetProperty("FullName").GetString());
    }

    [Fact]
    public async Task GetEligibleCheckers_ReturnsEmpty_WhenNoEligibleChecker()
    {
        var (db, controller, _, _, piassa, listing) = SeedGeo();
        var far = new User { Id = Guid.NewGuid(), FullName = "Far", Email = "f@t.local", IsChecker = true, IsActive = true, NeighborhoodId = piassa.Id, CreatedAtUtc = DateTime.UtcNow };
        db.Users.Add(far);
        await db.SaveChangesAsync();

        var res = Assert.IsType<OkObjectResult>(await controller.GetEligibleCheckers(listing.Id, default));
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(res.Value));
        Assert.Equal(0, doc.RootElement.GetProperty("exactLocationCheckers").GetArrayLength());
        Assert.Equal(0, doc.RootElement.GetProperty("nearbyLocationCheckers").GetArrayLength());
    }
}
