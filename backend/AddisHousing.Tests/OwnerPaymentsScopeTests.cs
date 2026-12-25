using System.Security.Claims;
using AddisHousing.Api.Controllers;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Tests;

public class OwnerPaymentsScopeTests
{
    [Fact]
    public async Task GetMyPayments_ControllerReturnsOnlyAuthenticatedOwnersPayments()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new AppDbContext(options);

        var ownerA = Guid.NewGuid();
        var ownerB = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var listingA = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerA,
            Title = "Owner A House",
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
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        var listingB = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerB,
            Title = "Owner B House",
            Description = "Desc",
            PropertyTypeId = 1,
            NeighborhoodId = 1,
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 30000m,
            PriceType = PriceType.PerMonth,
            Bedrooms = 3,
            Bathrooms = 2,
            AreaSqm = 120m,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Pending,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.Listings.AddRange(listingA, listingB);
        db.ListingPayments.AddRange(
            new ListingPayment
            {
                Id = Guid.NewGuid(),
                ListingId = listingA.Id,
                OwnerId = ownerA,
                TxRef = "TX-OWNER-A",
                BaseAmountEtb = 100m,
                AmountEtb = 100m,
                Currency = "ETB",
                PeriodDays = 15,
                Status = PaymentStatus.Paid,
                CreatedAtUtc = now
            },
            new ListingPayment
            {
                Id = Guid.NewGuid(),
                ListingId = listingB.Id,
                OwnerId = ownerB,
                TxRef = "TX-OWNER-B",
                BaseAmountEtb = 100m,
                AmountEtb = 100m,
                Currency = "ETB",
                PeriodDays = 15,
                Status = PaymentStatus.Pending,
                CreatedAtUtc = now
            });
        await db.SaveChangesAsync();

        var controller = new PaymentsController(null!)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", ownerA.ToString())], "Test"))
                }
            }
        };

        var response = await controller.GetMyPayments(db, CancellationToken.None);
        var ok = Assert.IsType<OkObjectResult>(response);
        var items = Assert.IsAssignableFrom<IEnumerable<object>>(ok.Value).ToList();

        Assert.Single(items);
        var txRef = items[0].GetType().GetProperty("TxRef")?.GetValue(items[0])?.ToString();
        Assert.Equal("TX-OWNER-A", txRef);
    }
}
