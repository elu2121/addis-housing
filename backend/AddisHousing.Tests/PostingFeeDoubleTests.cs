using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AddisHousing.Tests;

public class PostingFeeDoubleTests
{
    private static async Task<(AppDbContext Db, PaymentService Svc, Guid OwnerId)> CreateSutAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        var owner = new User { Id = Guid.NewGuid(), FullName = "Owner", IsOwner = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        db.Users.Add(owner);
        await db.SaveChangesAsync();

        var config = new ConfigurationBuilder().Build();
        var svc = new PaymentService(db, null!, config);
        return (db, svc, owner.Id);
    }

    [Theory]
    [InlineData(ListingPurpose.ForRent, PriceType.PerMonth, 40000, 300)]
    [InlineData(ListingPurpose.ForRent, PriceType.PerMonth, 50000, 300)] // equal to limit -> NOT doubled
    [InlineData(ListingPurpose.ForRent, PriceType.PerMonth, 50001, 600)] // above limit -> doubled
    [InlineData(ListingPurpose.ForSale, PriceType.TotalForSale, 10000000, 600)]
    [InlineData(ListingPurpose.ForSale, PriceType.TotalForSale, 15000000, 600)] // equal to limit -> NOT doubled
    [InlineData(ListingPurpose.ForSale, PriceType.TotalForSale, 15000001, 1200)] // above limit -> doubled
    public async Task BaseFee_DoublesOnlyStrictlyAboveThreshold(
        ListingPurpose purpose,
        PriceType priceType,
        decimal price,
        decimal expectedBase)
    {
        var (db, svc, ownerId) = await CreateSutAsync();
        var now = DateTime.UtcNow;
        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            PropertyTypeId = 1,
            NeighborhoodId = 1,
            Title = "Test",
            Description = "D",
            Purpose = purpose,
            PriceEtb = price,
            PriceType = priceType,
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
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var quote = await svc.GetFeeQuoteAsync(ownerId, listing.Id, periodDays: 15, tier: "Featured", isExpress: true);
        Assert.True(quote.Succeeded);
        Assert.Equal(expectedBase, quote.Data!.BaseAmountEtb);
        Assert.Equal(expectedBase > (purpose == ListingPurpose.ForSale ? 600m : 300m), quote.Data.IsBaseFeeDoubled);
        // Tier & Express add-ons are NOT doubled
        Assert.Equal(purpose == ListingPurpose.ForSale ? 100m : 50m, quote.Data.TierAddOnAmountEtb);
        Assert.Equal(purpose == ListingPurpose.ForSale ? 600m : 300m, quote.Data.ExpressAddOnAmountEtb);
    }
}
