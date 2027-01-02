using AddisHousing.Application.DTOs.Payments;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AddisHousing.Tests;

public class PaymentServiceTests
{
    private sealed class FakeChapaPaymentService : IChapaPaymentService
    {
        public ChapaInitResult InitResult { get; set; } = new(true, "https://checkout.chapa.co/test", null);
        public ChapaVerifyResult VerifyResult { get; set; } = new(true, true, null, 0, "ETB", null);
        public string? LastTxRef { get; private set; }
        public decimal LastAmount { get; private set; }

        public Task<ChapaInitResult> InitializeAsync(
            string txRef,
            decimal amountEtb,
            string currency,
            string email,
            string firstName,
            string? returnUrl,
            CancellationToken cancellationToken = default)
        {
            LastTxRef = txRef;
            LastAmount = amountEtb;
            return Task.FromResult(InitResult);
        }

        public Task<ChapaVerifyResult> VerifyAsync(string txRef, CancellationToken cancellationToken = default)
        {
            var r = VerifyResult;
            return Task.FromResult(new ChapaVerifyResult(r.Succeeded, r.IsPaid, r.TxRef ?? txRef, r.Amount, r.Currency, r.ErrorMessage));
        }
    }

    private static (AppDbContext Db, PaymentService Service, FakeChapaPaymentService Chapa, Guid OwnerId, Guid ListingId) CreateSut(
        ListingPurpose purpose = ListingPurpose.ForRent)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var ownerId = Guid.NewGuid();
        var listingId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        db.Users.Add(new User { Id = ownerId, FullName = "Owner Test", Email = "owner@test.com", IsOwner = true, IsActive = true, CreatedAtUtc = now });
        db.Listings.Add(new Listing
        {
            Id = listingId,
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Test Listing",
            Description = "Desc",
            Purpose = purpose,
            PriceEtb = purpose == ListingPurpose.ForSale ? 1000000m : 15000m,
            PriceType = purpose == ListingPurpose.ForSale ? PriceType.TotalForSale : PriceType.PerMonth,
            Bedrooms = 2,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Pending,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
        db.SaveChanges();

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Fees:Rent:15"] = "100",
                ["Fees:Sale:15"] = "250"
            })
            .Build();

