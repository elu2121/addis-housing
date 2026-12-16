using AddisHousing.Application.DTOs.Listings;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using AddisHousing.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace AddisHousing.Tests;

public class ListingsServiceTests
{
    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "AddisHousing.Tests";
        public string ContentRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "AddisHousingTests", Guid.NewGuid().ToString("N"));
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
            FullName = "Owner One",
            Phone = "+251911000001",
            PasswordHash = "hash",
            IsOwner = true,
            VerificationStatus = VerificationStatus.Verified,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        });
        db.SaveChanges();

        var storage = new LocalPhotoStorage(new FakeHostEnvironment());
        return (db, new ListingsService(db, storage), ownerId);
    }

    [Fact]
    public async Task CreateListingAsync_NoPhotos_ReturnsBadRequest()
    {
        var (_, service, ownerId) = CreateSut();

        var result = await service.CreateListingAsync(ownerId, new CreateListingRequest
        {
            Title = "Test Apartment",
            Description = "Nice place",
            Purpose = ListingPurpose.ForRent,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            PriceEtb = 20000,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            AvailableFrom = DateOnly.FromDateTime(DateTime.UtcNow),
            PosterType = PosterType.Owner
        }, []);

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task CreateListingAsync_ValidRequest_DefaultsToPendingAndFree()
    {
        var (_, service, ownerId) = CreateSut();
        await using var stream = new MemoryStream(new byte[] { 1, 2, 3, 4 });
        var photos = new List<PhotoUploadFile>
        {
            new("photo1.jpg", "image/jpeg", stream.Length, stream)
        };

        var result = await service.CreateListingAsync(ownerId, new CreateListingRequest
        {
            Title = "Bole 2BR",
            Description = "Spacious 2 bedroom",
            Purpose = ListingPurpose.ForRent,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            PriceEtb = 25000,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            AvailableFrom = DateOnly.FromDateTime(DateTime.UtcNow),
            PosterType = PosterType.Owner,
            FacilityIds = [1, 2]
        }, photos);

        Assert.True(result.Succeeded);
        Assert.Equal(201, result.StatusCode);
        Assert.Equal("Pending", result.Data!.Status);
        Assert.Equal("Free", result.Data.Tier);
        Assert.Single(result.Data.PhotoUrls);
    }

    [Fact]
    public async Task SearchApprovedAsync_OrdersByTierPriorityThenNewest()
    {
        var (db, service, ownerId) = CreateSut();
        var now = DateTime.UtcNow;

        db.Listings.AddRange(
            new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                PropertyTypeId = 2,
                NeighborhoodId = 1,
                Title = "Free Listing",
                Description = "Desc",
                Purpose = ListingPurpose.ForRent,
                PriceEtb = 15000,
                PriceType = PriceType.PerMonth,
                Bedrooms = 1,
                AvailableFrom = DateOnly.FromDateTime(now),
                PosterType = PosterType.Owner,
                Status = ListingStatus.Approved,
                Tier = ListingTier.Free,
                ApprovedAtUtc = now,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            },
            new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                PropertyTypeId = 2,
                NeighborhoodId = 1,
                Title = "Premium Listing",
                Description = "Desc",
                Purpose = ListingPurpose.ForRent,
                PriceEtb = 35000,
                PriceType = PriceType.PerMonth,
                Bedrooms = 3,
                AvailableFrom = DateOnly.FromDateTime(now),
                PosterType = PosterType.Owner,
                Status = ListingStatus.Approved,
                Tier = ListingTier.Premium,
                ApprovedAtUtc = now.AddHours(-2),
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            },
            new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = ownerId,
                PropertyTypeId = 2,
                NeighborhoodId = 1,
                Title = "Featured Listing",
                Description = "Desc",
                Purpose = ListingPurpose.ForRent,
                PriceEtb = 25000,
                PriceType = PriceType.PerMonth,
                Bedrooms = 2,
                AvailableFrom = DateOnly.FromDateTime(now),
                PosterType = PosterType.Owner,
                Status = ListingStatus.Approved,
                Tier = ListingTier.Featured,
                ApprovedAtUtc = now.AddHours(-1),
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });
        await db.SaveChangesAsync();

        var result = await service.SearchApprovedAsync(new ListingSearchQuery());

        Assert.True(result.Succeeded);
        Assert.Equal(3, result.Data!.Count);
        Assert.Equal("Premium Listing", result.Data[0].Title);
        Assert.Equal("Featured Listing", result.Data[1].Title);
        Assert.Equal("Free Listing", result.Data[2].Title);
    }

    [Fact]
    public async Task GetApprovedDetailAsync_MasksOwnerPhoneForGuest_ShowsForAuthenticated()
    {
        var (db, service, ownerId) = CreateSut();
        var listingId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        db.Listings.Add(new Listing
        {
            Id = listingId,
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Approved Listing",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 20000,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Approved,
            Tier = ListingTier.Free,
            ApprovedAtUtc = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
        await db.SaveChangesAsync();

        var guestResult = await service.GetApprovedDetailAsync(listingId, isAuthenticated: false);
        Assert.True(guestResult.Succeeded);
        Assert.Null(guestResult.Data!.OwnerPhone);

        var authResult = await service.GetApprovedDetailAsync(listingId, isAuthenticated: true);
        Assert.True(authResult.Succeeded);
        Assert.Equal("+251911000001", authResult.Data!.OwnerPhone);
    }
}
