using AddisHousing.Application.DTOs.Checker;
using AddisHousing.Application.DTOs.Listings;
using AddisHousing.Application.DTOs.Moderation;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using AddisHousing.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace AddisHousing.Tests;

public class AgentPostingTests
{
    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"AddisHousing_AgentTests_{Guid.NewGuid()}")
            .Options;
        return new AppDbContext(options);
    }

    private sealed class StubHasher : IPasswordHasherService
    {
        public string HashPassword(User user, string password) => "hash";
        public bool VerifyPassword(User user, string passwordHash, string password) => true;
    }

    private sealed class StubChapa : IChapaPaymentService
    {
        public Task<ChapaInitResult> InitializeAsync(string txRef, decimal amountEtb, string currency, string email, string firstName, string? returnUrl, CancellationToken cancellationToken = default)
            => Task.FromResult(new ChapaInitResult(true, "http://fake", null));

        public Task<ChapaVerifyResult> VerifyAsync(string txRef, CancellationToken cancellationToken = default)
            => Task.FromResult(new ChapaVerifyResult(true, true, txRef, 100m, "ETB", null));
    }

    private static (User Owner, User Checker, Listing Listing) SeedBase(
        AppDbContext db,
        PosterType posterType = PosterType.Agent,
        bool isPaid = true,
        RegistryStatus registryStatus = RegistryStatus.Match,
        string houseNumber = "H-101",
        decimal priceEtb = 25000m)
    {
        var owner = new User { Id = Guid.NewGuid(), FullName = "Agent User", Email = "agent@test.local", IsOwner = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        var checker = new User { Id = Guid.NewGuid(), FullName = "Checker User", Email = "checker@test.local", IsChecker = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = owner.Id,
            Owner = owner,
            Title = "Agent House",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PriceType = PriceType.PerMonth,
            PriceEtb = priceEtb,
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 80,
            PropertyTypeId = 1,
            NeighborhoodId = 1,
            PosterType = posterType,
            HouseNumber = houseNumber,
            IsPaid = isPaid,
            RegistryStatus = registryStatus,
            Status = ListingStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        db.Users.AddRange(owner, checker);
        db.Listings.Add(listing);
        db.SaveChanges();
        return (owner, checker, listing);
    }

    [Fact]
    public async Task AgentRegistry_MatchingHouseNumber_ReturnsMatch()
    {
        using var db = CreateDb();
        var (_, _, listing) = SeedBase(db, PosterType.Agent, isPaid: true, registryStatus: RegistryStatus.None, houseNumber: "H-101");
        var svc = new SimulatedRegistryService(db);

        var res = await svc.CheckListingAsync(listing.Id);

        Assert.True(res.Succeeded);
        Assert.Equal("Match", res.Data!.Status);
    }

    [Fact]
    public async Task AgentRegistry_UnknownHouseNumber_ReturnsNotFound()
    {
        using var db = CreateDb();
        var (_, _, listing) = SeedBase(db, PosterType.Agent, isPaid: true, registryStatus: RegistryStatus.None, houseNumber: "H-999");
        var svc = new SimulatedRegistryService(db);

        var res = await svc.CheckListingAsync(listing.Id);

        Assert.True(res.Succeeded);
        Assert.Equal("NotFound", res.Data!.Status);
    }

    [Fact]
    public async Task AgentSurcharge_AddedToSubtotal_NotDoubled_AndDiscountApplies()
    {
        using var db = CreateDb();
        var (owner, _, listing) = SeedBase(db, PosterType.Agent, isPaid: false, priceEtb: 60000m); // above 50k rent threshold -> base doubled (600)
        // Seed 1 prior paid distinct listing so owner gets 20% discount
        var otherId = Guid.NewGuid();
        db.ListingPayments.Add(new ListingPayment
        {
            Id = Guid.NewGuid(),
            ListingId = otherId,
            OwnerId = owner.Id,
            AmountEtb = 300m,
            Status = PaymentStatus.Paid,
            IsRenewal = false,
            TxRef = "tx-prior-1",
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var config = new ConfigurationBuilder().Build();
        var paymentSvc = new PaymentService(db, new StubChapa(), config);

        var quote = await paymentSvc.GetFeeQuoteAsync(owner.Id, listing.Id, 15, "Free", false);

        Assert.True(quote.Succeeded);
        Assert.True(quote.Data!.IsBaseFeeDoubled);
        Assert.Equal(600m, quote.Data.BaseAmountEtb);
        Assert.Equal(100m, quote.Data.AgentSurchargeAmountEtb); // not doubled
        Assert.Equal(20, quote.Data.DiscountPercent);
        Assert.Equal(560m, quote.Data.FinalAmountEtb); // (600 + 100) * 0.80 = 560
    }

    [Fact]
    public async Task AssignChecker_UnpaidListing_ReturnsPaymentRequired()
    {
        using var db = CreateDb();
        var (_, checker, listing) = SeedBase(db, PosterType.Owner, isPaid: false, registryStatus: RegistryStatus.Match);
        var svc = new CheckerService(db, new StubHasher());

        var res = await svc.AssignCheckerAsync(Guid.NewGuid(), listing.Id, new AssignCheckerRequest { CheckerId = checker.Id });

        Assert.False(res.Succeeded);
        Assert.Equal(400, res.StatusCode);
    }

    [Fact]
    public async Task AssignChecker_DuplicateAssignment_ReturnsConflict()
    {
        using var db = CreateDb();
        var (_, checker, listing) = SeedBase(db, PosterType.Owner, isPaid: true, registryStatus: RegistryStatus.Match);
        var svc = new CheckerService(db, new StubHasher());

        var first = await svc.AssignCheckerAsync(Guid.NewGuid(), listing.Id, new AssignCheckerRequest { CheckerId = checker.Id });
        Assert.True(first.Succeeded);

        var second = await svc.AssignCheckerAsync(Guid.NewGuid(), listing.Id, new AssignCheckerRequest { CheckerId = checker.Id });
        Assert.False(second.Succeeded);
        Assert.Equal(409, second.StatusCode);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    public async Task CheckerApproval_AgentListing_RequiresBothConfirmations(bool entered, bool photos, bool expectedSuccess)
    {
        using var db = CreateDb();
        var (_, checker, listing) = SeedBase(db, PosterType.Agent, isPaid: true, registryStatus: RegistryStatus.Match);
        listing.AssignedCheckerId = checker.Id;
        db.ListingInspections.Add(new ListingInspection
        {
            Id = Guid.NewGuid(),
            ListingId = listing.Id,
            CheckerId = checker.Id,
            VisitDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = InspectionStatus.Assigned,
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var svc = new CheckerService(db, new StubHasher());
        var res = await svc.SubmitInspectionAsync(checker.Id, listing.Id, new SubmitInspectionRequest
        {
            VisitDate = DateOnly.FromDateTime(DateTime.UtcNow),
            AvailabilityConfirmed = true,
            PriceConfirmed = true,
            RightToTransactConfirmed = true,
            EnteredHouseConfirmed = entered,
            PhotosMatchConfirmed = photos,
            Approve = true
        });

        Assert.Equal(expectedSuccess, res.Succeeded);
    }

    [Fact]
    public async Task TrustedOrg_AgentListing_CannotBePublishedWithoutCheckerApproval()
    {
        using var db = CreateDb();
        var (owner, _, listing) = SeedBase(db, PosterType.Agent, isPaid: true, registryStatus: RegistryStatus.SkippedTrustedOrg);
        owner.IsTrustedOrganization = true;
        listing.InspectionStatus = InspectionStatus.PendingAssignment;
        await db.SaveChangesAsync();

        var adminSvc = new AdminModerationService(db);
        var res = await adminSvc.ModerateListingAsync(Guid.NewGuid(), listing.Id, new ModerateListingRequest
        {
            Action = "Approve"
        });

        Assert.False(res.Succeeded);
        Assert.Equal(400, res.StatusCode);
    }

    [Fact]
    public async Task CreateListingAsync_AgentListing_RequiresHouseNumberAndPermission()
    {
        using var db = CreateDb();
        var owner = new User { Id = Guid.NewGuid(), FullName = "Agent", Email = "a@test.local", IsOwner = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        db.Users.Add(owner);
        db.PropertyTypes.Add(new PropertyType { Id = 1, NameEn = "Apartment", NameAm = "አፓርታማ" });
        db.Neighborhoods.Add(new Neighborhood { Id = 1, NameEn = "Bole", NameAm = "ቦሌ" });
        await db.SaveChangesAsync();

        var storage = new LocalPhotoStorage(new FakeHostEnvironment());
        var svc = new ListingsService(db, storage);
        using var s = new MemoryStream([1, 2, 3]);
        var photo = new PhotoUploadFile("a.jpg", "image/jpeg", 3, s);

        var missingHouse = await svc.CreateListingAsync(owner.Id, new CreateListingRequest
        {
            Title = "Agent Test",
            Description = "Desc",
            Purpose = ListingPurpose.ForRent,
            PropertyTypeId = 1,
            NeighborhoodId = 1,
            PriceEtb = 25000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 1,
            Bathrooms = 1,
            AreaSqm = 60,
            AvailableFrom = DateOnly.FromDateTime(DateTime.UtcNow),
            PosterType = PosterType.Agent,
            HouseNumber = "",
            OwnerConsentAccepted = true
        }, [photo]);

        Assert.False(missingHouse.Succeeded);
    }

    [Fact]
    public async Task AgentRegistry_NotFound_CreatesOwnerNotification()
    {
        using var db = CreateDb();
        var (owner, _, listing) = SeedBase(db, PosterType.Agent, isPaid: true, registryStatus: RegistryStatus.None, houseNumber: "H-999");
        var svc = new SimulatedRegistryService(db);

        var res = await svc.CheckListingAsync(listing.Id);

        Assert.True(res.Succeeded);
        Assert.Equal("NotFound", res.Data!.Status);
        Assert.True(await db.Notifications.AnyAsync(n => n.UserId == owner.Id && n.Type == "RegistryCheckFailed"));
        Assert.True(await db.AuditLogs.AnyAsync(a => a.TargetId == listing.Id.ToString() && a.Action == "RegistryRejected"));
    }

    [Fact]
    public async Task AdminDashboard_ReturnsRealWorkflowCounts()
    {
        using var db = CreateDb();
        var (_, _, l1) = SeedBase(db, PosterType.Owner, isPaid: true, registryStatus: RegistryStatus.None);
        var (_, _, l2) = SeedBase(db, PosterType.Owner, isPaid: true, registryStatus: RegistryStatus.Match);
        l2.AssignedCheckerId = null;
        var (_, _, l3) = SeedBase(db, PosterType.Owner, isPaid: true, registryStatus: RegistryStatus.Match);
        l3.InspectionStatus = InspectionStatus.Approved;
        await db.SaveChangesAsync();

        var adminSvc = new AdminModerationService(db);
        var res = await adminSvc.GetDashboardAsync();

        Assert.True(res.Succeeded);
        Assert.Equal(1, res.Data!.PendingRegistryChecksCount);
        Assert.Equal(2, res.Data.WaitingForCheckerAssignmentCount);
        Assert.Equal(1, res.Data.InspectionsAwaitingApprovalCount);
    }

    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "AddisHousing.Tests";
        public string ContentRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "AddisHousingAgentTests", Guid.NewGuid().ToString("N"));
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