        var chapa = new FakeChapaPaymentService();
        return (db, new PaymentService(db, chapa, config), chapa, ownerId, listingId);
    }

    [Fact]
    public async Task FeeQuote_AppliesPeriodFeesAndDistinctListingDiscounts()
    {
        var (db, service, _, ownerId, listingId) = CreateSut(ListingPurpose.ForRent);

        // 1st listing: 0% off (15-day rent = 100)
        var q1 = await service.GetFeeQuoteAsync(ownerId, listingId, 15);
        Assert.True(q1.Succeeded);
        Assert.Equal(100m, q1.Data!.FinalAmountEtb);
        Assert.Equal(0, q1.Data.DiscountPercent);

        // 30/60/90 days are no longer supported
        Assert.False((await service.GetFeeQuoteAsync(ownerId, listingId, 30)).Succeeded);
        Assert.False((await service.GetFeeQuoteAsync(ownerId, listingId, 60)).Succeeded);
        Assert.False((await service.GetFeeQuoteAsync(ownerId, listingId, 90)).Succeeded);

        // Add 1 prior distinct paid listing (plus a renewal that should NOT count as a 2nd listing)
        var prior1 = Guid.NewGuid();
        db.ListingPayments.AddRange(
            new ListingPayment { Id = Guid.NewGuid(), ListingId = prior1, OwnerId = ownerId, TxRef = "T1", PeriodDays = 15, BaseAmountEtb = 100, AmountEtb = 100, Currency = "ETB", Status = PaymentStatus.Paid, IsRenewal = false, CreatedAtUtc = DateTime.UtcNow },
            new ListingPayment { Id = Guid.NewGuid(), ListingId = prior1, OwnerId = ownerId, TxRef = "T1-R", PeriodDays = 15, BaseAmountEtb = 100, AmountEtb = 100, Currency = "ETB", Status = PaymentStatus.Paid, IsRenewal = true, CreatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        // 2nd distinct listing: 10% off (15-day rent = 100 -> 90)
        var q2 = await service.GetFeeQuoteAsync(ownerId, listingId, 15);
        Assert.Equal(10, q2.Data!.DiscountPercent);
        Assert.Equal(90m, q2.Data.FinalAmountEtb);

        // Add 3 more distinct paid listings (total 4 prior -> next is 5th -> 20% off)
        for (var i = 2; i <= 4; i++)
        {
            db.ListingPayments.Add(new ListingPayment { Id = Guid.NewGuid(), ListingId = Guid.NewGuid(), OwnerId = ownerId, TxRef = $"T{i}", PeriodDays = 15, BaseAmountEtb = 100, AmountEtb = 90, Currency = "ETB", Status = PaymentStatus.Paid, IsRenewal = false, CreatedAtUtc = DateTime.UtcNow });
        }
        await db.SaveChangesAsync();

        var q5 = await service.GetFeeQuoteAsync(ownerId, listingId, 15);
        Assert.Equal(20, q5.Data!.DiscountPercent);
        Assert.Equal(80m, q5.Data.FinalAmountEtb);
    }

    [Theory]
    [InlineData(0, 0, 100)]  // 1st distinct listing -> 0%
    [InlineData(1, 10, 90)]  // 2nd distinct listing -> 10%
    [InlineData(3, 10, 90)]  // 4th distinct listing -> 10%
    [InlineData(4, 20, 80)]  // 5th distinct listing -> 20%
    public async Task FeeQuote_VolumeDiscount_ByDistinctPaidListingOrder(
        int priorDistinctPaidCount,
        int expectedDiscountPercent,
        decimal expectedFinalAmount)
    {
        var (db, service, _, ownerId, listingId) = CreateSut(ListingPurpose.ForRent);
        for (var i = 0; i < priorDistinctPaidCount; i++)
        {
            var priorListingId = Guid.NewGuid();
            db.ListingPayments.Add(new ListingPayment
            {
                Id = Guid.NewGuid(),
                ListingId = priorListingId,
                OwnerId = ownerId,
                TxRef = $"VD-{i}",
                PeriodDays = 15,
                BaseAmountEtb = 100m,
                AmountEtb = 100m,
                Currency = "ETB",
                Status = PaymentStatus.Paid,
                IsRenewal = false,
                CreatedAtUtc = DateTime.UtcNow
            });
            // Renewal for the same listing must not count toward volume discount
            db.ListingPayments.Add(new ListingPayment
            {
                Id = Guid.NewGuid(),
                ListingId = priorListingId,
                OwnerId = ownerId,
                TxRef = $"VD-R-{i}",
                PeriodDays = 15,
                BaseAmountEtb = 100m,
                AmountEtb = 100m,
                Currency = "ETB",
                Status = PaymentStatus.Paid,
                IsRenewal = true,
                CreatedAtUtc = DateTime.UtcNow
            });
        }
        await db.SaveChangesAsync();

        var quote = await service.GetFeeQuoteAsync(ownerId, listingId, 15);
        Assert.True(quote.Succeeded);
        Assert.Equal(priorDistinctPaidCount, quote.Data!.PriorPaidDistinctListingsCount);
        Assert.Equal(expectedDiscountPercent, quote.Data.DiscountPercent);
        Assert.Equal(expectedFinalAmount, quote.Data.FinalAmountEtb);
    }

    [Fact]
    public async Task InitializeAndVerify_IsIdempotentAndMarksListingPaid()
    {
        var (db, service, chapa, ownerId, listingId) = CreateSut(ListingPurpose.ForSale);

        var init = await service.InitializePaymentAsync(ownerId, listingId, new InitializePaymentRequest { PeriodDays = 15 });
        Assert.True(init.Succeeded);
        Assert.Equal(250m, init.Data!.AmountEtb);

        chapa.VerifyResult = new ChapaVerifyResult(true, true, init.Data.TxRef, 250m, "ETB", null);
        var v1 = await service.VerifyPaymentAsync(ownerId, init.Data.TxRef);
        Assert.True(v1.Succeeded);
        Assert.Equal("Paid", v1.Data!.Status);
        Assert.False(v1.Data.AlreadyVerified);

        var listing = await db.Listings.FindAsync(listingId);
        Assert.True(listing!.IsPaid);

        // Second verify is idempotent
        var v2 = await service.VerifyPaymentAsync(ownerId, init.Data.TxRef);
        Assert.True(v2.Succeeded);
        Assert.True(v2.Data!.AlreadyVerified);
    }

    [Fact]
    public async Task VerifyPayment_AmountMismatch_MarksFailed()
    {
        var (db, service, chapa, ownerId, listingId) = CreateSut(ListingPurpose.ForRent);
        var init = await service.InitializePaymentAsync(ownerId, listingId, new InitializePaymentRequest { PeriodDays = 15 });

        chapa.VerifyResult = new ChapaVerifyResult(true, true, init.Data!.TxRef, 50m, "ETB", null);
        var v = await service.VerifyPaymentAsync(ownerId, init.Data.TxRef);

        Assert.False(v.Succeeded);
        Assert.Equal(400, v.StatusCode);
        Assert.False((await db.Listings.FindAsync(listingId))!.IsPaid);
    }
}
