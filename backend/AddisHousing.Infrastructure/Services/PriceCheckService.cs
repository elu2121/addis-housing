using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Infrastructure.Services;

public sealed class PriceCheckResultDto
{
    public decimal ProposedPriceEtb { get; set; }
    public decimal? PreviousPriceEtb { get; set; }
    public int ComparisonCount { get; set; }
    public decimal? MedianPriceEtb { get; set; }
    public string ComparisonStatus { get; set; } = string.Empty;
    public decimal HighAboveMedianThresholdPercent { get; set; }
    public decimal RentIncreaseThresholdPercent { get; set; }
    public bool IsAboveMedianWarning { get; set; }
    public bool IsRentIncreaseWarning { get; set; }
    public bool FlaggedForAdmin { get; set; }
    public List<string> Warnings { get; set; } = [];
}

public class PriceCheckService
{
    public const string HighAboveMedianKey = "PriceCheck:HighAboveMedianPercent";
    public const string RentIncreaseKey = "PriceCheck:RentIncreaseWarningPercent";
    public const string RentIncreaseWarningText =
        "For a lease renewal, the increase may exceed the official limit. Please check the current rule.";

    private readonly AppDbContext _db;

    public PriceCheckService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PriceCheckResultDto> CheckAsync(
        Listing listing,
        decimal proposedPrice,
        decimal? previousPublishedPrice = null,
        CancellationToken cancellationToken = default)
    {
        var highSetting = await _db.FeeSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Key == HighAboveMedianKey, cancellationToken);
        var rentSetting = await _db.FeeSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Key == RentIncreaseKey, cancellationToken);

        var highPct = highSetting?.Value ?? 30m;
        var rentPct = rentSetting?.Value ?? 11.5m;

        var now = DateTime.UtcNow;
        var comparablePrices = await _db.Listings
            .AsNoTracking()
            .Where(x => x.Id != listing.Id
                && x.Status == ListingStatus.Approved
                && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now)
                && x.Purpose == listing.Purpose
                && x.NeighborhoodId == listing.NeighborhoodId
                && x.PropertyTypeId == listing.PropertyTypeId
                && x.Bedrooms == listing.Bedrooms)
            .Select(x => x.PriceEtb)
            .OrderBy(p => p)
            .ToListAsync(cancellationToken);

        var result = new PriceCheckResultDto
        {
            ProposedPriceEtb = proposedPrice,
            PreviousPriceEtb = previousPublishedPrice,
            ComparisonCount = comparablePrices.Count,
            HighAboveMedianThresholdPercent = highPct,
            RentIncreaseThresholdPercent = rentPct
        };

        if (comparablePrices.Count < 3)
        {
            result.ComparisonStatus = "Not enough data";
        }
        else
        {
            var median = comparablePrices.Count % 2 == 1
                ? comparablePrices[comparablePrices.Count / 2]
                : Math.Round((comparablePrices[comparablePrices.Count / 2 - 1] + comparablePrices[comparablePrices.Count / 2]) / 2m, 2);

            result.MedianPriceEtb = median;
            result.ComparisonStatus = "OK";

            if (median > 0 && proposedPrice > median * (1m + highPct / 100m))
            {
                result.IsAboveMedianWarning = true;
                result.FlaggedForAdmin = true;
                result.Warnings.Add($"This asking price is more than {highPct}% above the median ({median:N0} ETB) for similar listings. It has been flagged for Admin review.");
            }
        }

        if (listing.Purpose == ListingPurpose.ForRent
            && listing.PriceType == PriceType.PerMonth
            && previousPublishedPrice.HasValue
            && previousPublishedPrice.Value > 0)
        {
            var increasePct = (proposedPrice - previousPublishedPrice.Value) / previousPublishedPrice.Value * 100m;
            if (increasePct > rentPct)
            {
                result.IsRentIncreaseWarning = true;
                result.FlaggedForAdmin = true;
                result.Warnings.Add(RentIncreaseWarningText);
            }
        }

        return result;
    }
}
