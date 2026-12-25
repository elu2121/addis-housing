using AddisHousing.Application.DTOs.Listings;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using AddisHousing.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace AddisHousing.Tests;

public class ShortTermFilterTests
{
    private sealed class FakeEnv : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "AddisHousing.Tests";
        public string ContentRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "addis-shortterm-tests");
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static (AppDbContext Db, ListingsService Service, Guid OwnerId) CreateSut()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var ownerId = Guid.NewGuid();
        db.Users.Add(new User
        {
            Id = ownerId,
            FullName = "Short-Term Host",
            IsOwner = true,
            VerificationStatus = VerificationStatus.Verified,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        });
        db.SaveChanges();

        var service = new ListingsService(db, new LocalPhotoStorage(new FakeEnv()));
        return (db, service, ownerId);
    }

    [Fact]
    public async Task SearchApprovedAsync_FiltersByNeighborhoodDatesAndPeople()
    {
        var (db, service, ownerId) = CreateSut();
        var now = DateTime.UtcNow;

        db.Listings.AddRange(
            new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                PropertyTypeId = 1,
                NeighborhoodId = 1,
                Title = "Match Short-Term",
                Description = "Fits dates and 4 people",
                Purpose = ListingPurpose.ForRent,
                PriceEtb = 2500m,
                PriceType = PriceType.PerDay,
                Bedrooms = 2,
                Bathrooms = 1,
                AreaSqm = 80m,
                Capacity = 4,
                MinimumStayDays = 2,
                AvailableFrom = new DateOnly(2026, 12, 1),
                AvailableUntil = new DateOnly(2026, 12, 31),
                PosterType = PosterType.Owner,
                Status = ListingStatus.Approved,
                Tier = ListingTier.Free,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            },
            new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                PropertyTypeId = 1,
                NeighborhoodId = 1,
                Title = "Too Small Capacity",
                Description = "Only 2 people",
                Purpose = ListingPurpose.ForRent,
                PriceEtb = 1500m,
                PriceType = PriceType.PerDay,
                Bedrooms = 1,
                Bathrooms = 1,
                AreaSqm = 45m,
                Capacity = 2,
                MinimumStayDays = 1,
                AvailableFrom = new DateOnly(2026, 12, 1),
                AvailableUntil = new DateOnly(2026, 12, 31),
                PosterType = PosterType.Owner,
                Status = ListingStatus.Approved,
                Tier = ListingTier.Free,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });
        await db.SaveChangesAsync();

        var result = await service.SearchApprovedAsync(new ListingSearchQuery
        {
            NeighborhoodId = 1,
            CheckIn = new DateOnly(2026, 12, 10),
            CheckOut = new DateOnly(2026, 12, 15),
            People = 3
        });

        Assert.True(result.Succeeded);
        Assert.Single(result.Data!);
        Assert.Equal("Match Short-Term", result.Data![0].Title);
    }
}
