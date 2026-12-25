using AddisHousing.Application.DTOs.Checker;
using AddisHousing.Application.DTOs.Listings;
using AddisHousing.Application.DTOs.Moderation;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using AddisHousing.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace AddisHousing.Tests;

public class EndToEndWorkflowTests
{
    private sealed class FakeEnv : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "AddisHousing.Tests";
        public string ContentRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "addis-e2e-tests");
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static (AppDbContext Db, Guid OwnerId, Guid CheckerId, Guid AdminId, Guid Seeker1, Guid Seeker2, Guid Seeker3) CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var now = DateTime.UtcNow;
        var ownerId = Guid.NewGuid();
        var checkerId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var s1 = Guid.NewGuid();
        var s2 = Guid.NewGuid();
        var s3 = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = ownerId, FullName = "Abebe Bikila", IsOwner = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = checkerId, FullName = "Checker One", IsChecker = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = adminId, FullName = "Admin One", IsAdmin = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = s1, FullName = "Seeker 1", IsSeeker = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = s2, FullName = "Seeker 2", IsSeeker = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = s3, FullName = "Seeker 3", IsSeeker = true, IsActive = true, CreatedAtUtc = now });
        db.SaveChanges();
        return (db, ownerId, checkerId, adminId, s1, s2, s3);
    }

    [Fact]
    public async Task FullLifecycle_PostPayRegistryAssignInspectPublishExpire()
    {
        var (db, ownerId, checkerId, adminId, _, _, _) = CreateDb();
        var listingsService = new ListingsService(db, new LocalPhotoStorage(new FakeEnv()));
        var registryService = new SimulatedRegistryService(db);
        var checkerService = new CheckerService(db, null!);

        // 1. Post listing
        var now = DateTime.UtcNow;
        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 1,
            NeighborhoodId = 1,
            Title = "E2E Bole House",
            Description = "Complete lifecycle test",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 25000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 3,
            Bathrooms = 2,
            AreaSqm = 120m,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Pending,
            Tier = ListingTier.Free,
            PeriodDays = 15,
            IsPaid = false,
            OwnerFullName = "Abebe Bikila",
            OwnerNationalIdPending = "FAKE-1000-0001",
            HouseNumber = "H-101",
            OwnerConsentAccepted = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        // 2. Simulate verified payment
        listing.IsPaid = true;
        await db.SaveChangesAsync();

        // 3. Registry Match
        var reg = await registryService.CheckListingAsync(listing.Id);
        Assert.True(reg.Succeeded);
        Assert.Equal("Match", reg.Data!.Status);

        // 4. Assign checker
        var assign = await checkerService.AssignCheckerAsync(adminId, listing.Id, new AssignCheckerRequest { CheckerId = checkerId });
        Assert.True(assign.Succeeded);

        // 5. Checker approve
        var inspect = await checkerService.SubmitInspectionAsync(checkerId, listing.Id, new SubmitInspectionRequest
        {
            VisitDate = DateOnly.FromDateTime(now),
            AvailabilityConfirmed = true,
            PriceConfirmed = true,
            RightToTransactConfirmed = true,
            Approve = true
        });
        Assert.True(inspect.Succeeded);

        // 6. Publish for 15 days
        listing.Status = ListingStatus.Approved;
        listing.ApprovedAtUtc = now;
        listing.ExpiresAtUtc = now.AddDays(15);
        await db.SaveChangesAsync();

        // 7. Seeker sees it in public search
        var visible = await listingsService.SearchApprovedAsync(new ListingSearchQuery());
        Assert.Contains(visible.Data!, x => x.Id == listing.Id);

        // 8. Simulate 15 days passing -> hidden from public search & detail, kept in DB for owner History
        listing.ExpiresAtUtc = now.AddMinutes(-1);
        await db.SaveChangesAsync();

        var afterExpiry = await listingsService.SearchApprovedAsync(new ListingSearchQuery());
        Assert.DoesNotContain(afterExpiry.Data!, x => x.Id == listing.Id);

        var detailAfterExpiry = await listingsService.GetApprovedDetailAsync(listing.Id, isAuthenticated: true);
        Assert.False(detailAfterExpiry.Succeeded);
        Assert.Equal(404, detailAfterExpiry.StatusCode);

        // Still exists in DB for owner History
        Assert.NotNull(await db.Listings.FindAsync(listing.Id));
    }

    [Fact]
    public async Task ThreeAlreadyRentedReports_SuspendListing()
    {
        var (db, ownerId, _, _, s1, s2, s3) = CreateDb();
        var listingsService = new ListingsService(db, new LocalPhotoStorage(new FakeEnv()));
        var now = DateTime.UtcNow;

        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 1,
            NeighborhoodId = 1,
            Title = "Reported House",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 15000m,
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
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        await listingsService.ReportListingAsync(s1, listing.Id, new ReportListingRequest { Reason = ReportReason.AlreadyRented });
        await listingsService.ReportListingAsync(s2, listing.Id, new ReportListingRequest { Reason = ReportReason.AlreadyRented });
        await listingsService.ReportListingAsync(s3, listing.Id, new ReportListingRequest { Reason = ReportReason.AlreadyRented });

        var reloaded = await db.Listings.FindAsync(listing.Id);
        Assert.Equal(ListingStatus.Suspended, reloaded!.Status);
    }
}
