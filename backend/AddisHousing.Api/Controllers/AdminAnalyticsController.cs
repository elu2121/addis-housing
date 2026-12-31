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

    [HttpGet("periods")]
    public async Task<IActionResult> GetPeriods(
        [FromServices] AppDbContext db,
        [FromQuery] string groupBy = "monthly",
        CancellationToken cancellationToken = default)
    {
        var weekly = string.Equals(groupBy, "weekly", StringComparison.OrdinalIgnoreCase);

        static string PeriodKey(DateTime dt, bool isWeekly)
        {
            if (!isWeekly) return dt.ToString("yyyy-MM");
            var cal = System.Globalization.CultureInfo.InvariantCulture.Calendar;
            var week = cal.GetWeekOfYear(dt, System.Globalization.CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
            return $"{dt.Year}-W{week:00}";
        }

        var listings = await db.Listings
            .AsNoTracking()
            .Select(x => new { x.Id, x.Purpose, x.CreatedAtUtc })
            .ToListAsync(cancellationToken);

        var purposeById = listings.ToDictionary(x => x.Id.ToString(), x => x.Purpose);

        var rejectionActions = new[] { "InspectionRejected", "RegistryRejected", "RejectListing", "ListingRejected", "Reject" };
        var rejectionLogs = await db.AuditLogs
            .AsNoTracking()
            .Where(a => rejectionActions.Contains(a.Action))
            .Select(a => new { a.TargetId, a.CreatedAtUtc })
            .ToListAsync(cancellationToken);

        var payments = await db.ListingPayments
            .AsNoTracking()
            .Where(p => p.Status == PaymentStatus.Paid)
            .Select(p => new { p.ListingId, p.AmountEtb, p.CreatedAtUtc })
            .ToListAsync(cancellationToken);

        var periods = new SortedDictionary<string, (int RentP, int RentR, decimal RentI, int SaleP, int SaleR, decimal SaleI, int ShortP, int ShortR, decimal ShortI)>();

        void Ensure(string k)
        {
            if (!periods.ContainsKey(k))
                periods[k] = (0, 0, 0m, 0, 0, 0m, 0, 0, 0m);
        }

        foreach (var l in listings)
        {
            var k = PeriodKey(l.CreatedAtUtc, weekly);
            Ensure(k);
            var cur = periods[k];
            if (l.Purpose == ListingPurpose.ForRent) cur.RentP++;
            else if (l.Purpose == ListingPurpose.ForSale) cur.SaleP++;
            else cur.ShortP++;
            periods[k] = cur;
        }

        foreach (var r in rejectionLogs)
        {
            if (!purposeById.TryGetValue(r.TargetId, out var purpose)) continue;
            var k = PeriodKey(r.CreatedAtUtc, weekly);
            Ensure(k);
            var cur = periods[k];
            if (purpose == ListingPurpose.ForRent) cur.RentR++;
            else if (purpose == ListingPurpose.ForSale) cur.SaleR++;
            else cur.ShortR++;
            periods[k] = cur;
        }

        foreach (var p in payments)
        {
            if (!purposeById.TryGetValue(p.ListingId.ToString(), out var purpose)) continue;
            var k = PeriodKey(p.CreatedAtUtc, weekly);
            Ensure(k);
            var cur = periods[k];
            if (purpose == ListingPurpose.ForRent) cur.RentI += p.AmountEtb;
            else if (purpose == ListingPurpose.ForSale) cur.SaleI += p.AmountEtb;
            else cur.ShortI += p.AmountEtb;
            periods[k] = cur;
        }

        var rows = periods.Select(kv => new
        {
            period = kv.Key,
            rentPosted = kv.Value.RentP,
            rentRejected = kv.Value.RentR,
            rentIncomeEtb = kv.Value.RentI,
            salePosted = kv.Value.SaleP,
            saleRejected = kv.Value.SaleR,
            saleIncomeEtb = kv.Value.SaleI,
            shortTermPosted = kv.Value.ShortP,
            shortTermRejected = kv.Value.ShortR,
            shortTermIncomeEtb = kv.Value.ShortI,
            totalPosted = kv.Value.RentP + kv.Value.SaleP + kv.Value.ShortP,
            totalRejected = kv.Value.RentR + kv.Value.SaleR + kv.Value.ShortR,
            totalIncomeEtb = kv.Value.RentI + kv.Value.SaleI + kv.Value.ShortI
        }).ToList();

        return Ok(new { groupBy = weekly ? "weekly" : "monthly", incomeLabel = "Demo income", rows });
    }
}
