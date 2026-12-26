using System.Security.Claims;
using AddisHousing.Api.Controllers;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Tests;

public class TrustedOrganizationTests
{
    private static ControllerContext AsUser(Guid userId) => new()
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", userId.ToString())], "Test"))
        }
    };

    [Fact]
    public async Task ApplyApproveAndGroupMatches_EnforcesTrustedOrgAndCapacity()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new AppDbContext(options);

        var orgUser = new User { Id = Guid.NewGuid(), FullName = "Uni Rep", IsOwner = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        var admin = new User { Id = Guid.NewGuid(), FullName = "Admin", IsAdmin = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        db.Users.AddRange(orgUser, admin);

        var now = DateTime.UtcNow;
        db.Listings.AddRange(
            new Listing { Id = Guid.NewGuid(), OwnerId = admin.Id, Title = "Big Dorm", Description = "D", PropertyTypeId = 1, NeighborhoodId = 1, Purpose = ListingPurpose.ForRent, PriceEtb = 400m, PriceType = PriceType.PerDay, IsDorm = true, DormTotalBeds = 20, DormPricePerBed = 350m, Bedrooms = 1, Bathrooms = 2, AreaSqm = 200m, AvailableFrom = DateOnly.FromDateTime(now), PosterType = PosterType.Owner, Status = ListingStatus.Approved, Tier = ListingTier.Free, CreatedAtUtc = now, UpdatedAtUtc = now },
            new Listing { Id = Guid.NewGuid(), OwnerId = admin.Id, Title = "Small Dorm", Description = "D", PropertyTypeId = 1, NeighborhoodId = 1, Purpose = ListingPurpose.ForRent, PriceEtb = 400m, PriceType = PriceType.PerDay, IsDorm = true, DormTotalBeds = 5, DormPricePerBed = 350m, Bedrooms = 1, Bathrooms = 1, AreaSqm = 60m, AvailableFrom = DateOnly.FromDateTime(now), PosterType = PosterType.Owner, Status = ListingStatus.Approved, Tier = ListingTier.Free, CreatedAtUtc = now, UpdatedAtUtc = now });
        await db.SaveChangesAsync();

        var controller = new TrustedOrganizationsController { ControllerContext = AsUser(orgUser.Id) };

        // Before approval -> 403
        var denied = await controller.GroupMatches(db, people: 10);
        Assert.IsType<ObjectResult>(denied);
        Assert.Equal(403, ((ObjectResult)denied).StatusCode);

        // Apply
        var applyRes = await controller.Apply(db, new ApplyTrustedOrgRequest { Name = "AAU", Type = "University", ContactPerson = "Dr. X" }, CancellationToken.None);
        Assert.IsType<OkObjectResult>(applyRes);

        // Admin approve
        controller.ControllerContext = AsUser(admin.Id);
        var approveRes = await controller.Approve(db, orgUser.Id, new TrustedOrgDecisionRequest { Reason = "Verified" }, CancellationToken.None);
        Assert.IsType<OkObjectResult>(approveRes);

        // After approval -> receives only Big Dorm (20 beds >= 10, price 350 <= 500)
        controller.ControllerContext = AsUser(orgUser.Id);
        var matchesRes = await controller.GroupMatches(db, people: 10, budgetPerPerson: 500m);
        var ok = Assert.IsType<OkObjectResult>(matchesRes);
        var items = Assert.IsAssignableFrom<IEnumerable<object>>(ok.Value).ToList();
        Assert.Single(items);
        Assert.Equal("Big Dorm", items[0].GetType().GetProperty("Title")?.GetValue(items[0])?.ToString());
    }

    [Fact]
    public async Task RejectedOrg_ShowsReason_CanReapply_AndApprovedOwnerOrg_CanSendStayRequest()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new AppDbContext(options);

        var now = DateTime.UtcNow;
        var orgOwner = new User { Id = Guid.NewGuid(), FullName = "Org Owner", IsOwner = true, IsActive = true, CreatedAtUtc = now };
        var otherOwner = new User { Id = Guid.NewGuid(), FullName = "Other Owner", IsOwner = true, IsActive = true, Phone = "+251911223344", CreatedAtUtc = now };
        var admin = new User { Id = Guid.NewGuid(), FullName = "Admin", IsAdmin = true, IsActive = true, CreatedAtUtc = now };
        db.Users.AddRange(orgOwner, otherOwner, admin);

        var ownListing = new Listing { Id = Guid.NewGuid(), OwnerId = orgOwner.Id, Title = "Own Dorm", Description = "D", PropertyTypeId = 1, NeighborhoodId = 1, Purpose = ListingPurpose.ForRent, PriceEtb = 400m, PriceType = PriceType.PerDay, IsDorm = true, DormTotalBeds = 10, Bedrooms = 1, Bathrooms = 1, AreaSqm = 80m, AvailableFrom = DateOnly.FromDateTime(now), PosterType = PosterType.Owner, Status = ListingStatus.Approved, Tier = ListingTier.Free, CreatedAtUtc = now, UpdatedAtUtc = now };
        var otherListing = new Listing { Id = Guid.NewGuid(), OwnerId = otherOwner.Id, Title = "Partner Dorm", Description = "D", PropertyTypeId = 1, NeighborhoodId = 1, Purpose = ListingPurpose.ForRent, PriceEtb = 400m, PriceType = PriceType.PerDay, IsDorm = true, DormTotalBeds = 10, Bedrooms = 1, Bathrooms = 1, AreaSqm = 80m, AvailableFrom = DateOnly.FromDateTime(now), PosterType = PosterType.Owner, Status = ListingStatus.Approved, Tier = ListingTier.Free, CreatedAtUtc = now, UpdatedAtUtc = now };
        db.Listings.AddRange(ownListing, otherListing);
        await db.SaveChangesAsync();

        var controller = new TrustedOrganizationsController { ControllerContext = AsUser(orgOwner.Id) };
        await controller.Apply(db, new ApplyTrustedOrgRequest { Name = "Org", Type = "University", ContactPerson = "Alice" }, CancellationToken.None);

        // Reject with reason
        controller.ControllerContext = AsUser(admin.Id);
        await controller.Reject(db, orgOwner.Id, new TrustedOrgDecisionRequest { Reason = "Missing letter" }, CancellationToken.None);

        controller.ControllerContext = AsUser(orgOwner.Id);
        var myApp = Assert.IsType<OkObjectResult>(await controller.MyApplication(db, CancellationToken.None));
        Assert.Equal("Rejected", myApp.Value!.GetType().GetProperty("status")!.GetValue(myApp.Value));
        Assert.Equal("Missing letter", myApp.Value!.GetType().GetProperty("reason")!.GetValue(myApp.Value));

        // Reapply resets to Pending
        await controller.Apply(db, new ApplyTrustedOrgRequest { Name = "Org", Type = "University", ContactPerson = "Alice" }, CancellationToken.None);
        var myApp2 = Assert.IsType<OkObjectResult>(await controller.MyApplication(db, CancellationToken.None));
        Assert.Equal("Pending", myApp2.Value!.GetType().GetProperty("status")!.GetValue(myApp2.Value));

        // StayRequestService allows owner org to request another owner's listing, blocks own listing
        var staySvc = new AddisHousing.Infrastructure.Services.StayRequestService(db);
        var d = DateOnly.FromDateTime(now).AddDays(2);
        var selfReq = await staySvc.CreateAsync(orgOwner.Id, new AddisHousing.Infrastructure.Services.CreateStayRequestDto { ListingId = ownListing.Id, CheckIn = d, CheckOut = d.AddDays(2), People = 2 });
        Assert.False(selfReq.Succeeded);
        Assert.Equal(400, selfReq.StatusCode);

        var otherReq = await staySvc.CreateAsync(orgOwner.Id, new AddisHousing.Infrastructure.Services.CreateStayRequestDto { ListingId = otherListing.Id, CheckIn = d, CheckOut = d.AddDays(2), People = 2 });
        Assert.True(otherReq.Succeeded);
    }
}
