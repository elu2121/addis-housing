using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/admin/analytics")]
[Authorize(Policy = "AdminOnly")]
public class AdminAnalyticsController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromServices] AppDbContext db,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null,
        [FromQuery] ListingPurpose? purpose = null,
        CancellationToken cancellationToken = default)
    {
        var query = db.Listings.AsNoTracking().Include(x => x.Neighborhood).AsQueryable();
        if (from.HasValue)
            query = query.Where(x => x.CreatedAtUtc >= from.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        if (to.HasValue)
            query = query.Where(x => x.CreatedAtUtc <= to.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc));
        if (purpose.HasValue)
            query = query.Where(x => x.Purpose == purpose.Value);

        var listings = await query.ToListAsync(cancellationToken);

        var byStatus = listings
            .GroupBy(x => x.Status.ToString())
            .Select(g => new { status = g.Key, count = g.Count() })
            .OrderByDescending(x => x.count)
            .ToList();

        var byNeighborhood = listings
            .GroupBy(x => new { x.Neighborhood.NameEn, x.Neighborhood.NameAm })
            .Select(g => new { nameEn = g.Key.NameEn, nameAm = g.Key.NameAm, count = g.Count() })
            .OrderByDescending(x => x.count)
            .ToList();

        var prices = listings.Select(x => x.PriceEtb).OrderBy(p => p).ToList();
        decimal? avgPrice = prices.Count > 0 ? Math.Round(prices.Average(), 2) : null;
        decimal? medianPrice = prices.Count == 0
            ? null
            : prices.Count % 2 == 1
                ? prices[prices.Count / 2]
                : Math.Round((prices[prices.Count / 2 - 1] + prices[prices.Count / 2]) / 2m, 2);

        var payQuery = db.ListingPayments.AsNoTracking().Where(p => p.Status == PaymentStatus.Paid);
        if (from.HasValue)
            payQuery = payQuery.Where(p => p.CreatedAtUtc >= from.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        if (to.HasValue)
            payQuery = payQuery.Where(p => p.CreatedAtUtc <= to.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc));

        var feeIncomeEtb = await payQuery.SumAsync(p => (decimal?)p.AmountEtb, cancellationToken) ?? 0m;

        return Ok(new
        {
            totalListings = listings.Count,
            postingFeeIncomeEtb = feeIncomeEtb,
            paymentLabel = "Test payments",
            averagePriceEtb = avgPrice,
            medianPriceEtb = medianPrice,
            byStatus,
            byNeighborhood
        });
    }
}
