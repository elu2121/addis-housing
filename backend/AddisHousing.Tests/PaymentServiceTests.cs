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
                ["Fees:Rent:30"] = "200",
                ["Fees:Rent:60"] = "350",
                ["Fees:Rent:90"] = "500",
                ["Fees:Sale:30"] = "500",
                ["Fees:Sale:60"] = "900",
                ["Fees:Sale:90"] = "1300"
            })
            .Build();

        var chapa = new FakeChapaPaymentService();
        return (db, new PaymentService(db, chapa, config), chapa, ownerId, listingId);
    }

    [Fact]
    public async Task FeeQuote_AppliesPeriodFeesAndDistinctListingDiscounts()
    {
        var (db, service, _, ownerId, listingId) = CreateSut(ListingPurpose.ForRent);

        // 1st listing: 0% off
        var q1 = await service.GetFeeQuoteAsync(ownerId, listingId, 30);
        Assert.True(q1.Succeeded);
        Assert.Equal(200m, q1.Data!.FinalAmountEtb);
        Assert.Equal(0, q1.Data.DiscountPercent);

        // Add 1 prior distinct paid listing (plus a renewal that should NOT count as a 2nd listing)
        var prior1 = Guid.NewGuid();
        db.ListingPayments.AddRange(
            new ListingPayment { Id = Guid.NewGuid(), ListingId = prior1, OwnerId = ownerId, TxRef = "T1", PeriodDays = 30, BaseAmountEtb = 200, AmountEtb = 200, Currency = "ETB", Status = PaymentStatus.Paid, IsRenewal = false, CreatedAtUtc = DateTime.UtcNow },
            new ListingPayment { Id = Guid.NewGuid(), ListingId = prior1, OwnerId = ownerId, TxRef = "T1-R", PeriodDays = 30, BaseAmountEtb = 200, AmountEtb = 200, Currency = "ETB", Status = PaymentStatus.Paid, IsRenewal = true, CreatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        // 2nd distinct listing: 20% off (60-day rent = 350 -> 280)
        var q2 = await service.GetFeeQuoteAsync(ownerId, listingId, 60);
        Assert.Equal(20, q2.Data!.DiscountPercent);
        Assert.Equal(280m, q2.Data.FinalAmountEtb);

        // Add 3 more distinct paid listings (total 4 prior -> next is 5th -> 40% off)
        for (var i = 2; i <= 4; i++)
        {
            db.ListingPayments.Add(new ListingPayment { Id = Guid.NewGuid(), ListingId = Guid.NewGuid(), OwnerId = ownerId, TxRef = $"T{i}", PeriodDays = 30, BaseAmountEtb = 200, AmountEtb = 160, Currency = "ETB", Status = PaymentStatus.Paid, IsRenewal = false, CreatedAtUtc = DateTime.UtcNow });
        }
        await db.SaveChangesAsync();

        var q5 = await service.GetFeeQuoteAsync(ownerId, listingId, 90);
        Assert.Equal(40, q5.Data!.DiscountPercent);
        Assert.Equal(300m, q5.Data.FinalAmountEtb);
    }

    [Fact]
    public async Task InitializeAndVerify_IsIdempotentAndMarksListingPaid()
    {
        var (db, service, chapa, ownerId, listingId) = CreateSut(ListingPurpose.ForSale);

        var init = await service.InitializePaymentAsync(ownerId, listingId, new InitializePaymentRequest { PeriodDays = 30 });
        Assert.True(init.Succeeded);
        Assert.Equal(500m, init.Data!.AmountEtb);

        chapa.VerifyResult = new ChapaVerifyResult(true, true, init.Data.TxRef, 500m, "ETB", null);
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
        var init = await service.InitializePaymentAsync(ownerId, listingId, new InitializePaymentRequest { PeriodDays = 30 });

        chapa.VerifyResult = new ChapaVerifyResult(true, true, init.Data!.TxRef, 100m, "ETB", null);
        var v = await service.VerifyPaymentAsync(ownerId, init.Data.TxRef);

        Assert.False(v.Succeeded);
        Assert.Equal(400, v.StatusCode);
        Assert.False((await db.Listings.FindAsync(listingId))!.IsPaid);
    }
}
