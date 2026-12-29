using System.Security.Claims;
using AddisHousing.Api.Controllers;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Tests;

public class AgreementTests
{
    private static ControllerContext AsUser(Guid userId) => new()
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", userId.ToString())], "Test"))
        }
    };

    [Fact]
    public async Task RentAgreement_EnforcesAccessDurationAdvanceAndNoSale()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new AppDbContext(options);
        var now = DateTime.UtcNow;

        var owner = new User { Id = Guid.NewGuid(), FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = now };
        var shortlisted = new User { Id = Guid.NewGuid(), FullName = "Seeker", IsSeeker = true, IsActive = true, CreatedAtUtc = now };
        var outsider = new User { Id = Guid.NewGuid(), FullName = "Outsider", IsSeeker = true, IsActive = true, CreatedAtUtc = now };
        db.Users.AddRange(owner, shortlisted, outsider);

        var rentListing = new Listing { Id = Guid.NewGuid(), OwnerId = owner.Id, Title = "Rent", Description = "D", PropertyTypeId = 1, NeighborhoodId = 1, Purpose = ListingPurpose.ForRent, PriceEtb = 20000m, PriceType = PriceType.PerMonth, Bedrooms = 2, Bathrooms = 1, AreaSqm = 80m, AvailableFrom = DateOnly.FromDateTime(now), PosterType = PosterType.Owner, Status = ListingStatus.Approved, Tier = ListingTier.Free, CreatedAtUtc = now, UpdatedAtUtc = now };
        var saleListing = new Listing { Id = Guid.NewGuid(), OwnerId = owner.Id, Title = "Sale", Description = "D", PropertyTypeId = 1, NeighborhoodId = 1, Purpose = ListingPurpose.ForSale, PriceEtb = 5000000m, PriceType = PriceType.TotalForSale, Bedrooms = 3, Bathrooms = 2, AreaSqm = 150m, AvailableFrom = DateOnly.FromDateTime(now), PosterType = PosterType.Owner, Status = ListingStatus.Approved, Tier = ListingTier.Free, CreatedAtUtc = now, UpdatedAtUtc = now };
        db.Listings.AddRange(rentListing, saleListing);
        db.Inquiries.Add(new Inquiry { Id = Guid.NewGuid(), ListingId = rentListing.Id, SeekerId = shortlisted.Id, IntendedMoveInDate = DateOnly.FromDateTime(now), OccupantsCount = 2, IntendedDuration = "24 months", Status = InquiryStatus.Shortlisted, CreatedAtUtc = now, UpdatedAtUtc = now });
        await db.SaveChangesAsync();

        var controller = new AgreementsController { ControllerContext = AsUser(owner.Id) };
        var baseReq = new RentAgreementRequest
        {
            ListingId = saleListing.Id,
            OwnerName = "Owner",
            OwnerAddress = "Bole",
            TenantName = "Seeker",
            TenantAddress = "CMC",
            HouseAddress = "Bole Medhanialem",
            HouseCondition = "Good",
            MonthlyRentEtb = 20000m,
            StartDate = DateOnly.FromDateTime(now),
            DurationMonths = 24,
            AdvancePaymentEtb = 40000m
        };

        // Sale listing blocked
        Assert.Equal(400, ((ObjectResult)await controller.GenerateRent(db, baseReq, CancellationToken.None)).StatusCode);

        // Outsider blocked with 403
        baseReq.ListingId = rentListing.Id;
        controller.ControllerContext = AsUser(outsider.Id);
        Assert.Equal(403, ((ObjectResult)await controller.GenerateRent(db, baseReq, CancellationToken.None)).StatusCode);

        // Duration < 24 months rejected
        controller.ControllerContext = AsUser(shortlisted.Id);
        baseReq.DurationMonths = 12;
        Assert.Equal(400, ((ObjectResult)await controller.GenerateRent(db, baseReq, CancellationToken.None)).StatusCode);

        // Advance > 2 months rejected
        baseReq.DurationMonths = 24;
        baseReq.AdvancePaymentEtb = 40001m;
        Assert.Equal(400, ((ObjectResult)await controller.GenerateRent(db, baseReq, CancellationToken.None)).StatusCode);

        // Valid request succeeds with disclaimer & woreda clause
        baseReq.AdvancePaymentEtb = 40000m;
        var ok = Assert.IsType<OkObjectResult>(await controller.GenerateRent(db, baseReq, CancellationToken.None));
        Assert.Equal(AgreementsController.DisclaimerEn, ok.Value!.GetType().GetProperty("disclaimerEn")!.GetValue(ok.Value));
    }

    [Fact]
    public async Task ShortTermAgreement_RequiresAcceptedStayAndProperAccess()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new AppDbContext(options);
        var now = DateTime.UtcNow;

        var owner = new User { Id = Guid.NewGuid(), FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = now };
        var guest = new User { Id = Guid.NewGuid(), FullName = "Guest", IsSeeker = true, IsActive = true, CreatedAtUtc = now };
        var outsider = new User { Id = Guid.NewGuid(), FullName = "Other", IsSeeker = true, IsActive = true, CreatedAtUtc = now };
        db.Users.AddRange(owner, guest, outsider);

        var listing = new Listing { Id = Guid.NewGuid(), OwnerId = owner.Id, Title = "Short", Description = "D", PropertyTypeId = 1, NeighborhoodId = 1, Purpose = ListingPurpose.ForRent, PriceEtb = 2000m, PriceType = PriceType.PerDay, Bedrooms = 1, Bathrooms = 1, AreaSqm = 50m, AvailableFrom = DateOnly.FromDateTime(now), PosterType = PosterType.Owner, Status = ListingStatus.Approved, Tier = ListingTier.Free, CreatedAtUtc = now, UpdatedAtUtc = now };
        var stay = new StayRequest { Id = Guid.NewGuid(), ListingId = listing.Id, SeekerId = guest.Id, CheckIn = DateOnly.FromDateTime(now), CheckOut = DateOnly.FromDateTime(now).AddDays(3), People = 2, Status = StayRequestStatus.Pending, CreatedAtUtc = now, UpdatedAtUtc = now };
        db.Listings.Add(listing);
        db.StayRequests.Add(stay);
        await db.SaveChangesAsync();

        var controller = new AgreementsController { ControllerContext = AsUser(guest.Id) };
        var req = new ShortTermAgreementRequest { StayRequestId = stay.Id, OwnerName = "Owner", GuestName = "Guest", HouseAddress = "Kazanchis", PricePerUnitEtb = 2000m, PriceUnit = "PerDay" };

        // Pending stay -> 400
        Assert.Equal(400, ((ObjectResult)await controller.GenerateShortTerm(db, req, CancellationToken.None)).StatusCode);

        stay.Status = StayRequestStatus.Accepted;
        await db.SaveChangesAsync();

        // Outsider -> 403
        controller.ControllerContext = AsUser(outsider.Id);
        Assert.Equal(403, ((ObjectResult)await controller.GenerateShortTerm(db, req, CancellationToken.None)).StatusCode);

        // Guest -> OK, total = 3 * 2000 = 6000
        controller.ControllerContext = AsUser(guest.Id);
        var ok = Assert.IsType<OkObjectResult>(await controller.GenerateShortTerm(db, req, CancellationToken.None));
        Assert.Equal(6000m, ok.Value!.GetType().GetProperty("totalEtb")!.GetValue(ok.Value));
    }
}
