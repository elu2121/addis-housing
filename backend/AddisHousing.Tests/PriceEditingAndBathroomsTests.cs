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

public class PriceEditingAndBathroomsTests
{
    private sealed class FakeEnv : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "AddisHousing.Tests";
        public string ContentRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "addis-price-tests");
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static (AppDbContext Db, ListingsService Service, Guid OwnerId, Guid ListingId) CreateSut(decimal initialPrice = 10000m)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var ownerId = Guid.NewGuid();
        var listingId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        db.Users.Add(new User { Id = ownerId, FullName = "Owner", IsOwner = true, VerificationStatus = VerificationStatus.Verified, IsActive = true, CreatedAtUtc = now });
        db.Listings.Add(new Listing
        {
            Id = listingId,
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Apt",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = initialPrice,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 85,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Approved,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
        db.SaveChanges();

        var service = new ListingsService(db, new LocalPhotoStorage(new FakeEnv()));
        return (db, service, ownerId, listingId);
    }

    private static UpdateListingRequest MakeUpdate(decimal price, int bathrooms = 2) => new()
    {
        Title = "Apt",
        Description = "Desc",
        Purpose = ListingPurpose.ForRent,
        PropertyTypeId = 2,
        NeighborhoodId = 1,
        PriceEtb = price,
        PriceType = PriceType.PerMonth,
        Bedrooms = 2,
        Bathrooms = bathrooms,
        AreaSqm = 85,
        AvailableFrom = DateOnly.FromDateTime(DateTime.UtcNow),
        PosterType = PosterType.Owner
    };

    [Fact]
    public async Task PriceEdit_AllowsUpToTwoChanges_BlocksThird()
    {
        var (db, service, ownerId, listingId) = CreateSut(10000m);

        var r1 = await service.UpdateListingAsync(ownerId, listingId, MakeUpdate(10500m, bathrooms: 2));
        Assert.True(r1.Succeeded);
        Assert.Equal(2, r1.Data!.Bathrooms);
        Assert.Equal(1, r1.Data.PriceChangeCount);
        Assert.NotNull(r1.Data.PriceUpdatedAtUtc);

        var r2 = await service.UpdateListingAsync(ownerId, listingId, MakeUpdate(11000m, bathrooms: 2));
        Assert.True(r2.Succeeded);
        Assert.Equal(2, r2.Data!.PriceChangeCount);

        var r3 = await service.UpdateListingAsync(ownerId, listingId, MakeUpdate(11500m, bathrooms: 2));
        Assert.False(r3.Succeeded);
        Assert.Equal(400, r3.StatusCode);
        Assert.Equal(2, db.AuditLogs.Count(a => a.Action == "PriceChanged"));
    }

    [Fact]
    public async Task PriceEdit_IncreaseAboveThreshold_SetsPendingPriceAndAudits()
    {
        var (db, service, ownerId, listingId) = CreateSut(10000m);
        db.FeeSettings.Add(new FeeSetting { Key = "Price:IncreaseApprovalPercent", Value = 10m, IsPercent = true, Description = "Approval threshold", UpdatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        // +15% increase exceeds 10% threshold
        var res = await service.UpdateListingAsync(ownerId, listingId, MakeUpdate(11500m));
        Assert.True(res.Succeeded);
        Assert.Equal(10000m, res.Data!.PriceEtb);
        Assert.Equal(11500m, res.Data.PendingPriceEtb);
        Assert.Contains(db.AuditLogs, a => a.Action == "PriceIncreasePendingApproval");
    }
}
