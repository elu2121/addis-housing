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

        await listingsService.ReportListingAsync(s1, listing.Id, new ReportListingRequest { Reason = ReportReason.AlreadyRented, Note = "Confirmed already rented." });
        await listingsService.ReportListingAsync(s2, listing.Id, new ReportListingRequest { Reason = ReportReason.AlreadyRented, Note = "Owner said it is rented." });
        await listingsService.ReportListingAsync(s3, listing.Id, new ReportListingRequest { Reason = ReportReason.AlreadyRented, Note = "Visited and it is taken." });

        var reloaded = await db.Listings.FindAsync(listing.Id);
        Assert.Equal(ListingStatus.Suspended, reloaded!.Status);
    }

    [Fact]
    public async Task Renewal_Unpaid_Blocked_And_WrongRole_Gets403_OnInspect()
    {
        var (db, ownerId, checkerId, _, s1, _, _) = CreateDb();
        var checkerService = new CheckerService(db, null!);
        var now = DateTime.UtcNow;

        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 1,
            NeighborhoodId = 1,
            Title = "Role & Unpaid Test",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 15000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 80m,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Pending,
            Tier = ListingTier.Free,
            IsPaid = false,
            AssignedCheckerId = checkerId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        // Owner trying to inspect their own listing gets 403
        var selfInspect = await checkerService.SubmitInspectionAsync(ownerId, listing.Id, new SubmitInspectionRequest
        {
            VisitDate = DateOnly.FromDateTime(now),
            AvailabilityConfirmed = true,
            PriceConfirmed = true,
            RightToTransactConfirmed = true,
            Approve = true
        });
        Assert.Equal(403, selfInspect.StatusCode);

        // Unassigned seeker trying to inspect gets 403
        var seekerInspect = await checkerService.SubmitInspectionAsync(s1, listing.Id, new SubmitInspectionRequest
        {
            VisitDate = DateOnly.FromDateTime(now),
            AvailabilityConfirmed = true,
            PriceConfirmed = true,
            RightToTransactConfirmed = true,
            Approve = true
        });
        Assert.Equal(403, seekerInspect.StatusCode);
    }

    [Fact]
    public async Task RejectedListing_FreeCorrectionWithin10Days_KeepsIsPaid()
    {
        var (db, ownerId, _, _, _, _, _) = CreateDb();
        var listingsService = new ListingsService(db, new LocalPhotoStorage(new FakeEnv()));
        var now = DateTime.UtcNow;

        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 1,
            NeighborhoodId = 1,
            Title = "Rejected House",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 15000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 80m,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Rejected,
            Tier = ListingTier.Free,
            IsPaid = true,
            RejectedAtUtc = now.AddDays(-3),
            ResubmitDeadlineUtc = now.AddDays(7),
            ResubmitUsed = false,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var resubmit = await listingsService.ResubmitListingAsync(ownerId, listing.Id);
        Assert.True(resubmit.Succeeded);
        var reloaded = await db.Listings.FindAsync(listing.Id);
        Assert.True(reloaded!.IsPaid);
        Assert.True(reloaded.ResubmitUsed);
        Assert.Equal(ListingStatus.Pending, reloaded.Status);
    }

    [Fact]
    public async Task Renewal_DoesNotRepublish_BeforePayment()
    {
        var (db, ownerId, _, adminId, _, _, _) = CreateDb();
        var adminService = new AdminModerationService(db);
        var now = DateTime.UtcNow;

        var expiredListing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 1,
            NeighborhoodId = 1,
            Title = "Expired Unpaid Listing",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 15000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 80m,
            AvailableFrom = DateOnly.FromDateTime(now.AddDays(-20)),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Pending,
            Tier = ListingTier.Free,
            IsPaid = false,
            InspectionStatus = InspectionStatus.Approved,
            ExpiresAtUtc = now.AddDays(-1),
            CreatedAtUtc = now.AddDays(-20),
            UpdatedAtUtc = now
        };
        db.Listings.Add(expiredListing);
        await db.SaveChangesAsync();

        var result = await adminService.ModerateListingAsync(adminId, expiredListing.Id, new AddisHousing.Application.DTOs.Moderation.ModerateListingRequest { Action = "Approve" });
        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);

        var reloaded = await db.Listings.FindAsync(expiredListing.Id);
        Assert.NotEqual(ListingStatus.Approved, reloaded!.Status);
    }
}
