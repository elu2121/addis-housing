using AddisHousing.Application.DTOs.Payments;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AddisHousing.Infrastructure.Services;

public class PaymentService : IPaymentService
{
    private readonly AppDbContext _dbContext;
    private readonly IChapaPaymentService _chapa;
    private readonly IConfiguration _configuration;

    public PaymentService(
        AppDbContext dbContext,
        IChapaPaymentService chapa,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _chapa = chapa;
        _configuration = configuration;
    }

    public async Task<ServiceResult<FeeQuoteDto>> GetFeeQuoteAsync(
        Guid ownerId,
        Guid listingId,
        int periodDays,
        string tier = "Free",
        bool isExpress = false,
        CancellationToken cancellationToken = default)
    {
        if (periodDays != 15)
            return ServiceResult<FeeQuoteDto>.Fail(400, "Validation Error", "Only the 15-day posting period is supported.");

        var listing = await _dbContext.Listings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);

        if (listing is null)
            return ServiceResult<FeeQuoteDto>.Fail(404, "Not Found", "Listing not found.");
        if (listing.OwnerId != ownerId)
            return ServiceResult<FeeQuoteDto>.Fail(403, "Forbidden", "You do not own this listing.");

        var parsedTier = Enum.TryParse<ListingTier>(tier, ignoreCase: true, out var t) ? t : ListingTier.Free;
        var purposeKey = listing.Purpose == ListingPurpose.ForSale ? "Sale" : "Rent";
        var dbSettings = await _dbContext.FeeSettings
            .AsNoTracking()
            .ToDictionaryAsync(x => x.Key, x => x.Value, cancellationToken);

        decimal GetSetting(string key, decimal fallback) =>
            dbSettings.TryGetValue(key, out var val) ? val : _configuration.GetValue(key, fallback);

        var baseAmount = GetSetting($"Fees:{purposeKey}:15", listing.Purpose == ListingPurpose.ForSale ? 600m : 300m);
        var rentDoubleThreshold = GetSetting("Fees:DoubleThreshold:Rent", 50000m);
        var saleDoubleThreshold = GetSetting("Fees:DoubleThreshold:Sale", 15000000m);
        var isBaseDoubled =
            (listing.Purpose == ListingPurpose.ForRent && listing.PriceType == PriceType.PerMonth && listing.PriceEtb > rentDoubleThreshold)
            || (listing.Purpose == ListingPurpose.ForSale && listing.PriceEtb > saleDoubleThreshold);
        if (isBaseDoubled)
        {
            baseAmount *= 2m;
        }
        var tierAddOn = parsedTier switch
        {
            ListingTier.Featured => GetSetting($"Fees:TierAddOn:{purposeKey}:Featured", listing.Purpose == ListingPurpose.ForSale ? 100m : 50m),
            ListingTier.Premium => GetSetting($"Fees:TierAddOn:{purposeKey}:Premium", listing.Purpose == ListingPurpose.ForSale ? 200m : 100m),
            _ => 0m
        };

        if (isExpress)
        {
            var dailyLimit = (int)GetSetting("Express:DailyLimit", 10m);
            var todayStart = DateTime.UtcNow.Date;
            var usedToday = await _dbContext.ListingPayments
                .CountAsync(x => x.IsExpress && x.Status != PaymentStatus.Failed && x.CreatedAtUtc >= todayStart, cancellationToken);
            if (usedToday >= dailyLimit)
                return ServiceResult<FeeQuoteDto>.Fail(400, "Express Unavailable", "Express unavailable today.");
        }

        var expressAddOn = isExpress
            ? GetSetting($"Fees:Express:{purposeKey}", listing.Purpose == ListingPurpose.ForSale ? 600m : 300m)
            : 0m;

        // Discount counts distinct previously paid listings (not renewals) and applies to (base + tier) only, never Express.
        var priorDistinctPaid = await _dbContext.ListingPayments
            .Where(x => x.OwnerId == ownerId && x.Status == PaymentStatus.Paid && !x.IsRenewal && x.ListingId != listingId)
            .Select(x => x.ListingId)
            .Distinct()
            .CountAsync(cancellationToken);

        var tier2Min = (int)GetSetting("Discount:Tier2MinListings", 1m);
        var tier3Min = (int)GetSetting("Discount:Tier3MinListings", 4m);
        var tier2Pct = (int)GetSetting("Discount:Tier2Percent", 10m);
        var tier3Pct = (int)GetSetting("Discount:Tier3Percent", 20m);
        var discountPercent = priorDistinctPaid >= tier3Min ? tier3Pct : (priorDistinctPaid >= tier2Min ? tier2Pct : 0);
        var agentSurcharge = listing.PosterType == PosterType.Agent
            ? GetSetting("Fees:AgentSurcharge", 100m)
            : 0m;

        var discountableSubtotal = baseAmount + tierAddOn + agentSurcharge;
        var discountedSubtotal = Math.Round(discountableSubtotal * (100 - discountPercent) / 100m, 2);
        var finalAmount = discountedSubtotal + expressAddOn;

