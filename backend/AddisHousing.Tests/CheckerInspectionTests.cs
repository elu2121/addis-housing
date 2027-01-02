using AddisHousing.Application.DTOs.Checker;
using AddisHousing.Application.DTOs.Moderation;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Tests;

public class CheckerInspectionTests
{
    private sealed class FakePasswordHasher : IPasswordHasherService
    {
        public string HashPassword(User user, string password) => $"HASH:{password}";
        public bool VerifyPassword(User user, string hashedPassword, string providedPassword) => hashedPassword == $"HASH:{providedPassword}";
    }

    private static (AppDbContext Db, CheckerService Checker, AdminModerationService Admin, Guid AdminId, Guid OwnerId, Guid CheckerId, Guid ListingId) CreateSut()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var adminId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var checkerId = Guid.NewGuid();
        var listingId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        db.Users.AddRange(
            new User { Id = adminId, FullName = "Admin", Email = "admin@t.com", IsAdmin = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = ownerId, FullName = "Owner", Email = "owner@t.com", IsOwner = true, VerificationStatus = VerificationStatus.Verified, IsActive = true, CreatedAtUtc = now },
            new User { Id = checkerId, FullName = "Checker", Email = "checker@t.com", IsChecker = true, IsActive = true, CreatedAtUtc = now });

        db.Listings.Add(new Listing
        {
            Id = listingId,
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Pending Listing",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 20000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Pending,
            RegistryStatus = RegistryStatus.Match,
            Tier = ListingTier.Free,
            IsPaid = true,
            InspectionStatus = InspectionStatus.None,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });

