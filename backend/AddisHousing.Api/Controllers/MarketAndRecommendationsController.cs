using System.Security.Claims;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api")]
public class MarketAndRecommendationsController : ControllerBase
{
    [HttpGet("market")]
    [AllowAnonymous]
    public async Task<IActionResult> GetMarket(
        [FromServices] AppDbContext db,
        [FromQuery] ListingPurpose? purpose = null,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var q = db.Listings.AsNoTracking()
            .Include(x => x.Neighborhood)
            .Where(x => x.Status == ListingStatus.Approved && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now));

        if (purpose.HasValue)
            q = q.Where(x => x.Purpose == purpose.Value);

        var items = await q.ToListAsync(cancellationToken);

        var groups = items
            .GroupBy(x => new { x.Neighborhood.NameEn, x.Neighborhood.NameAm, Purpose = x.Purpose.ToString(), x.Bedrooms })
            .Select(g =>
            {
                var prices = g.Select(x => x.PriceEtb).OrderBy(p => p).ToList();
                var enough = prices.Count >= 3;
                decimal? avg = enough ? Math.Round(prices.Average(), 2) : null;
                decimal? med = !enough
                    ? null
                    : prices.Count % 2 == 1
                        ? prices[prices.Count / 2]
                        : Math.Round((prices[prices.Count / 2 - 1] + prices[prices.Count / 2]) / 2m, 2);

                return new
                {
                    neighborhoodEn = g.Key.NameEn,
                    neighborhoodAm = g.Key.NameAm,
                    purpose = g.Key.Purpose,
                    bedrooms = g.Key.Bedrooms,
                    count = prices.Count,
                    status = enough ? "OK" : "Not enough data",
                    averagePriceEtb = avg,
                    medianPriceEtb = med
                };
            })
            .OrderBy(x => x.neighborhoodEn)
            .ThenBy(x => x.purpose)
            .ThenBy(x => x.bedrooms)
            .ToList();

        return Ok(groups);
    }

public sealed class RecommendationRequest
{
    public decimal? MonthlyIncome { get; set; }
    public decimal IncomePercent { get; set; } = 30m;
}

    [HttpPost("seeker/recommendations")]
    [Authorize(Policy = "SeekerOnly")]
    public async Task<IActionResult> GetRecommendations(
        [FromServices] AppDbContext db,
        [FromBody] RecommendationRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var seekerId))
            return Unauthorized();

        var monthlyIncome = request?.MonthlyIncome;
        var pct = request is { IncomePercent: > 0 and <= 100 } ? request.IncomePercent : 30m;

        var need = await db.HousingNeeds.AsNoTracking()
            .Include(x => x.Neighborhoods)
            .Where(x => x.SeekerId == seekerId && x.IsActive)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var suggestedMaxRent = monthlyIncome.HasValue && monthlyIncome.Value > 0
            ? Math.Round(monthlyIncome.Value * (pct / 100m), 2)
            : (decimal?)null;

        var now = DateTime.UtcNow;
        var listings = await db.Listings.AsNoTracking()
            .Include(x => x.Neighborhood)
            .Include(x => x.PropertyType)
            .Where(x => x.Status == ListingStatus.Approved && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now))
            .ToListAsync(cancellationToken);

        var prefNeighborhoodIds = need?.Neighborhoods.Select(n => n.NeighborhoodId).ToHashSet() ?? [];

        var ranked = listings.Select(l =>
        {
            var reasons = new List<string>();
            var score = 0;

            if (need != null && l.Purpose == need.Purpose) { score += 3; reasons.Add("Matches your purpose"); }
            if (need != null && prefNeighborhoodIds.Contains(l.NeighborhoodId)) { score += 3; reasons.Add($"In your preferred area ({l.Neighborhood.NameEn})"); }
            if (need?.MinBedrooms != null && l.Bedrooms >= need.MinBedrooms.Value) { score += 2; reasons.Add($"Has {l.Bedrooms} bedrooms"); }
            if (need?.MaxBudgetEtb != null && l.PriceEtb <= need.MaxBudgetEtb.Value) { score += 2; reasons.Add("Within your saved budget"); }
            if (suggestedMaxRent.HasValue && l.Purpose == ListingPurpose.ForRent && l.PriceEtb <= suggestedMaxRent.Value)
            {
                score += 2;
                reasons.Add($"Within 30% of your private income ({suggestedMaxRent.Value:N0} ETB)");
            }

            return new
            {
                l.Id,
                l.Title,
                purpose = l.Purpose.ToString(),
                neighborhoodEn = l.Neighborhood.NameEn,
                neighborhoodAm = l.Neighborhood.NameAm,
                l.PriceEtb,
                l.Bedrooms,
                score,
                reasons
            };
        })
        .Where(x => x.score > 0 || need == null)
        .OrderByDescending(x => x.score)
        .Take(20)
        .ToList();

        return Ok(new { hasHousingNeed = need != null, suggestedMaxRentEtb = suggestedMaxRent, items = ranked });
    }
}
