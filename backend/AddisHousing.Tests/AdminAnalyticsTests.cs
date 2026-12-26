using AddisHousing.Api.Controllers;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Tests;

public class AdminAnalyticsTests
{
    [Fact]
    public async Task Analytics_FiltersByPurposeAndDates_CalculatesAvgMedianAndIncome()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var owner = new User { Id = Guid.NewGuid(), FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        db.Users.Add(owner);

        var d1 = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
        var dOld = new DateTime(2026, 10, 1, 12, 0, 0, DateTimeKind.Utc);

        var l1 = new Listing { Id = Guid.NewGuid(), OwnerId = owner.Id, PropertyTypeId = 1, NeighborhoodId = 1, Title = "R1", Description = "D", Purpose = ListingPurpose.ForRent, PriceEtb = 10000m, PriceType = PriceType.PerMonth, Bedrooms = 1, Bathrooms = 1, AreaSqm = 50m, AvailableFrom = new DateOnly(2026, 12, 1), PosterType = PosterType.Owner, Status = ListingStatus.Approved, Tier = ListingTier.Free, CreatedAtUtc = d1, UpdatedAtUtc = d1 };
        var l2 = new Listing { Id = Guid.NewGuid(), OwnerId = owner.Id, PropertyTypeId = 1, NeighborhoodId = 1, Title = "R2", Description = "D", Purpose = ListingPurpose.ForRent, PriceEtb = 20000m, PriceType = PriceType.PerMonth, Bedrooms = 2, Bathrooms = 1, AreaSqm = 80m, AvailableFrom = new DateOnly(2026, 12, 1), PosterType = PosterType.Owner, Status = ListingStatus.Approved, Tier = ListingTier.Free, CreatedAtUtc = d1, UpdatedAtUtc = d1 };
        var l3 = new Listing { Id = Guid.NewGuid(), OwnerId = owner.Id, PropertyTypeId = 1, NeighborhoodId = 1, Title = "R3", Description = "D", Purpose = ListingPurpose.ForRent, PriceEtb = 60000m, PriceType = PriceType.PerMonth, Bedrooms = 3, Bathrooms = 2, AreaSqm = 120m, AvailableFrom = new DateOnly(2026, 12, 1), PosterType = PosterType.Owner, Status = ListingStatus.Pending, Tier = ListingTier.Free, CreatedAtUtc = d1, UpdatedAtUtc = d1 };
        var lSale = new Listing { Id = Guid.NewGuid(), OwnerId = owner.Id, PropertyTypeId = 1, NeighborhoodId = 1, Title = "S1", Description = "D", Purpose = ListingPurpose.ForSale, PriceEtb = 5000000m, PriceType = PriceType.TotalForSale, Bedrooms = 3, Bathrooms = 2, AreaSqm = 150m, AvailableFrom = new DateOnly(2026, 12, 1), PosterType = PosterType.Owner, Status = ListingStatus.Approved, Tier = ListingTier.Free, CreatedAtUtc = d1, UpdatedAtUtc = d1 };
        var lOld = new Listing { Id = Guid.NewGuid(), OwnerId = owner.Id, PropertyTypeId = 1, NeighborhoodId = 1, Title = "Old", Description = "D", Purpose = ListingPurpose.ForRent, PriceEtb = 99999m, PriceType = PriceType.PerMonth, Bedrooms = 2, Bathrooms = 1, AreaSqm = 80m, AvailableFrom = new DateOnly(2026, 10, 1), PosterType = PosterType.Owner, Status = ListingStatus.Approved, Tier = ListingTier.Free, CreatedAtUtc = dOld, UpdatedAtUtc = dOld };
        db.Listings.AddRange(l1, l2, l3, lSale, lOld);

        db.ListingPayments.AddRange(
            new ListingPayment { Id = Guid.NewGuid(), ListingId = l1.Id, OwnerId = owner.Id, TxRef = "TX1", BaseAmountEtb = 100m, AmountEtb = 100m, Currency = "ETB", PeriodDays = 15, Status = PaymentStatus.Paid, CreatedAtUtc = d1 },
            new ListingPayment { Id = Guid.NewGuid(), ListingId = l2.Id, OwnerId = owner.Id, TxRef = "TX2", BaseAmountEtb = 100m, AmountEtb = 100m, Currency = "ETB", PeriodDays = 15, Status = PaymentStatus.Pending, CreatedAtUtc = d1 });
        await db.SaveChangesAsync();

        var controller = new AdminAnalyticsController();
        var action = await controller.Get(db, from: new DateOnly(2026, 12, 1), to: new DateOnly(2026, 12, 31), purpose: ListingPurpose.ForRent);
        var ok = Assert.IsType<OkObjectResult>(action);
        var val = ok.Value!;

        Assert.Equal(3, val.GetType().GetProperty("totalListings")!.GetValue(val));
        Assert.Equal(100m, val.GetType().GetProperty("postingFeeIncomeEtb")!.GetValue(val));
        Assert.Equal(30000m, val.GetType().GetProperty("averagePriceEtb")!.GetValue(val));
        Assert.Equal(20000m, val.GetType().GetProperty("medianPriceEtb")!.GetValue(val));
    }
}