        return ServiceResult<FeeQuoteDto>.Ok(new FeeQuoteDto
        {
            ListingId = listingId,
            PeriodDays = periodDays,
            BaseAmountEtb = baseAmount,
            IsBaseFeeDoubled = isBaseDoubled,
            DiscountPercent = discountPercent,
            SelectedTier = parsedTier.ToString(),
            TierAddOnAmountEtb = tierAddOn,
            AgentSurchargeAmountEtb = agentSurcharge,
            IsExpress = isExpress,
            ExpressAddOnAmountEtb = expressAddOn,
            FinalAmountEtb = finalAmount,
            PriorPaidDistinctListingsCount = priorDistinctPaid,
            Currency = "ETB"
        });
    }

    public async Task<ServiceResult<InitializePaymentResponse>> InitializePaymentAsync(
        Guid ownerId,
        Guid listingId,
        InitializePaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var quoteResult = await GetFeeQuoteAsync(ownerId, listingId, request.PeriodDays, request.Tier, request.IsExpress, cancellationToken);
        if (!quoteResult.Succeeded || quoteResult.Data is null)
            return ServiceResult<InitializePaymentResponse>.Fail(quoteResult.StatusCode, quoteResult.ErrorTitle!, quoteResult.ErrorDetail!);

        var owner = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == ownerId, cancellationToken);
        if (owner is null)
            return ServiceResult<InitializePaymentResponse>.Fail(404, "Not Found", "Owner not found.");

        // If there is already a Pending payment for this listing, let the owner retry verifying or reusing it.
        var existingPending = await _dbContext.ListingPayments
            .Where(x => x.ListingId == listingId && x.OwnerId == ownerId && x.Status == PaymentStatus.Pending && x.PeriodDays == request.PeriodDays && !string.IsNullOrEmpty(x.CheckoutUrl))
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingPending is not null)
        {
            return ServiceResult<InitializePaymentResponse>.Ok(new InitializePaymentResponse
            {
                PaymentId = existingPending.Id,
                TxRef = existingPending.TxRef,
                AmountEtb = existingPending.AmountEtb,
                DiscountPercent = existingPending.DiscountPercent,
                Currency = existingPending.Currency,
                CheckoutUrl = existingPending.CheckoutUrl!,
                Status = existingPending.Status.ToString()
            });
        }

        var quote = quoteResult.Data;
        var txRef = $"AH-{Guid.NewGuid():N}"[..24];
        var email = owner.Email ?? "payments@addishousing.local";
        var firstName = owner.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? owner.FullName;

        var init = await _chapa.InitializeAsync(txRef, quote.FinalAmountEtb, "ETB", email, firstName, request.ReturnUrl, cancellationToken);
        if (!init.Succeeded || string.IsNullOrWhiteSpace(init.CheckoutUrl))
            return ServiceResult<InitializePaymentResponse>.Fail(502, "Payment Provider Error", init.ErrorMessage ?? "Could not initialize payment.");

        var parsedTier = Enum.TryParse<ListingTier>(quote.SelectedTier, ignoreCase: true, out var pt) ? pt : ListingTier.Free;
        var payment = new ListingPayment
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            OwnerId = ownerId,
            TxRef = txRef,
            PeriodDays = request.PeriodDays,
            BaseAmountEtb = quote.BaseAmountEtb,
            DiscountPercent = quote.DiscountPercent,
            RequestedTier = parsedTier,
            TierAddOnAmountEtb = quote.TierAddOnAmountEtb,
            IsExpress = quote.IsExpress,
            ExpressAddOnAmountEtb = quote.ExpressAddOnAmountEtb,
            AmountEtb = quote.FinalAmountEtb,
            Currency = "ETB",
            Status = PaymentStatus.Pending,
            CheckoutUrl = init.CheckoutUrl,
            IsRenewal = request.IsRenewal,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.ListingPayments.Add(payment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<InitializePaymentResponse>.Ok(new InitializePaymentResponse
        {
            PaymentId = payment.Id,
            TxRef = payment.TxRef,
            AmountEtb = payment.AmountEtb,
            DiscountPercent = payment.DiscountPercent,
            Currency = payment.Currency,
            CheckoutUrl = payment.CheckoutUrl,
            Status = payment.Status.ToString()
        }, 201);
    }

    public async Task<ServiceResult<VerifyPaymentResponse>> VerifyPaymentAsync(
        Guid requesterId,
        string txRef,
        CancellationToken cancellationToken = default)
    {
        if (txRef.StartsWith("SC-", StringComparison.Ordinal))
        {
            var check = await _dbContext.SeekerAvailabilityChecks
                .FirstOrDefaultAsync(x => x.TxRef == txRef, cancellationToken);
            if (check is null)
                return ServiceResult<VerifyPaymentResponse>.Fail(404, "Not Found", "Seeker availability check payment not found.");
            if (check.SeekerId != requesterId)
                return ServiceResult<VerifyPaymentResponse>.Fail(403, "Forbidden", "You are not authorized to verify this payment.");

            if (check.IsPaid)
            {
                return ServiceResult<VerifyPaymentResponse>.Ok(new VerifyPaymentResponse
                {
                    PaymentId = check.Id,
                    ListingId = check.ListingId,
                    TxRef = check.TxRef,
                    AmountEtb = check.AmountEtb,
                    Currency = check.Currency,
                    Status = "Paid",
                    AlreadyVerified = true
                });
            }

            var scVerify = await _chapa.VerifyAsync(txRef, cancellationToken);
            if (!scVerify.Succeeded || !scVerify.IsPaid || scVerify.Amount != check.AmountEtb)
                return ServiceResult<VerifyPaymentResponse>.Fail(400, "Payment Verification Failed", scVerify.ErrorMessage ?? "Payment could not be verified.");

            check.IsPaid = true;
            check.Status = SeekerCheckStatus.PendingAssignment;
            check.UpdatedAtUtc = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);

            return ServiceResult<VerifyPaymentResponse>.Ok(new VerifyPaymentResponse
            {
                PaymentId = check.Id,
                ListingId = check.ListingId,
                TxRef = check.TxRef,
                AmountEtb = check.AmountEtb,
                Currency = check.Currency,
                Status = "Paid",
                AlreadyVerified = false
            });
        }

        var payment = await _dbContext.ListingPayments
            .Include(x => x.Listing)
            .FirstOrDefaultAsync(x => x.TxRef == txRef, cancellationToken);

        if (payment is null)
            return ServiceResult<VerifyPaymentResponse>.Fail(404, "Not Found", "Payment record not found.");
        if (payment.OwnerId != requesterId)
            return ServiceResult<VerifyPaymentResponse>.Fail(403, "Forbidden", "You are not authorized to verify this payment.");

        // Idempotent: never double-count an already Paid transaction.
        if (payment.Status == PaymentStatus.Paid)
        {
            return ServiceResult<VerifyPaymentResponse>.Ok(new VerifyPaymentResponse
            {
                PaymentId = payment.Id,
                ListingId = payment.ListingId,
                TxRef = payment.TxRef,
                AmountEtb = payment.AmountEtb,
                Currency = payment.Currency,
                Status = payment.Status.ToString(),
                AlreadyVerified = true
            });
        }

        var verify = await _chapa.VerifyAsync(txRef, cancellationToken);
        if (!verify.Succeeded)
        {
            return ServiceResult<VerifyPaymentResponse>.Fail(502, "Verification Error", verify.ErrorMessage ?? "Could not verify payment. You may retry without paying twice.");
        }

        if (!verify.IsPaid)
        {
            return ServiceResult<VerifyPaymentResponse>.Ok(new VerifyPaymentResponse
            {
                PaymentId = payment.Id,
                ListingId = payment.ListingId,
                TxRef = payment.TxRef,
                AmountEtb = payment.AmountEtb,
                Currency = payment.Currency,
                Status = PaymentStatus.Pending.ToString(),
                AlreadyVerified = false
            });
        }

        // Verify reference, exact amount, and currency server-side.
        if (!string.Equals(verify.TxRef, payment.TxRef, StringComparison.Ordinal) ||
            verify.Amount != payment.AmountEtb ||
            !string.Equals(verify.Currency, payment.Currency, StringComparison.OrdinalIgnoreCase))
        {
            payment.Status = PaymentStatus.Failed;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult<VerifyPaymentResponse>.Fail(400, "Payment Mismatch", "Verified payment details do not match expected reference, amount, or currency.");
        }

        payment.Status = PaymentStatus.Paid;
        payment.VerifiedAtUtc = DateTime.UtcNow;
        payment.Listing.IsPaid = true;
        payment.Listing.PeriodDays = payment.PeriodDays;
        payment.Listing.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<VerifyPaymentResponse>.Ok(new VerifyPaymentResponse
        {
            PaymentId = payment.Id,
            ListingId = payment.ListingId,
            TxRef = payment.TxRef,
            AmountEtb = payment.AmountEtb,
            Currency = payment.Currency,
            Status = payment.Status.ToString(),
            AlreadyVerified = false
        });
    }

    private decimal GetBaseFee(ListingPurpose purpose, int periodDays)
    {
        var section = purpose == ListingPurpose.ForSale ? "Sale" : "Rent";
        var key = $"Fees:{section}:{periodDays}";
        if (decimal.TryParse(_configuration[key], out var configured) && configured > 0)
            return configured;

        return (purpose, periodDays) switch
        {
            (ListingPurpose.ForSale, 30) => 500m,
            (ListingPurpose.ForSale, 60) => 900m,
            (ListingPurpose.ForSale, 90) => 1300m,
            (_, 30) => 200m,
            (_, 60) => 350m,
            (_, 90) => 500m,
            _ => 200m
        };
    }

    private static int CalculateDiscountPercent(int priorPaidDistinctListingsCount)
    {
        // Next listing number = prior + 1
        var nextListingNumber = priorPaidDistinctListingsCount + 1;
        if (nextListingNumber >= 5) return 40;
        if (nextListingNumber >= 2) return 20;
        return 0;
    }
}
