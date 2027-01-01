using AddisHousing.Application.DTOs.Listings;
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

namespace AddisHousing.Tests;

public class ModerationTests
{
    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "AddisHousing.Tests";
        public string ContentRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "AddisHousingModTests", Guid.NewGuid().ToString("N"));
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static (AppDbContext Db, ListingsService Listings, VerificationService Verification, AdminModerationService Admin) CreateSut()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var storage = new LocalPhotoStorage(new FakeHostEnvironment());
        return (db, new ListingsService(db, storage), new VerificationService(db, storage), new AdminModerationService(db));
    }

    private static CreateListingRequest SampleListingRequest(PosterType posterType = PosterType.Owner) => new()
    {
        Title = "Test Listing",
        Description = "Nice property",
        Purpose = ListingPurpose.ForRent,
        PropertyTypeId = 2,
        NeighborhoodId = 1,
        PriceEtb = 20000,
        PriceType = PriceType.PerMonth,
        Bedrooms = 2,
        AvailableFrom = DateOnly.FromDateTime(DateTime.UtcNow),
        PosterType = posterType,
        HouseNumber = "H-101",
        OwnerConsentAccepted = true
    };

    [Fact]
    public async Task AllUsers_Exceeding20ActiveListings_IsRejected()
    {
        var (db, listings, _, _) = CreateSut();
        var ownerId = Guid.NewGuid();
        db.Users.Add(new User
        {
            Id = ownerId,
            FullName = "Owner",
            IsOwner = true,
            VerificationStatus = VerificationStatus.None,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        for (var i = 0; i < 20; i++)
        {
            await using var s = new MemoryStream(new byte[] { 1, 2, 3 });
            var ok = await listings.CreateListingAsync(ownerId, SampleListingRequest(), [new PhotoUploadFile("a.jpg", "image/jpeg", s.Length, s)]);
            Assert.True(ok.Succeeded);
        }

        await using var s21 = new MemoryStream(new byte[] { 1, 2, 3 });
        var twentyFirst = await listings.CreateListingAsync(ownerId, SampleListingRequest(), [new PhotoUploadFile("a.jpg", "image/jpeg", s21.Length, s21)]);
        Assert.False(twentyFirst.Succeeded);
        Assert.Equal(400, twentyFirst.StatusCode);
    }

    [Fact]
    public async Task AgentListingApproval_DoesNotRequireVerification_RequiresPaidAndChecker()
    {
        var (db, listings, _, admin) = CreateSut();
        var agentId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        db.Users.AddRange(
            new User { Id = agentId, FullName = "Agent", IsOwner = true, VerificationStatus = VerificationStatus.None, IsActive = true, CreatedAtUtc = DateTime.UtcNow },
            new User { Id = adminId, FullName = "Admin", IsAdmin = true, VerificationStatus = VerificationStatus.None, IsActive = true, CreatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        await using var s = new MemoryStream(new byte[] { 1, 2, 3 });
        var created = await listings.CreateListingAsync(agentId, SampleListingRequest(PosterType.Agent), [new PhotoUploadFile("a.jpg", "image/jpeg", s.Length, s)]);
        Assert.True(created.Succeeded);

        var listing = (await db.Listings.FindAsync(created.Data!.Id))!;
        listing.IsPaid = true;
        listing.InspectionStatus = InspectionStatus.Approved;
        await db.SaveChangesAsync();

        var approved = await admin.ModerateListingAsync(adminId, created.Data!.Id, new ModerateListingRequest { Action = "Approve" });
        Assert.True(approved.Succeeded);
    }

    [Fact]
    public async Task ThreeDistinctReports_AutoSuspendsApprovedListing()
    {
        var (db, listings, _, _) = CreateSut();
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
            Title = "Approved",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 20000,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Approved,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
        await db.SaveChangesAsync();

        for (var i = 0; i < 3; i++)
        {
            var r = await listings.ReportListingAsync(Guid.NewGuid(), listingId, new ReportListingRequest { Reason = ReportReason.SuspiciousPrice, Note = "Suspicious pricing compared to area." });
            Assert.True(r.Succeeded);
        }

        var updated = await db.Listings.FindAsync(listingId);
        Assert.Equal(ListingStatus.Suspended, updated!.Status);
    }

    [Fact]
    public async Task VerificationPhotoAccess_Returns403ForNonOwnerNonAdmin_AndAuditLogsOwnerAccess()
    {
        var (db, _, verification, _) = CreateSut();
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        db.Users.Add(new User { Id = ownerId, FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        await using var s = new MemoryStream(new byte[] { 1, 2, 3 });
        var sub = await verification.SubmitAsync(
            ownerId,
            new SubmitVerificationRequest { DocumentType = VerificationDocumentType.NationalId },
            new PhotoUploadFile("id.jpg", "image/jpeg", s.Length, s),
            null);
        Assert.True(sub.Succeeded);

        var forbidden = await verification.GetDocumentPhotoAsync(sub.Data!.SubmissionId!.Value, "front", otherUserId, isAdmin: false);
        Assert.False(forbidden.Succeeded);
        Assert.Equal(403, forbidden.StatusCode);

        var allowed = await verification.GetDocumentPhotoAsync(sub.Data.SubmissionId.Value, "front", ownerId, isAdmin: false);
        Assert.True(allowed.Succeeded);
        await allowed.Data.Stream.DisposeAsync();
        Assert.Single(db.AuditLogs);
    }

    [Fact]
    public async Task Admin_AssignTierAndModerate_AuditLogsActions()
    {
        var (db, listings, _, admin) = CreateSut();
        var ownerId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        db.Users.AddRange(
            new User { Id = ownerId, FullName = "Owner", IsOwner = true, VerificationStatus = VerificationStatus.Verified, IsActive = true, CreatedAtUtc = DateTime.UtcNow },
            new User { Id = adminId, FullName = "Admin", IsAdmin = true, VerificationStatus = VerificationStatus.Verified, IsActive = true, CreatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        await using var s = new MemoryStream(new byte[] { 1, 2, 3 });
        var created = await listings.CreateListingAsync(ownerId, SampleListingRequest(), [new PhotoUploadFile("a.jpg", "image/jpeg", s.Length, s)]);
        Assert.True(created.Succeeded);

        var createdEntity = await db.Listings.FindAsync(created.Data!.Id);
        createdEntity!.IsPaid = true;
        createdEntity.InspectionStatus = InspectionStatus.Approved;
        await db.SaveChangesAsync();

        var approved = await admin.ModerateListingAsync(adminId, created.Data!.Id, new ModerateListingRequest { Action = "Approve" });
        Assert.True(approved.Succeeded);

        var tiered = await admin.AssignListingTierAsync(adminId, created.Data.Id, new AssignTierRequest { Tier = ListingTier.Premium });
        Assert.True(tiered.Succeeded);

        var listing = await db.Listings.FindAsync(created.Data.Id);
        Assert.Equal(ListingStatus.Approved, listing!.Status);
        Assert.Equal(ListingTier.Premium, listing.Tier);
        Assert.Equal(2, db.AuditLogs.Count());
    }

    [Fact]
    public async Task CleanupExpiredVerificationPhotos_DeletesOnlyOlderThan30Days()
    {
        var (db, _, verification, admin) = CreateSut();
        var storage = new LocalPhotoStorage(new FakeHostEnvironment());
        var user1 = Guid.NewGuid();
        var user2 = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        db.Users.AddRange(
            new User { Id = user1, FullName = "U1", IsOwner = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = user2, FullName = "U2", IsOwner = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = adminId, FullName = "Admin", IsAdmin = true, IsActive = true, CreatedAtUtc = now });
        await db.SaveChangesAsync();

        await using var s1 = new MemoryStream(new byte[] { 1, 2, 3 });
        var subOld = await verification.SubmitAsync(user1, new SubmitVerificationRequest { DocumentType = VerificationDocumentType.NationalId }, new PhotoUploadFile("old.jpg", "image/jpeg", s1.Length, s1), null);
        await admin.ReviewVerificationAsync(adminId, subOld.Data!.SubmissionId!.Value, new ReviewVerificationRequest { Approve = true });
        var oldEntity = await db.VerificationSubmissions.FindAsync(subOld.Data.SubmissionId.Value);
        oldEntity!.ReviewedAtUtc = now.AddDays(-31);

        await using var s2 = new MemoryStream(new byte[] { 1, 2, 3 });
        var subRecent = await verification.SubmitAsync(user2, new SubmitVerificationRequest { DocumentType = VerificationDocumentType.NationalId }, new PhotoUploadFile("new.jpg", "image/jpeg", s2.Length, s2), null);
        await admin.ReviewVerificationAsync(adminId, subRecent.Data!.SubmissionId!.Value, new ReviewVerificationRequest { Approve = true });
        var recentEntity = await db.VerificationSubmissions.FindAsync(subRecent.Data.SubmissionId.Value);
        recentEntity!.ReviewedAtUtc = now.AddDays(-10);

        await db.SaveChangesAsync();

        var cleaned = await VerificationPhotoCleanupService.CleanupAsync(db, storage, now);
        Assert.Equal(1, cleaned);

        Assert.NotNull((await db.VerificationSubmissions.FindAsync(subOld.Data.SubmissionId.Value))!.PhotosDeletedAtUtc);
        Assert.Null((await db.VerificationSubmissions.FindAsync(subRecent.Data.SubmissionId.Value))!.PhotosDeletedAtUtc);
    }
}