        db.SaveChanges();
        return (db, new CheckerService(db, new FakePasswordHasher()), new AdminModerationService(db), adminId, ownerId, checkerId, listingId);
    }

    [Fact]
    public async Task Checker_CannotBeAssignedOrInspectOwnListing()
    {
        var (db, checker, _, adminId, ownerId, _, listingId) = CreateSut();
        var owner = await db.Users.FindAsync(ownerId);
        owner!.IsChecker = true;
        await db.SaveChangesAsync();

        var assign = await checker.AssignCheckerAsync(adminId, listingId, new AssignCheckerRequest { CheckerId = ownerId });
        Assert.False(assign.Succeeded);
        Assert.Equal(400, assign.StatusCode);

        var inspect = await checker.SubmitInspectionAsync(ownerId, listingId, new SubmitInspectionRequest
        {
            VisitDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Approve = true
        });
        Assert.False(inspect.Succeeded);
        Assert.Equal(403, inspect.StatusCode);
    }

    [Fact]
    public async Task AdminApproval_BlockedUntilPaidAndCheckerApproved()
    {
        var (db, checker, admin, adminId, _, checkerId, listingId) = CreateSut();

        // Neither paid nor inspected -> blocked
        var r1 = await admin.ModerateListingAsync(adminId, listingId, new ModerateListingRequest { Action = "Approve" });
        Assert.False(r1.Succeeded);
        Assert.Equal(400, r1.StatusCode);

        // Paid but not inspected -> blocked
        var listing = await db.Listings.FindAsync(listingId);
        listing!.IsPaid = true;
        await db.SaveChangesAsync();

        var r2 = await admin.ModerateListingAsync(adminId, listingId, new ModerateListingRequest { Action = "Approve" });
        Assert.False(r2.Succeeded);
        Assert.Equal(400, r2.StatusCode);

        // Assign and approve inspection -> Admin approval succeeds
        await checker.AssignCheckerAsync(adminId, listingId, new AssignCheckerRequest { CheckerId = checkerId });
        var insp = await checker.SubmitInspectionAsync(checkerId, listingId, new SubmitInspectionRequest
        {
            VisitDate = DateOnly.FromDateTime(DateTime.UtcNow),
            AvailabilityConfirmed = true,
            PriceConfirmed = true,
            RightToTransactConfirmed = true,
            Approve = true
        });
        Assert.True(insp.Succeeded);

        var r3 = await admin.ModerateListingAsync(adminId, listingId, new ModerateListingRequest { Action = "Approve" });
        Assert.True(r3.Succeeded);
    }

    [Fact]
    public async Task AdminRejection_Sets10DayResubmitDeadline()
    {
        var (db, _, admin, adminId, _, _, listingId) = CreateSut();
        var before = DateTime.UtcNow;

        var rej = await admin.ModerateListingAsync(adminId, listingId, new ModerateListingRequest { Action = "Reject", Reason = "Blurry photos" });
        Assert.True(rej.Succeeded);

        var listing = await db.Listings.FindAsync(listingId);
        Assert.Equal(ListingStatus.Rejected, listing!.Status);
        Assert.NotNull(listing.RejectedAtUtc);
        Assert.NotNull(listing.ResubmitDeadlineUtc);
        Assert.True(listing.ResubmitDeadlineUtc!.Value >= before.AddDays(9.9));
    }

    [Fact]
    public async Task Checker_CannotEditPrice_BlockedWith400()
    {
        var (db, checker, _, adminId, _, checkerId, listingId) = CreateSut();
        await checker.AssignCheckerAsync(adminId, listingId, new AssignCheckerRequest { CheckerId = checkerId });

        var result = await checker.SubmitInspectionAsync(checkerId, listingId, new SubmitInspectionRequest
        {
            VisitDate = DateOnly.FromDateTime(DateTime.UtcNow),
            AvailabilityConfirmed = true,
            PriceConfirmed = false,
            CorrectedPriceEtb = 15000,
            Approve = true
        });

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
        var listing = await db.Listings.FindAsync(listingId);
        Assert.NotEqual(15000, listing!.PriceEtb);
    }

    [Fact]
    public async Task Checker_CanCorrectArea_SavesOldNewNotifiesOwnerAndAudits()
    {
        var (db, checker, _, adminId, ownerId, checkerId, listingId) = CreateSut();
        var listing = await db.Listings.FindAsync(listingId);
        listing!.AreaSqm = 80;
        await db.SaveChangesAsync();

        await checker.AssignCheckerAsync(adminId, listingId, new AssignCheckerRequest { CheckerId = checkerId });

        var result = await checker.SubmitInspectionAsync(checkerId, listingId, new SubmitInspectionRequest
        {
            VisitDate = DateOnly.FromDateTime(DateTime.UtcNow),
            AvailabilityConfirmed = true,
            PriceConfirmed = true,
            RightToTransactConfirmed = true,
            CorrectedAreaSqm = 95,
            CorrectionReason = "Measured on site",
            Approve = true
        });

        Assert.True(result.Succeeded);
        Assert.Equal(95, (await db.Listings.FindAsync(listingId))!.AreaSqm);
        var insp = db.ListingInspections.First(x => x.ListingId == listingId);
        Assert.Equal(80, insp.OldAreaSqm);
        Assert.Equal(95, insp.NewAreaSqm);
        Assert.Equal("Measured on site", insp.CorrectionReason);
        Assert.Contains(db.AuditLogs, a => a.Action == "CheckerCorrectedArea");
        Assert.Contains(db.Notifications, n => n.UserId == ownerId && n.Type == "CheckerCorrectedListing");
    }

    [Fact]
    public async Task Checker_CannotApproveIfPriceNotConfirmed()
    {
        var (db, checker, _, adminId, _, checkerId, listingId) = CreateSut();
        await checker.AssignCheckerAsync(adminId, listingId, new AssignCheckerRequest { CheckerId = checkerId });

        var result = await checker.SubmitInspectionAsync(checkerId, listingId, new SubmitInspectionRequest
        {
            VisitDate = DateOnly.FromDateTime(DateTime.UtcNow),
            AvailabilityConfirmed = true,
            PriceConfirmed = false,
            RightToTransactConfirmed = true,
            Approve = true
        });

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task DeactivatedChecker_CannotBeAssigned()
    {
        var (db, checkerService, _, adminId, _, checkerId, listingId) = CreateSut();
        var checker = await db.Users.FindAsync(checkerId);
        checker!.IsActive = false;
        await db.SaveChangesAsync();

        var result = await checkerService.AssignCheckerAsync(adminId, listingId, new AssignCheckerRequest { CheckerId = checkerId });

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
    }

    [Theory]
    [InlineData(PosterType.Owner)]
    [InlineData(PosterType.Agent)]
    public async Task CheckerReject_SavesReasonDeadline_AndSendsOneNotification(PosterType posterType)
    {
        var (db, checkerService, _, adminId, _, checkerId, listingId) = CreateSut();
        var listing = (await db.Listings.FindAsync(listingId))!;
        listing.PosterType = posterType;
        listing.IsPaid = true;
        listing.RegistryStatus = RegistryStatus.Match;
        await db.SaveChangesAsync();

        var assign = await checkerService.AssignCheckerAsync(adminId, listingId, new AssignCheckerRequest { CheckerId = checkerId });
        Assert.True(assign.Succeeded);

        var reject = await checkerService.SubmitInspectionAsync(checkerId, listingId, new SubmitInspectionRequest
        {
            VisitDate = DateOnly.FromDateTime(DateTime.UtcNow),
            AvailabilityConfirmed = true,
            PriceConfirmed = true,
            RightToTransactConfirmed = true,
            Approve = false,
            RejectionReason = "Photos are blurry."
        });

        Assert.True(reject.Succeeded);
        var updated = (await db.Listings.FindAsync(listingId))!;
        Assert.Equal("Photos are blurry.", updated.RejectionReason);
        Assert.NotNull(updated.ResubmitDeadlineUtc);
        var notifs = await db.Notifications
            .Where(n => n.UserId == updated.OwnerId && n.Type == "InspectionRejected")
            .ToListAsync();
        Assert.Single(notifs);
        Assert.Equal($"/owner/listings/{listingId}/edit", notifs[0].LinkUrl);
        Assert.Contains("Photos are blurry.", notifs[0].ParametersJson);
    }

    [Fact]
    public async Task AfterCheckerReject_ResubmitResetsInspection_KeepsHistory_AndAllowsReassignWithoutPayment()
    {
        var (db, checkerService, _, adminId, ownerId, checkerId, listingId) = CreateSut();
        var listingsService = new ListingsService(db, new AddisHousing.Infrastructure.Storage.LocalPhotoStorage(new TestEnv()));

        var assign1 = await checkerService.AssignCheckerAsync(adminId, listingId, new AssignCheckerRequest { CheckerId = checkerId });
        Assert.True(assign1.Succeeded);

        var reject = await checkerService.SubmitInspectionAsync(checkerId, listingId, new SubmitInspectionRequest
        {
            VisitDate = DateOnly.FromDateTime(DateTime.UtcNow),
            AvailabilityConfirmed = true,
            PriceConfirmed = true,
            RightToTransactConfirmed = true,
            Approve = false,
            RejectionReason = "Blurry kitchen photo."
        });
        Assert.True(reject.Succeeded);

        var resubmit = await listingsService.ResubmitListingAsync(ownerId, listingId);
        Assert.True(resubmit.Succeeded);

        var after = (await db.Listings.FindAsync(listingId))!;
        Assert.Equal(InspectionStatus.None, after.InspectionStatus);
        Assert.Null(after.AssignedCheckerId);
        Assert.Null(after.RejectionReason);
        Assert.True(after.IsPaid);
        Assert.Single(await db.ListingInspections.Where(i => i.ListingId == listingId).ToListAsync());

        var assign2 = await checkerService.AssignCheckerAsync(adminId, listingId, new AssignCheckerRequest { CheckerId = checkerId });
        Assert.True(assign2.Succeeded);
    }

    private sealed class TestEnv : Microsoft.Extensions.Hosting.IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "AddisHousing.Tests";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
