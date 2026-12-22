using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class SeekerChecksController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IChapaPaymentService _chapa;
    private readonly IConfiguration _config;

    public SeekerChecksController(AppDbContext db, IChapaPaymentService chapa, IConfiguration config)
    {
        _db = db;
        _chapa = chapa;
        _config = config;
    }

    [HttpPost("seeker-checks/listings/{listingId:guid}")]
    [Authorize(Policy = "SeekerOnly")]
    public async Task<IActionResult> RequestCheck(Guid listingId, [FromQuery] string? returnUrl, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var seekerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var listing = await _db.Listings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == listingId && x.Status == ListingStatus.Approved, cancellationToken);
        if (listing is null)
            return Problem(title: "Not Found", detail: "Approved listing not found.", statusCode: StatusCodes.Status404NotFound);

        var seeker = await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == seekerId, cancellationToken);
        if (seeker is null)
            return Problem(title: "Not Found", detail: "Seeker account not found.", statusCode: StatusCodes.Status404NotFound);

        var fee = _config.GetValue("Fees:SeekerCheck", 150m);
        var txRef = $"SC-{Guid.NewGuid():N}";
        var now = DateTime.UtcNow;

        var check = new SeekerAvailabilityCheck
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            SeekerId = seekerId,
            TxRef = txRef,
            AmountEtb = fee,
            Currency = "ETB",
            IsPaid = false,
            Status = SeekerCheckStatus.PendingPayment,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        var init = await _chapa.InitializeAsync(
            txRef,
            fee,
            "ETB",
            seeker.Email ?? "seeker@addishousing.example",
            seeker.FullName,
            returnUrl,
            cancellationToken);

        if (!init.Succeeded)
            return Problem(title: "Payment Error", detail: init.ErrorMessage ?? "Could not initialize payment.", statusCode: StatusCodes.Status502BadGateway);

        _db.SeekerAvailabilityChecks.Add(check);
        await _db.SaveChangesAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new
        {
            requestId = check.Id,
            txRef = check.TxRef,
            amountEtb = check.AmountEtb,
            currency = check.Currency,
            checkoutUrl = init.CheckoutUrl
        });
    }

    [HttpGet("seeker-checks/mine")]
    [Authorize(Policy = "SeekerOnly")]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var seekerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var items = await _db.SeekerAvailabilityChecks
            .AsNoTracking()
            .Include(x => x.Listing)
            .Where(x => x.SeekerId == seekerId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new
            {
                x.Id,
                x.ListingId,
                listingTitle = x.Listing.Title,
                x.AmountEtb,
                x.IsPaid,
                status = x.Status.ToString(),
                x.HouseExists,
                x.AvailableNow,
                x.OwnerMet,
                x.PriceConfirmed,
                x.Notes,
                x.CheckedAtUtc,
                x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("admin/seeker-checks")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> AdminList(CancellationToken cancellationToken)
    {
        var items = await _db.SeekerAvailabilityChecks
            .AsNoTracking()
            .Include(x => x.Listing)
            .Include(x => x.Seeker)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new
            {
                x.Id,
                x.ListingId,
                listingTitle = x.Listing.Title,
                seekerName = x.Seeker.FullName,
                x.AmountEtb,
                x.IsPaid,
                status = x.Status.ToString(),
                x.AssignedCheckerId,
                x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpPost("admin/seeker-checks/{id:guid}/assign")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> AssignChecker(Guid id, [FromBody] AssignSeekerCheckerRequest request, CancellationToken cancellationToken)
    {
        var entity = await _db.SeekerAvailabilityChecks.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
            return Problem(title: "Not Found", detail: "Availability check request not found.", statusCode: StatusCodes.Status404NotFound);

        entity.AssignedCheckerId = request.CheckerId;
        entity.Status = SeekerCheckStatus.Assigned;
        entity.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("checker/seeker-checks/{id:guid}/report")]
    [Authorize(Policy = "CheckerOnly")]
    public async Task<IActionResult> SubmitReport(Guid id, [FromBody] SubmitSeekerCheckReportRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var checkerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var entity = await _db.SeekerAvailabilityChecks.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
            return Problem(title: "Not Found", detail: "Availability check request not found.", statusCode: StatusCodes.Status404NotFound);
        if (entity.AssignedCheckerId != checkerId)
            return Problem(title: "Forbidden", detail: "You are not assigned to this check.", statusCode: StatusCodes.Status403Forbidden);

        var now = DateTime.UtcNow;
        if (request.CannotVisit)
        {
            entity.Status = SeekerCheckStatus.RefundNeeded;
            entity.Notes = request.Notes?.Trim();
            entity.UpdatedAtUtc = now;
        }
        else
        {
            entity.HouseExists = request.HouseExists;
            entity.AvailableNow = request.AvailableNow;
            entity.OwnerMet = request.OwnerMet;
            entity.PriceConfirmed = request.PriceConfirmed;
            entity.Notes = request.Notes?.Trim();
            entity.Status = SeekerCheckStatus.Completed;
            entity.CheckedAtUtc = now;
            entity.UpdatedAtUtc = now;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public record AssignSeekerCheckerRequest([Required] Guid CheckerId);

public class SubmitSeekerCheckReportRequest
{
    public bool CannotVisit { get; set; }
    public bool HouseExists { get; set; }
    public bool AvailableNow { get; set; }
    public bool OwnerMet { get; set; }
    public bool PriceConfirmed { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }
}
