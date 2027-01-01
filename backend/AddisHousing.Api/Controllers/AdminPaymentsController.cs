using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/admin/payments")]
[Authorize(Policy = "AdminOnly")]
public class AdminPaymentsController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromServices] AppDbContext db,
        [FromQuery] PaymentStatus? status = null,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null,
        CancellationToken cancellationToken = default)
    {
        var query = db.ListingPayments
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.Listing)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);
        if (from.HasValue)
            query = query.Where(p => p.CreatedAtUtc >= from.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        if (to.HasValue)
            query = query.Where(p => p.CreatedAtUtc <= to.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc));

        var items = await query
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new
            {
                p.Id,
                p.TxRef,
                OwnerName = p.Owner.FullName,
                OwnerEmail = p.Owner.Email,
                OwnerPhone = p.Owner.Phone,
                ListingTitle = p.Listing.Title,
                PropertyType = p.Listing.Purpose.ToString(),
                p.AmountEtb,
                p.Currency,
                Status = p.Status.ToString(),
                p.PeriodDays,
                p.IsRenewal,
                PaymentLabel = "Test payment",
                p.CreatedAtUtc,
                p.VerifiedAtUtc
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }
}
