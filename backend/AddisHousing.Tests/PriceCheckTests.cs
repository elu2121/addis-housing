using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Tests;

public class PriceCheckTests
{
    private static async Task<(AppDbContext Db, PriceCheckService Service, Listing Target)> CreateDbAsync(int comparableCount, decimal comparablePrice = 20000m)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        var now = DateTime.UtcNow;
        var owner = new User { Id = Guid.NewGuid(), FullName = "Owner", IsOwner = true, VerificationStatus = VerificationStatus.Verified, IsActive = true, CreatedAtUtc = now };
        db.Users.Add(owner);

        var target = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = owner.Id,
            PropertyTypeId = 1,
            NeighborhoodId = 1,
            Title = "Target",
            Description = "D",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = comparablePrice,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 80m,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Approved,
            Tier = ListingTier.Free,
            ApprovedAtUtc = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Listings.Add(target);

        for (var i = 0; i < comparableCount; i++)
        {
            db.Listings.Add(new Listing
            {
                Id = Guid.NewGuid(),
                OwnerId = owner.Id,
                PropertyTypeId = 1,
                NeighborhoodId = 1,
                Title = $"Comp {i}",
                Description = "D",
                Purpose = ListingPurpose.ForRent,
                PriceEtb = comparablePrice,
                PriceType = PriceType.PerMonth,
                Bedrooms = 2,
                Bathrooms = 1,
                AreaSqm = 80m,
                AvailableFrom = DateOnly.FromDateTime(now),
                PosterType = PosterType.Owner,
                Status = ListingStatus.Approved,
                Tier = ListingTier.Free,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });
        }
        await db.SaveChangesAsync();
        return (db, new PriceCheckService(db), target);
    }

    [Fact]
    public async Task FewerThan3Comparisons_ReturnsNotEnoughData()
    {
        var (_, svc, target) = await CreateDbAsync(comparableCount: 2);
        var res = await svc.CheckAsync(target, 30000m);

        Assert.Equal("Not enough data", res.ComparisonStatus);
        Assert.Null(res.MedianPriceEtb);
        Assert.False(res.IsAboveMedianWarning);
    }

    [Fact]
    public async Task PriceAbove30PercentMedian_FlagsWarning_NotBlocked()
    {
        var (_, svc, target) = await CreateDbAsync(comparableCount: 3, comparablePrice: 20000m);

        var okRes = await svc.CheckAsync(target, 25000m); // +25%
        Assert.False(okRes.IsAboveMedianWarning);

        var flagRes = await svc.CheckAsync(target, 27000m); // +35%
        Assert.True(flagRes.IsAboveMedianWarning);
        Assert.True(flagRes.FlaggedForAdmin);
        Assert.Equal(20000m, flagRes.MedianPriceEtb);
    }

    [Fact]
    public async Task RentIncreaseAbove11Point5Percent_ShowsExactWarning()
    {
        var (_, svc, target) = await CreateDbAsync(comparableCount: 3, comparablePrice: 20000m);

        var res = await svc.CheckAsync(target, proposedPrice: 23000m, previousPublishedPrice: 20000m); // +15%
        Assert.True(res.IsRentIncreaseWarning);
        Assert.True(res.FlaggedForAdmin);
        Assert.Contains(PriceCheckService.RentIncreaseWarningText, res.Warnings);
    }

    [Fact]
    public async Task CustomFeeSettingThresholds_AreReadFromDatabase()
    {
        var (db, svc, target) = await CreateDbAsync(comparableCount: 3, comparablePrice: 20000m);
        db.FeeSettings.AddRange(
            new FeeSetting { Key = PriceCheckService.HighAboveMedianKey, Description = "High %", Value = 10m, IsPercent = true, UpdatedAtUtc = DateTime.UtcNow },
            new FeeSetting { Key = PriceCheckService.RentIncreaseKey, Description = "Rent %", Value = 5m, IsPercent = true, UpdatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var res = await svc.CheckAsync(target, proposedPrice: 23000m, previousPublishedPrice: 20000m); // +15%
        Assert.Equal(10m, res.HighAboveMedianThresholdPercent);
        Assert.Equal(5m, res.RentIncreaseThresholdPercent);
        Assert.True(res.IsAboveMedianWarning);
        Assert.True(res.IsRentIncreaseWarning);
    }

    [Fact]
    public async Task CreateListing_ExpensivePrice_RecordsPriceFlaggedAuditLog_DoesNotBlock()
    {
        var (db, _, target) = await CreateDbAsync(comparableCount: 3, comparablePrice: 20000m);
        var env = new Microsoft.Extensions.FileProviders.NullFileProvider();
        var storage = new AddisHousing.Infrastructure.Storage.LocalPhotoStorage(new TestHostEnv(env));
        var listingsSvc = new ListingsService(db, storage);
        var bytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46 };
        var photos = new List<AddisHousing.Application.Interfaces.PhotoUploadFile>
        {
            new("photo.jpg", "image/jpeg", bytes.Length, new MemoryStream(bytes))
        };

        var created = await listingsSvc.CreateListingAsync(target.OwnerId, new AddisHousing.Application.DTOs.Listings.CreateListingRequest
        {
            Title = "Very Expensive Apt",
            Description = "Should save and flag",
            Purpose = ListingPurpose.ForRent,
            PropertyTypeId = 1,
            NeighborhoodId = 1,
            PriceEtb = 40000m, // +100% over 20,000 median
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 80m,
            AvailableFrom = DateOnly.FromDateTime(DateTime.UtcNow),
            PosterType = PosterType.Owner
        }, photos);

        Assert.True(created.Succeeded);
        var flag = await db.AuditLogs.FirstOrDefaultAsync(a => a.Action == "PriceFlagged" && a.TargetId == created.Data!.Id.ToString());
        Assert.NotNull(flag);
        Assert.Contains("40000", flag!.Reason);
        Assert.Contains("20000", flag.Reason);
    }

    private sealed class TestHostEnv(Microsoft.Extensions.FileProviders.IFileProvider fp) : Microsoft.Extensions.Hosting.IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Microsoft.Extensions.Hosting.Environments.Development;
        public string ApplicationName { get; set; } = "AddisHousing.Tests";
        public string ContentRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "addis-pricecheck-tests");
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = fp;
    }
}
