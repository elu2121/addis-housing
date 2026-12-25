using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Tests;

public class SimulatedRegistryTests
{
    private static async Task<(AppDbContext Db, SimulatedRegistryService Service, Listing Listing)> CreateSutAsync(
        bool isPaid = true,
        bool isTrustedOrg = false,
        string? fullName = "Abebe Bikila",
        string? fakeId = "FAKE-1000-0001",
        string? houseNumber = "H-101")
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        var now = DateTime.UtcNow;

        var owner = new User
        {
            Id = Guid.NewGuid(),
            FullName = fullName ?? "Owner",
            IsOwner = true,
            IsTrustedOrganization = isTrustedOrg,
            IsActive = true,
            CreatedAtUtc = now
        };
        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = owner.Id,
            Owner = owner,
            Title = "Registry Test House",
            Description = "Desc",
            PropertyTypeId = 1,
            NeighborhoodId = 1,
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 20000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 80m,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Pending,
            Tier = ListingTier.Free,
            IsPaid = isPaid,
            OwnerFullName = fullName,
            OwnerNationalIdPending = fakeId,
            HouseNumber = houseNumber,
            OwnerConsentAccepted = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.Users.Add(owner);
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        return (db, new SimulatedRegistryService(db), listing);
    }

    [Fact]
    public async Task Match_ClearsFullIdAndStoresLast4()
    {
        var (db, svc, listing) = await CreateSutAsync();
        var result = await svc.CheckListingAsync(listing.Id);

        Assert.True(result.Succeeded);
        Assert.Equal("Match", result.Data!.Status);
        Assert.Equal("0001", result.Data.NationalIdLast4);
        Assert.Equal(SimulatedRegistryService.SimulationBanner, result.Data.Banner);

        var reloaded = await db.Listings.FindAsync(listing.Id);
        Assert.Null(reloaded!.OwnerNationalIdPending);
        Assert.Equal("0001", reloaded.OwnerNationalIdLast4);
    }

    [Fact]
    public async Task Mismatch_And_NotFound_ReturnListingToOwnerWithoutClearingIsPaid()
    {
        var (db1, svc1, mismatchListing) = await CreateSutAsync(houseNumber: "WRONG-999");
        var r1 = await svc1.CheckListingAsync(mismatchListing.Id);
        Assert.Equal("Mismatch", r1.Data!.Status);
        var saved1 = await db1.Listings.FindAsync(mismatchListing.Id);
        Assert.Equal(ListingStatus.Rejected, saved1!.Status);
        Assert.True(saved1.IsPaid);

        var (db2, svc2, notFoundListing) = await CreateSutAsync(fakeId: "FAKE-9999-9999");
        var r2 = await svc2.CheckListingAsync(notFoundListing.Id);
        Assert.Equal("NotFound", r2.Data!.Status);
        var saved2 = await db2.Listings.FindAsync(notFoundListing.Id);
        Assert.Equal(ListingStatus.Rejected, saved2!.Status);
        Assert.True(saved2.IsPaid);
    }

    [Fact]
    public async Task Unpaid_Rejected_And_TrustedOrg_Skipped()
    {
        var (_, svcUnpaid, unpaidListing) = await CreateSutAsync(isPaid: false);
        var rUnpaid = await svcUnpaid.CheckListingAsync(unpaidListing.Id);
        Assert.False(rUnpaid.Succeeded);
        Assert.Equal(400, rUnpaid.StatusCode);

        var (_, svcTrusted, trustedListing) = await CreateSutAsync(isTrustedOrg: true);
        var rTrusted = await svcTrusted.CheckListingAsync(trustedListing.Id);
        Assert.True(rTrusted.Succeeded);
        Assert.Equal("SkippedTrustedOrg", rTrusted.Data!.Status);
    }

    [Fact]
    public async Task CheckerAssignment_BlockedWithoutMatch_AllowedForMatchAndTrustedOrg()
    {
        var (db, svc, listing) = await CreateSutAsync(isPaid: true, isTrustedOrg: false);
        var checker = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Checker",
            IsChecker = true,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        var adminId = Guid.NewGuid();
        db.Users.Add(checker);
        await db.SaveChangesAsync();

        var checkerService = new CheckerService(db, null!);

        // Blocked when RegistryStatus is None
        var rNone = await checkerService.AssignCheckerAsync(adminId, listing.Id, new AddisHousing.Application.DTOs.Checker.AssignCheckerRequest { CheckerId = checker.Id });
        Assert.False(rNone.Succeeded);
        Assert.Equal(400, rNone.StatusCode);

        // Allowed after Registry Match
        Assert.True((await svc.CheckListingAsync(listing.Id)).Succeeded);
        var rMatch = await checkerService.AssignCheckerAsync(adminId, listing.Id, new AddisHousing.Application.DTOs.Checker.AssignCheckerRequest { CheckerId = checker.Id });
        Assert.True(rMatch.Succeeded);

        // Allowed for Trusted Organization even without Match
        var (db2, _, trustedListing) = await CreateSutAsync(isPaid: true, isTrustedOrg: true);
        db2.Users.Add(checker);
        await db2.SaveChangesAsync();
        var checkerService2 = new CheckerService(db2, null!);
        var rTrusted = await checkerService2.AssignCheckerAsync(adminId, trustedListing.Id, new AddisHousing.Application.DTOs.Checker.AssignCheckerRequest { CheckerId = checker.Id });
        Assert.True(rTrusted.Succeeded);
    }
}
