using AddisHousing.Api.Controllers;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Tests;

public class AdminPaymentsTests
{
    [Fact]
    public void AdminPaymentsController_RequiresAdminOnlyPolicy()
    {
        var attr = typeof(AdminPaymentsController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .OfType<AuthorizeAttribute>()
            .Single();
        Assert.Equal("AdminOnly", attr.Policy);
    }

    [Fact]
    public async Task Get_FiltersByStatusAndDateRange()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new AppDbContext(options);

        var owner = new User { Id = Guid.NewGuid(), FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        var listing = new Listing { Id = Guid.NewGuid(), OwnerId = owner.Id, Title = "House", Description = "D", PropertyTypeId = 1, NeighborhoodId = 1, Purpose = ListingPurpose.ForRent, PriceEtb = 15000m, PriceType = PriceType.PerMonth, Bedrooms = 2, Bathrooms = 1, AreaSqm = 80m, AvailableFrom = new DateOnly(2026, 12, 1), PosterType = PosterType.Owner, Status = ListingStatus.Pending, Tier = ListingTier.Free, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
        db.Users.Add(owner);
        db.Listings.Add(listing);

        var inRange = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        var outOfRange = new DateTime(2026, 10, 1, 10, 0, 0, DateTimeKind.Utc);

        db.ListingPayments.AddRange(
            new ListingPayment { Id = Guid.NewGuid(), ListingId = listing.Id, OwnerId = owner.Id, TxRef = "TX-PAID-DEC", BaseAmountEtb = 100m, AmountEtb = 100m, Currency = "ETB", PeriodDays = 15, Status = PaymentStatus.Paid, CreatedAtUtc = inRange },
            new ListingPayment { Id = Guid.NewGuid(), ListingId = listing.Id, OwnerId = owner.Id, TxRef = "TX-PEND-DEC", BaseAmountEtb = 100m, AmountEtb = 100m, Currency = "ETB", PeriodDays = 15, Status = PaymentStatus.Pending, CreatedAtUtc = inRange },
            new ListingPayment { Id = Guid.NewGuid(), ListingId = listing.Id, OwnerId = owner.Id, TxRef = "TX-PAID-OCT", BaseAmountEtb = 100m, AmountEtb = 100m, Currency = "ETB", PeriodDays = 15, Status = PaymentStatus.Paid, CreatedAtUtc = outOfRange });
        await db.SaveChangesAsync();

        var controller = new AdminPaymentsController();
        var action = await controller.Get(db, status: PaymentStatus.Paid, from: new DateOnly(2026, 12, 1), to: new DateOnly(2026, 12, 31));
        var ok = Assert.IsType<OkObjectResult>(action);
        var items = Assert.IsAssignableFrom<IEnumerable<object>>(ok.Value).ToList();

        Assert.Single(items);
        Assert.Equal("TX-PAID-DEC", items[0].GetType().GetProperty("TxRef")?.GetValue(items[0])?.ToString());
    }
}
