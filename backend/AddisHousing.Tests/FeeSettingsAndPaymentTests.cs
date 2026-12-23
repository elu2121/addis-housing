using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AddisHousing.Tests;

public class FeeSettingsAndPaymentTests
{
    private sealed class FakeChapa : IChapaPaymentService
    {
        public ChapaInitResult InitResult { get; set; } = new(true, "https://checkout.local/test", null);
        public ChapaVerifyResult VerifyResult { get; set; } = new(true, true, null, 0, "ETB", null);

        public Task<ChapaInitResult> InitializeAsync(string txRef, decimal amountEtb, string currency, string email, string firstName, string? returnUrl, CancellationToken cancellationToken = default)
            => Task.FromResult(InitResult);

        public Task<ChapaVerifyResult> VerifyAsync(string txRef, CancellationToken cancellationToken = default)
            => Task.FromResult(new ChapaVerifyResult(VerifyResult.Succeeded, VerifyResult.IsPaid, VerifyResult.TxRef ?? txRef, VerifyResult.Amount, VerifyResult.Currency, VerifyResult.ErrorMessage));
    }

    private static (AppDbContext Db, PaymentService Payment, FakeChapa Chapa, Guid OwnerId, Guid ListingId) CreateSut(
        ListingPurpose purpose = ListingPurpose.ForRent,
        Dictionary<string, string?>? extraConfig = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var ownerId = Guid.NewGuid();
        var listingId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        db.Users.Add(new User { Id = ownerId, FullName = "Owner", Email = "owner@test.com", IsOwner = true, IsActive = true, CreatedAtUtc = now });
        db.Listings.Add(new Listing
        {
            Id = listingId,
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Test House",
            Description = "Desc",
            Purpose = purpose,
            PriceEtb = purpose == ListingPurpose.ForSale ? 1000000m : 15000m,
            PriceType = purpose == ListingPurpose.ForSale ? PriceType.TotalForSale : PriceType.PerMonth,
            Bedrooms = 2,
            AreaSqm = 80,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Pending,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
        db.SaveChanges();

        var cfg = new Dictionary<string, string?>
        {
            ["Fees:Rent:15"] = "100",
            ["Fees:Sale:15"] = "250",
            ["Fees:TierAddOn:Rent:Featured"] = "50",
            ["Fees:TierAddOn:Rent:Premium"] = "100",
            ["Fees:TierAddOn:Sale:Featured"] = "100",
            ["Fees:TierAddOn:Sale:Premium"] = "200",
            ["Fees:Express:Rent"] = "300",
            ["Fees:Express:Sale"] = "600",
            ["Express:DailyLimit"] = "1"
        };
        if (extraConfig is not null)
        {
            foreach (var kv in extraConfig) cfg[kv.Key] = kv.Value;
        }

        var config = new ConfigurationBuilder().AddInMemoryCollection(cfg).Build();
        var chapa = new FakeChapa();
        return (db, new PaymentService(db, chapa, config), chapa, ownerId, listingId);
    }

    [Fact]
    public async Task FeeQuote_UsesDbFeeSetting_AfterChange_WhileOldPaymentUnchanged()
    {
        var (db, service, _, ownerId, listingId) = CreateSut(ListingPurpose.ForRent);
        var now = DateTime.UtcNow;

        // Earlier payment recorded at 100 ETB
        var oldPayment = new ListingPayment
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            OwnerId = ownerId,
            TxRef = "OLD-1",
            PeriodDays = 15,
            BaseAmountEtb = 100m,
            AmountEtb = 100m,
            Currency = "ETB",
            Status = PaymentStatus.Paid,
            CreatedAtUtc = now
        };
        db.ListingPayments.Add(oldPayment);
        db.FeeSettings.Add(new FeeSetting { Key = "Fees:Rent:15", Value = 180m, Description = "Updated base rent", IsPercent = false, UpdatedAtUtc = now });
        await db.SaveChangesAsync();

        // New quote uses DB value (180), NOT appsettings (100)
        var quote = await service.GetFeeQuoteAsync(ownerId, listingId, 15);
        Assert.True(quote.Succeeded);
        Assert.Equal(180m, quote.Data!.BaseAmountEtb);
        Assert.Equal(180m, quote.Data.FinalAmountEtb);

        // Earlier payment keeps its stored amount (100)
        var reloaded = await db.ListingPayments.FindAsync(oldPayment.Id);
        Assert.Equal(100m, reloaded!.AmountEtb);
    }

    [Fact]
    public async Task FeeQuote_TierAddOnAndExpress_DiscountAppliesToBasePlusTierOnly()
    {
        var (db, service, _, ownerId, listingId) = CreateSut(ListingPurpose.ForRent);

        // 1 prior distinct paid listing -> 20% discount
        db.ListingPayments.Add(new ListingPayment
        {
            Id = Guid.NewGuid(),
            ListingId = Guid.NewGuid(),
            OwnerId = ownerId,
            TxRef = "PRIOR-1",
            PeriodDays = 15,
            BaseAmountEtb = 100m,
            AmountEtb = 100m,
            Currency = "ETB",
            Status = PaymentStatus.Paid,
            IsRenewal = false,
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        // Rent Base (100) + Premium (100) = 200 -> 20% off = 160 + Express (300, NEVER discounted) = 460
        var quote = await service.GetFeeQuoteAsync(ownerId, listingId, 15, tier: "Premium", isExpress: true);
        Assert.True(quote.Succeeded);
        Assert.Equal(100m, quote.Data!.BaseAmountEtb);
        Assert.Equal(100m, quote.Data.TierAddOnAmountEtb);
        Assert.Equal(300m, quote.Data.ExpressAddOnAmountEtb);
        Assert.Equal(20, quote.Data.DiscountPercent);
        Assert.Equal(460m, quote.Data.FinalAmountEtb);
    }

    [Fact]
    public async Task FeeQuote_ExpressDailyLimitReached_Returns400ExpressUnavailable()
    {
        var (db, service, _, ownerId, listingId) = CreateSut(ListingPurpose.ForRent);

        // DailyLimit is 1; insert 1 Express payment today
        db.ListingPayments.Add(new ListingPayment
        {
            Id = Guid.NewGuid(),
            ListingId = Guid.NewGuid(),
            OwnerId = ownerId,
            TxRef = "EXP-1",
            PeriodDays = 15,
            BaseAmountEtb = 100m,
            ExpressAddOnAmountEtb = 300m,
            IsExpress = true,
            AmountEtb = 400m,
            Currency = "ETB",
            Status = PaymentStatus.Paid,
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var quote = await service.GetFeeQuoteAsync(ownerId, listingId, 15, tier: "Free", isExpress: true);
        Assert.False(quote.Succeeded);
        Assert.Equal(400, quote.StatusCode);
        Assert.Contains("Express unavailable today", quote.ErrorDetail!);
    }

    [Fact]
    public async Task VerifyPayment_ScPrefix_ActivatesSeekerCheck_AndIsIdempotent()
    {
        var (db, service, chapa, ownerId, listingId) = CreateSut(ListingPurpose.ForRent);
        var txRef = "SC-123456";
        db.SeekerAvailabilityChecks.Add(new SeekerAvailabilityCheck
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            SeekerId = ownerId,
            TxRef = txRef,
            AmountEtb = 150m,
            Currency = "ETB",
            IsPaid = false,
            Status = SeekerCheckStatus.PendingPayment,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        chapa.VerifyResult = new ChapaVerifyResult(true, true, txRef, 150m, "ETB", null);
        var v1 = await service.VerifyPaymentAsync(ownerId, txRef);
        Assert.True(v1.Succeeded);
        Assert.False(v1.Data!.AlreadyVerified);

        var check = await db.SeekerAvailabilityChecks.FirstAsync(x => x.TxRef == txRef);
        Assert.True(check.IsPaid);
        Assert.Equal(SeekerCheckStatus.PendingAssignment, check.Status);

        // Second verify is idempotent
        var v2 = await service.VerifyPaymentAsync(ownerId, txRef);
        Assert.True(v2.Succeeded);
        Assert.True(v2.Data!.AlreadyVerified);
    }

    [Fact]
    public async Task FeeQuote_SaleFeaturedAndDiscount_CalculatesCorrectly()
    {
        var (db, service, _, ownerId, listingId) = CreateSut(ListingPurpose.ForSale);
        // 4 prior distinct paid listings -> 40% discount
        for (var i = 0; i < 4; i++)
        {
            db.ListingPayments.Add(new ListingPayment
            {
                Id = Guid.NewGuid(),
                ListingId = Guid.NewGuid(),
                OwnerId = ownerId,
                TxRef = $"SALE-P-{i}",
                PeriodDays = 15,
                BaseAmountEtb = 250m,
                AmountEtb = 250m,
                Currency = "ETB",
                Status = PaymentStatus.Paid,
                IsRenewal = false,
                CreatedAtUtc = DateTime.UtcNow
            });
        }
        await db.SaveChangesAsync();

        // Sale Base (250) + Featured (100) = 350 -> 40% off = 210 + Express (600) = 810
        var quote = await service.GetFeeQuoteAsync(ownerId, listingId, 15, tier: "Featured", isExpress: true);
        Assert.True(quote.Succeeded);
        Assert.Equal(40, quote.Data!.DiscountPercent);
        Assert.Equal(810m, quote.Data.FinalAmountEtb);
    }
}
