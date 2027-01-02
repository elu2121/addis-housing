using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using AddisHousing.Infrastructure.Storage;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace AddisHousing.Tests;

public class ListingCoordinatesPrivacyTests
{
    private sealed class FakeEnv : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "AddisHousing.Tests";
        public string ContentRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "addis-coord-tests");
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public async Task PublicDetail_ReturnsStableApproximateLocation_NotExact()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var ownerId = Guid.NewGuid();
        var listingId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        db.Users.Add(new User { Id = ownerId, FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = now });
        db.Listings.Add(new Listing
        {
            Id = listingId,
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Bole Apartment",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 25000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 90,
            Latitude = 8.995000,
            Longitude = 38.786000,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Approved,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
        await db.SaveChangesAsync();

        var service = new ListingsService(db, new LocalPhotoStorage(new FakeEnv()));

        var r1 = await service.GetApprovedDetailAsync(listingId, isAuthenticated: true);
        var r2 = await service.GetApprovedDetailAsync(listingId, isAuthenticated: true);

        Assert.True(r1.Succeeded);
        Assert.True(r1.Data!.IsApproximateLocation);
        Assert.Equal(300, r1.Data.ApproxRadiusMeters);
        // Must NOT match exact coordinates
        Assert.NotEqual(8.995000, r1.Data.Latitude);
        // Must be deterministic/stable for the same listing
        Assert.Equal(r1.Data.Latitude, r2.Data!.Latitude);
        Assert.Equal(r1.Data.Longitude, r2.Data.Longitude);
    }

    [Fact]
    public async Task Guest_CanOpenPublishedListing_CannotOpenUnpublished()
    {
        var method = typeof(AddisHousing.Api.Controllers.ListingsController).GetMethod(nameof(AddisHousing.Api.Controllers.ListingsController.GetDetail));
        Assert.NotNull(method);
        Assert.NotEmpty(method!.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute), inherit: true));

        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"guest_detail_{Guid.NewGuid()}")
            .Options);
        var now = DateTime.UtcNow;
        var owner = new User { Id = Guid.NewGuid(), FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = now };
        var hood = new Neighborhood { Id = 1, SubCity = "Bole", NameEn = "Bole", NameAm = "ቦሌ", IsActive = true };
        var ptype = new PropertyType { Id = 1, NameEn = "Apartment", NameAm = "አፓርታማ" };
        var publishedId = Guid.NewGuid();
        var pendingId = Guid.NewGuid();

        db.Users.Add(owner);
        db.Neighborhoods.Add(hood);
        db.PropertyTypes.Add(ptype);
        db.Listings.AddRange(
            new Listing { Id = publishedId, OwnerId = owner.Id, NeighborhoodId = 1, PropertyTypeId = 1, Title = "Pub", Status = ListingStatus.Approved, CreatedAtUtc = now, UpdatedAtUtc = now },
            new Listing { Id = pendingId, OwnerId = owner.Id, NeighborhoodId = 1, PropertyTypeId = 1, Title = "Pend", Status = ListingStatus.Pending, CreatedAtUtc = now, UpdatedAtUtc = now });
        await db.SaveChangesAsync();

        var service = new ListingsService(db, new LocalPhotoStorage(new FakeEnv()));

        var pubRes = await service.GetApprovedDetailAsync(publishedId, isAuthenticated: false);
        Assert.True(pubRes.Succeeded);

        var pendRes = await service.GetApprovedDetailAsync(pendingId, isAuthenticated: false);
        Assert.False(pendRes.Succeeded);
        Assert.Equal(404, pendRes.StatusCode);
    }
}
