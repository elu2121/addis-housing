using System.Security.Claims;
using AddisHousing.Api.Controllers;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Tests;

public class MarketAndRecommendationsTests
{
    [Fact]
    public void RecommendationsEndpoint_RequiresSeekerOnlyPolicy()
    {
        var method = typeof(MarketAndRecommendationsController).GetMethod(nameof(MarketAndRecommendationsController.GetRecommendations))!;
        var attr = method.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).OfType<AuthorizeAttribute>().Single();
        Assert.Equal("SeekerOnly", attr.Policy);
    }

    [Fact]
    public async Task GetMarket_FewerThan3ReturnsNotEnoughData_ExcludesExpired()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var now = DateTime.UtcNow;
        var owner = new User { Id = Guid.NewGuid(), FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = now };
        db.Users.Add(owner);
        db.Listings.AddRange(
            new Listing { Id = Guid.NewGuid(), OwnerId = owner.Id, PropertyTypeId = 1, NeighborhoodId = 1, Title = "L1", Description = "D", Purpose = ListingPurpose.ForRent, PriceEtb = 10000m, PriceType = PriceType.PerMonth, Bedrooms = 2, Bathrooms = 1, AreaSqm = 80m, AvailableFrom = DateOnly.FromDateTime(now), PosterType = PosterType.Owner, Status = ListingStatus.Approved, Tier = ListingTier.Free, ExpiresAtUtc = now.AddDays(5), CreatedAtUtc = now, UpdatedAtUtc = now },
            new Listing { Id = Guid.NewGuid(), OwnerId = owner.Id, PropertyTypeId = 1, NeighborhoodId = 1, Title = "L2", Description = "D", Purpose = ListingPurpose.ForRent, PriceEtb = 20000m, PriceType = PriceType.PerMonth, Bedrooms = 2, Bathrooms = 1, AreaSqm = 80m, AvailableFrom = DateOnly.FromDateTime(now), PosterType = PosterType.Owner, Status = ListingStatus.Approved, Tier = ListingTier.Free, ExpiresAtUtc = now.AddDays(5), CreatedAtUtc = now, UpdatedAtUtc = now },
            new Listing { Id = Guid.NewGuid(), OwnerId = owner.Id, PropertyTypeId = 1, NeighborhoodId = 1, Title = "Expired", Description = "D", Purpose = ListingPurpose.ForRent, PriceEtb = 99000m, PriceType = PriceType.PerMonth, Bedrooms = 2, Bathrooms = 1, AreaSqm = 80m, AvailableFrom = DateOnly.FromDateTime(now), PosterType = PosterType.Owner, Status = ListingStatus.Approved, Tier = ListingTier.Free, ExpiresAtUtc = now.AddDays(-1), CreatedAtUtc = now, UpdatedAtUtc = now });
        await db.SaveChangesAsync();

        var controller = new MarketAndRecommendationsController();
        var ok = Assert.IsType<OkObjectResult>(await controller.GetMarket(db));
        var rows = Assert.IsAssignableFrom<IEnumerable<object>>(ok.Value).ToList();
        Assert.Single(rows);
        Assert.Equal(2, rows[0].GetType().GetProperty("count")!.GetValue(rows[0]));
        Assert.Equal("Not enough data", rows[0].GetType().GetProperty("status")!.GetValue(rows[0]));
    }
}
