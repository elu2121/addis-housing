using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Api.Controllers;

public sealed class NewListingPriceCheckRequest
{
    public ListingPurpose Purpose { get; set; }
    public PriceType PriceType { get; set; } = PriceType.PerMonth;
    public int NeighborhoodId { get; set; }
    public int PropertyTypeId { get; set; }
    public int Bedrooms { get; set; }
    public decimal ProposedPrice { get; set; }
}

[ApiController]
[Route("api")]
[Authorize]
public class PriceCheckController : ControllerBase
{
    private readonly PriceCheckService _service;

    public PriceCheckController(PriceCheckService service)
    {
        _service = service;
    }

    [HttpGet("listings/{id:guid}/price-check")]
    public async Task<IActionResult> Check(
        [FromServices] AppDbContext db,
        Guid id,
        [FromQuery] decimal? proposedPrice = null,
        CancellationToken cancellationToken = default)
    {
        var listing = await db.Listings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (listing is null) return NotFound();

        var price = proposedPrice ?? listing.PriceEtb;
        var prev = listing.ApprovedAtUtc.HasValue ? listing.PriceEtb : (decimal?)null;
        var result = await _service.CheckAsync(listing, price, prev, cancellationToken);
        return Ok(result);
    }

    [HttpPost("listings/price-check")]
    public async Task<IActionResult> CheckNew(
        [FromBody] NewListingPriceCheckRequest request,
        CancellationToken cancellationToken = default)
    {
        var dummy = new Listing
        {
            Id = Guid.Empty,
            Purpose = request.Purpose,
            PriceType = request.PriceType,
            NeighborhoodId = request.NeighborhoodId,
            PropertyTypeId = request.PropertyTypeId,
            Bedrooms = request.Bedrooms,
            PriceEtb = request.ProposedPrice
        };
        var result = await _service.CheckAsync(dummy, request.ProposedPrice, null, cancellationToken);
        return Ok(result);
    }

    [HttpGet("admin/price-flags")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> GetFlags(
        [FromServices] AppDbContext db,
        CancellationToken cancellationToken = default)
    {
        var reviewedIds = await db.AuditLogs.AsNoTracking()
            .Where(a => a.Action == "PriceFlagReviewed")
            .Select(a => a.TargetId)
            .ToListAsync(cancellationToken);

        var rawFlags = await db.AuditLogs.AsNoTracking()
            .Where(a => a.Action == "PriceFlagged" && !reviewedIds.Contains(a.TargetId))
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var listingIds = rawFlags
            .Select(f => Guid.TryParse(f.TargetId, out var g) ? g : Guid.Empty)
            .Where(g => g != Guid.Empty)
            .Distinct()
            .ToList();

        var listingMap = await db.Listings.AsNoTracking()
            .Include(l => l.Owner)
            .Where(l => listingIds.Contains(l.Id))
            .ToDictionaryAsync(l => l.Id.ToString(), cancellationToken);

        var flags = rawFlags.Select(a =>
        {
            listingMap.TryGetValue(a.TargetId, out var listing);
            decimal? oldPrice = null, newPrice = null, median = null;
            var reasonText = a.Reason ?? string.Empty;
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(reasonText);
                var root = doc.RootElement;
                if (root.TryGetProperty("oldPrice", out var op) && op.ValueKind == System.Text.Json.JsonValueKind.Number) oldPrice = op.GetDecimal();
                if (root.TryGetProperty("newPrice", out var np) && np.ValueKind == System.Text.Json.JsonValueKind.Number) newPrice = np.GetDecimal();
                if (root.TryGetProperty("median", out var md) && md.ValueKind == System.Text.Json.JsonValueKind.Number) median = md.GetDecimal();
                if (root.TryGetProperty("reason", out var rs)) reasonText = rs.GetString() ?? string.Empty;
            }
            catch { }

            return new
            {
                a.Id,
                ListingId = a.TargetId,
                ListingTitle = listing?.Title ?? a.TargetId,
                OwnerName = listing?.Owner?.FullName ?? "—",
                OldPrice = oldPrice,
                NewPrice = newPrice ?? listing?.PriceEtb,
                Median = median,
                Reason = reasonText,
                a.CreatedAtUtc
            };
        }).ToList();

        return Ok(flags);
    }

    [HttpPost("admin/price-flags/{listingId:guid}/review")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> MarkReviewed(
        [FromServices] AppDbContext db,
        Guid listingId,
        CancellationToken cancellationToken = default)
    {
        Guid.TryParse(User.FindFirst("sub")?.Value, out var adminId);
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = adminId,
            Action = "PriceFlagReviewed",
            TargetType = "Listing",
            TargetId = listingId.ToString(),
            Reason = "Reviewed by Admin",
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { reviewed = true });
    }
}
