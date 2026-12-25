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

public class LandAndBuildingAreaTests
{
    private sealed class FakeEnv : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "AddisHousing.Tests";
        public string ContentRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "addis-area-tests");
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
        var now = DateTime.UtcNow;

        db.Users.Add(new User
        {
            Id = ownerId,
            FullName = "Area Test Owner",
            IsOwner = true,
            VerificationStatus = VerificationStatus.Verified,
            IsActive = true,
            CreatedAtUtc = now
        });
        db.SaveChanges();

        var service = new ListingsService(db, new LocalPhotoStorage(new FakeEnv()));
        return (db, service, ownerId);
    }

    private static IReadOnlyList<PhotoUploadFile> OnePhoto()
    {
        var bytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46 };
        return new List<PhotoUploadFile>
        {
            new("photo.jpg", "image/jpeg", bytes.Length, new MemoryStream(bytes))
        };
    }

    private static CreateListingRequest MakeRequest(
        ListingPurpose purpose,
        decimal price,
        decimal? landAreaSqm,
        decimal? buildingAreaSqm,
        int propertyTypeId = 1) => new()
    {
        Title = "Test Property",
        Description = "Property area test description",
        Purpose = purpose,
        PropertyTypeId = propertyTypeId,
        NeighborhoodId = 1,
        PriceEtb = price,
        PriceType = purpose == ListingPurpose.ForSale ? PriceType.TotalForSale : PriceType.PerMonth,
        Bedrooms = 3,
        Bathrooms = 2,
        AreaSqm = 120,
        LandAreaSqm = landAreaSqm,
        BuildingAreaSqm = buildingAreaSqm,
        AvailableFrom = DateOnly.FromDateTime(DateTime.UtcNow),
        PosterType = PosterType.Owner
    };

    [Fact]
    public async Task Create_SaleListing_SavesLandAndBuildingArea()
    {
        var (_, service, ownerId) = CreateSut();

        var result = await service.CreateListingAsync(
            ownerId,
            MakeRequest(ListingPurpose.ForSale, 8_000_000m, landAreaSqm: 250m, buildingAreaSqm: 180m),
            OnePhoto());

        Assert.True(result.Succeeded);
        Assert.Equal(250m, result.Data!.LandAreaSqm);
        Assert.Equal(180m, result.Data.BuildingAreaSqm);
    }

    [Fact]
    public async Task Create_RentListing_SavesLandAndBuildingArea()
    {
        var (_, service, ownerId) = CreateSut();

        var result = await service.CreateListingAsync(
            ownerId,
            MakeRequest(ListingPurpose.ForRent, 25_000m, landAreaSqm: 200m, buildingAreaSqm: 140m),
            OnePhoto());

        Assert.True(result.Succeeded);
        Assert.Equal(200m, result.Data!.LandAreaSqm);
        Assert.Equal(140m, result.Data.BuildingAreaSqm);
    }

    [Fact]
    public async Task Create_ApartmentWithNullLandArea_Succeeds()
    {
        var (_, service, ownerId) = CreateSut();

        var result = await service.CreateListingAsync(
            ownerId,
            MakeRequest(ListingPurpose.ForRent, 18_000m, landAreaSqm: null, buildingAreaSqm: 95m, propertyTypeId: 2),
            OnePhoto());

        Assert.True(result.Succeeded);
        Assert.Null(result.Data!.LandAreaSqm);
        Assert.Equal(95m, result.Data.BuildingAreaSqm);
    }

    [Fact]
    public async Task Create_MultiStorey_BuildingAreaGreaterThanLandArea_Succeeds()
    {
        var (_, service, ownerId) = CreateSut();

        var result = await service.CreateListingAsync(
            ownerId,
            MakeRequest(ListingPurpose.ForSale, 15_000_000m, landAreaSqm: 150m, buildingAreaSqm: 380m),
            OnePhoto());

        Assert.True(result.Succeeded);
        Assert.Equal(150m, result.Data!.LandAreaSqm);
        Assert.Equal(380m, result.Data.BuildingAreaSqm);
    }

    [Fact]
    public async Task ExistingListing_WithNullAreas_LoadsWithoutError()
    {
        var (db, service, ownerId) = CreateSut();
        var now = DateTime.UtcNow;
        var listingId = Guid.NewGuid();

        db.Listings.Add(new Listing
        {
            Id = listingId,
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Legacy Apt",
            Description = "Existing listing before land/building area",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 12_000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 80m,
            LandAreaSqm = null,
            BuildingAreaSqm = null,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Approved,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
        await db.SaveChangesAsync();

        var detail = await service.GetApprovedDetailAsync(listingId, isAuthenticated: true);
        Assert.True(detail.Succeeded);
        Assert.Null(detail.Data!.LandAreaSqm);
        Assert.Null(detail.Data.BuildingAreaSqm);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(-50, 100)]
    [InlineData(200, 0)]
    [InlineData(200, -10)]
    public async Task Create_ZeroOrNegativeAreas_ReturnsBadRequest(decimal land, decimal building)
    {
        var (_, service, ownerId) = CreateSut();

        var result = await service.CreateListingAsync(
            ownerId,
            MakeRequest(ListingPurpose.ForRent, 15_000m, landAreaSqm: land, buildingAreaSqm: building),
            OnePhoto());

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
    }
}
