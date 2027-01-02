using AddisHousing.Application.DTOs.Listings;
using AddisHousing.Application.DTOs.Matching;
using AddisHousing.Application.DTOs.Moderation;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using AddisHousing.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AddisHousing.Tests;

public class AutoMatchingIntegrationTests
{
    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<string> Errors { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel >= LogLevel.Error)
                Errors.Add(formatter(state, exception));
        }
    }

    private sealed class ThrowingMatchingService : IMatchingService
    {
        public Task<int> MatchForHousingNeedAsync(Guid housingNeedId, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Simulated matching failure for need");

        public Task<int> MatchForListingAsync(Guid listingId, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Simulated matching failure for listing");
    }

    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    [Fact]
    public async Task AdminApprove_TriggersMatching_CreatesAlertsAndNotifications_NoDuplicates()
    {
        using var db = CreateDb();
        var now = DateTime.UtcNow;
        var adminId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var seekerId = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = adminId, FullName = "Admin", IsAdmin = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = ownerId, FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = seekerId, FullName = "Seeker", IsSeeker = true, IsActive = true, CreatedAtUtc = now }
        );

        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Approved Auto Match",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 15000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Pending,
            IsPaid = true,
            InspectionStatus = InspectionStatus.Approved,
            PeriodDays = 15,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var matching = new MatchingService(db);
        var needSvc = new HousingNeedService(db, matching);
        await needSvc.CreateAsync(seekerId, new UpsertHousingNeedRequest
        {
            Purpose = ListingPurpose.ForRent,
            PropertyTypeIds = [2],
            NeighborhoodIds = [1],
            MaxBudgetEtb = 20000m,
            IsActive = true
        });

        // Unpublished listing must not have matched yet
        Assert.Empty(db.MatchAlerts);

        var adminSvc = new AdminModerationService(db, matching);
        var res = await adminSvc.ModerateListingAsync(adminId, listing.Id, new ModerateListingRequest { Action = "Approve" });
        Assert.True(res.Succeeded);
        Assert.Single(db.MatchAlerts);
        Assert.Single(db.Notifications);

        // Repeat trigger creates no duplicates
        var second = await matching.MatchForListingAsync(listing.Id);
        Assert.Equal(0, second);
        Assert.Single(db.MatchAlerts);
    }

    [Fact]
    public async Task AdminSuspend_DoesNotTriggerMatching()
    {
        using var db = CreateDb();
        var now = DateTime.UtcNow;
        var adminId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var seekerId = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = adminId, FullName = "Admin", IsAdmin = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = ownerId, FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = seekerId, FullName = "Seeker", IsSeeker = true, IsActive = true, CreatedAtUtc = now }
        );

        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Suspended House",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 15000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Pending,
            IsPaid = true,
            PeriodDays = 15,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var matching = new MatchingService(db);
        var needSvc = new HousingNeedService(db, matching);
        await needSvc.CreateAsync(seekerId, new UpsertHousingNeedRequest
        {
            Purpose = ListingPurpose.ForRent,
            PropertyTypeIds = [2],
            NeighborhoodIds = [1],
            MaxBudgetEtb = 20000m,
            IsActive = true
        });

        var adminSvc = new AdminModerationService(db, matching);
        var res = await adminSvc.ModerateListingAsync(adminId, listing.Id, new ModerateListingRequest { Action = "Suspend", Reason = "Policy check" });
        Assert.True(res.Succeeded);
        Assert.Empty(db.MatchAlerts);
    }

    [Fact]
    public async Task MatchingFailure_DoesNotBlockAdminApproval_AndLogsError()
    {
        using var db = CreateDb();
        var now = DateTime.UtcNow;
        var adminId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = adminId, FullName = "Admin", IsAdmin = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = ownerId, FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = now }
        );

        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Resilient Approval",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 15000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Pending,
            IsPaid = true,
            InspectionStatus = InspectionStatus.Approved,
            PeriodDays = 15,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var logger = new RecordingLogger<AdminModerationService>();
        var adminSvc = new AdminModerationService(db, new ThrowingMatchingService(), logger);
        var res = await adminSvc.ModerateListingAsync(adminId, listing.Id, new ModerateListingRequest { Action = "Approve" });

        Assert.True(res.Succeeded);
        Assert.Equal(ListingStatus.Approved, (await db.Listings.FindAsync(listing.Id))!.Status);
        Assert.Single(logger.Errors);
    }

    [Fact]
    public async Task HousingNeedCreateAndUpdate_SucceedWhenMatchingFails_AndLogsError()
    {
        using var db = CreateDb();
        var seekerId = Guid.NewGuid();
        db.Users.Add(new User { Id = seekerId, FullName = "Seeker", IsSeeker = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var logger = new RecordingLogger<HousingNeedService>();
        var needSvc = new HousingNeedService(db, new ThrowingMatchingService(), logger);

        var req = new UpsertHousingNeedRequest
        {
            Purpose = ListingPurpose.ForRent,
            PropertyTypeIds = [2],
            NeighborhoodIds = [1],
            MaxBudgetEtb = 25000m,
            IsActive = true
        };

        var createRes = await needSvc.CreateAsync(seekerId, req);
        Assert.True(createRes.Succeeded);
        Assert.Single(logger.Errors);

        req.MaxBudgetEtb = 30000m;
        var updateRes = await needSvc.UpdateAsync(seekerId, createRes.Data!.Id, req);
        Assert.True(updateRes.Succeeded);
        Assert.Equal(2, logger.Errors.Count);
    }

    private sealed class TestHostEnv(string contentRootPath) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "AddisHousing.Tests";
        public string ContentRootPath { get; set; } = contentRootPath;
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private sealed class CountingMatchingService : IMatchingService
    {
        public int ListingCalls { get; private set; }
        public Task<int> MatchForHousingNeedAsync(Guid housingNeedId, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<int> MatchForListingAsync(Guid listingId, CancellationToken cancellationToken = default)
        {
            ListingCalls++;
            return Task.FromResult(0);
        }
    }

    [Fact]
    public async Task UpdatePublishedListing_RelevantEditTriggersMatching_UnrelatedDoesNot_DuplicatesPrevented()
    {
        using var db = CreateDb();
        var now = DateTime.UtcNow;
        var ownerId = Guid.NewGuid();
        var seekerId = Guid.NewGuid();
        db.Users.AddRange(
            new User { Id = ownerId, FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = seekerId, FullName = "Seeker", IsSeeker = true, IsActive = true, CreatedAtUtc = now }
        );

        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Initial Test Title",
            Description = "Initial listing description for re-matching test.",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 30000m, // above seeker budget initially
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 80m,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Approved,
            ExpiresAtUtc = now.AddDays(30),
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var realMatching = new MatchingService(db);
        var needSvc = new HousingNeedService(db, realMatching);
        await needSvc.CreateAsync(seekerId, new UpsertHousingNeedRequest
        {
            Purpose = ListingPurpose.ForRent,
            PropertyTypeIds = [2],
            NeighborhoodIds = [1],
            MaxBudgetEtb = 20000m,
            IsActive = true
        });
        Assert.Empty(db.MatchAlerts);

        var tempRoot = Path.Combine(Path.GetTempPath(), $"ah-rematch-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            var counter = new CountingMatchingService();
            var countingSvc = new ListingsService(db, new LocalPhotoStorage(new TestHostEnv(tempRoot)), counter);

            // Unrelated edit (title only) -> must NOT trigger matching
            var unrelated = await countingSvc.UpdateListingAsync(ownerId, listing.Id, new UpdateListingRequest
            {
                Title = "Updated Title",
                Description = "Updated Desc",
                Purpose = ListingPurpose.ForRent,
                PropertyTypeId = 2,
                NeighborhoodId = 1,
                PriceEtb = 30000m,
                PriceType = PriceType.PerMonth,
                Bedrooms = 2,
                Bathrooms = 1,
                AreaSqm = 80m,
                AvailableFrom = DateOnly.FromDateTime(now),
                PosterType = PosterType.Owner
            });
            Assert.True(unrelated.Succeeded);
            Assert.Equal(0, counter.ListingCalls);

            // Relevant edit (price lowered into seeker budget) -> triggers matching & creates alert
            var realSvc = new ListingsService(db, new LocalPhotoStorage(new TestHostEnv(tempRoot)), realMatching);
            var relevant = await realSvc.UpdateListingAsync(ownerId, listing.Id, new UpdateListingRequest
            {
                Title = "Updated Title",
                Description = "Updated Desc",
                Purpose = ListingPurpose.ForRent,
                PropertyTypeId = 2,
                NeighborhoodId = 1,
                PriceEtb = 18000m,
                PriceType = PriceType.PerMonth,
                Bedrooms = 2,
                Bathrooms = 1,
                AreaSqm = 80m,
                AvailableFrom = DateOnly.FromDateTime(now),
                PosterType = PosterType.Owner
            });
            Assert.True(relevant.Succeeded);
            Assert.Single(db.MatchAlerts);

            // Another relevant edit (bedrooms 2 -> 3) -> no duplicate alert
            var repeat = await realSvc.UpdateListingAsync(ownerId, listing.Id, new UpdateListingRequest
            {
                Title = "Updated Title",
                Description = "Updated Desc",
                Purpose = ListingPurpose.ForRent,
                PropertyTypeId = 2,
                NeighborhoodId = 1,
                PriceEtb = 18000m,
                PriceType = PriceType.PerMonth,
                Bedrooms = 3,
                Bathrooms = 1,
                AreaSqm = 80m,
                AvailableFrom = DateOnly.FromDateTime(now),
                PosterType = PosterType.Owner
            });
            Assert.True(repeat.Succeeded);
            Assert.Single(db.MatchAlerts);
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    }

    [Theory]
    [InlineData(ListingStatus.Pending)]
    [InlineData(ListingStatus.Suspended)]
    [InlineData(ListingStatus.Rejected)]
    public async Task UpdateUnpublishedOrSuspendedListing_DoesNotTriggerMatching(ListingStatus status)
    {
        using var db = CreateDb();
        var now = DateTime.UtcNow;
        var ownerId = Guid.NewGuid();
        db.Users.Add(new User { Id = ownerId, FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = now });

        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Test Listing Title",
            Description = "Test listing description for matching verification.",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 20000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 80m,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = status,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var tempRoot = Path.Combine(Path.GetTempPath(), $"ah-rematch-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            var counter = new CountingMatchingService();
            var svc = new ListingsService(db, new LocalPhotoStorage(new TestHostEnv(tempRoot)), counter);
            var res = await svc.UpdateListingAsync(ownerId, listing.Id, new UpdateListingRequest
            {
                Title = "Test Listing Title", Description = "Updated listing description for matching verification.", Purpose = ListingPurpose.ForRent, PropertyTypeId = 2,
                NeighborhoodId = 1, PriceEtb = 15000m, PriceType = PriceType.PerMonth,
                Bedrooms = 3, Bathrooms = 1, AreaSqm = 80m, AvailableFrom = DateOnly.FromDateTime(now), PosterType = PosterType.Owner
            });
            Assert.True(res.Succeeded);
            Assert.Equal(0, counter.ListingCalls);
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    }

    [Fact]
    public async Task UpdatePublishedListing_MatchingFailureDoesNotFailUpdate_AndLogsError()
    {
        using var db = CreateDb();
        var now = DateTime.UtcNow;
        var ownerId = Guid.NewGuid();
        db.Users.Add(new User { Id = ownerId, FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = now });

        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Test Listing Title",
            Description = "Test listing description for matching verification.",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 20000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 80m,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Approved,
            ExpiresAtUtc = now.AddDays(30),
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var tempRoot = Path.Combine(Path.GetTempPath(), $"ah-rematch-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            var logger = new RecordingLogger<ListingsService>();
            var svc = new ListingsService(db, new LocalPhotoStorage(new TestHostEnv(tempRoot)), new ThrowingMatchingService(), logger);
            var res = await svc.UpdateListingAsync(ownerId, listing.Id, new UpdateListingRequest
            {
                Title = "Test Listing Title", Description = "Updated listing description for matching verification.", Purpose = ListingPurpose.ForRent, PropertyTypeId = 2,
                NeighborhoodId = 1, PriceEtb = 15000m, PriceType = PriceType.PerMonth,
                Bedrooms = 3, Bathrooms = 1, AreaSqm = 80m, AvailableFrom = DateOnly.FromDateTime(now), PosterType = PosterType.Owner
            });
            Assert.True(res.Succeeded);
            Assert.Single(logger.Errors);
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    }
}
