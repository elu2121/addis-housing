using System.Security.Claims;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Api.Controllers;

public sealed class RentAgreementRequest
{
    public Guid ListingId { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public string OwnerAddress { get; set; } = string.Empty;
    public string TenantName { get; set; } = string.Empty;
    public string TenantAddress { get; set; } = string.Empty;
    public string HouseAddress { get; set; } = string.Empty;
    public string HouseCondition { get; set; } = string.Empty;
    public decimal MonthlyRentEtb { get; set; }
    public DateOnly StartDate { get; set; }
    public int DurationMonths { get; set; }
    public decimal AdvancePaymentEtb { get; set; }
    public string? ExtraTerms { get; set; }
}

public sealed class ShortTermAgreementRequest
{
    public Guid StayRequestId { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string HouseAddress { get; set; } = string.Empty;
    public decimal PricePerUnitEtb { get; set; }
    public string PriceUnit { get; set; } = "PerDay";
    public string? HouseRules { get; set; }
}

[ApiController]
[Route("api/agreements")]
[Authorize]
public class AgreementsController : ControllerBase
{
    public const string DisclaimerEn = "Draft only. Not legal advice and not a registered agreement.";
    public const string DisclaimerAm = "ረቂቅ ብቻ ነው፤ የሕግ ምክር ወይም የተመዘገበ ውል አይደለም።";

    [HttpPost("rent")]
    public async Task<IActionResult> GenerateRent(
        [FromServices] AppDbContext db,
        [FromBody] RentAgreementRequest req,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();

        var listing = await db.Listings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == req.ListingId, cancellationToken);
        if (listing is null) return NotFound();
        if (listing.Purpose == ListingPurpose.ForSale)
            return Problem(title: "Not Supported", detail: "Agreements are not available for sale listings.", statusCode: 400);

        var isOwner = listing.OwnerId == userId;
        var isShortlisted = await db.Inquiries.AsNoTracking()
            .AnyAsync(i => i.ListingId == listing.Id && i.SeekerId == userId
                && (i.Status == InquiryStatus.Shortlisted || i.Status == InquiryStatus.Selected), cancellationToken);
        if (!isOwner && !isShortlisted)
            return Problem(title: "Forbidden", detail: "Only the listing owner or a shortlisted seeker can generate this agreement.", statusCode: 403);

        if (string.IsNullOrWhiteSpace(req.OwnerName) || string.IsNullOrWhiteSpace(req.TenantName)
            || string.IsNullOrWhiteSpace(req.OwnerAddress) || string.IsNullOrWhiteSpace(req.TenantAddress)
            || string.IsNullOrWhiteSpace(req.HouseAddress) || string.IsNullOrWhiteSpace(req.HouseCondition))
            return Problem(title: "Validation Error", detail: "Party names, addresses, house address and condition are required.", statusCode: 400);
        if (req.MonthlyRentEtb <= 0)
            return Problem(title: "Validation Error", detail: "Monthly rent must be greater than 0.", statusCode: 400);
        if (req.DurationMonths < 24)
            return Problem(title: "Validation Error", detail: "Long-term rent duration must be at least 24 months.", statusCode: 400);
        if (req.AdvancePaymentEtb < 0 || req.AdvancePaymentEtb > req.MonthlyRentEtb * 2m)
            return Problem(title: "Validation Error", detail: "Advance payment cannot exceed 2 months' rent.", statusCode: 400);

        return Ok(new
        {
            type = "LongTermRent",
            disclaimerEn = DisclaimerEn,
            disclaimerAm = DisclaimerAm,
            req.OwnerName,
            req.OwnerAddress,
            req.TenantName,
            req.TenantAddress,
            req.HouseAddress,
            req.HouseCondition,
            req.MonthlyRentEtb,
            req.StartDate,
            req.DurationMonths,
            req.AdvancePaymentEtb,
            req.ExtraTerms,
            clauses = new[]
            {
                "Rent must be paid by bank transfer or legal electronic payment.",
                "This agreement must be registered at the woreda housing office."
            },
            signatureLines = new[] { "Owner Signature", "Tenant Signature", "Witness 1 Signature", "Witness 2 Signature" }
        });
    }

    [HttpPost("short-term")]
    public async Task<IActionResult> GenerateShortTerm(
        [FromServices] AppDbContext db,
        [FromBody] ShortTermAgreementRequest req,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();

        var stay = await db.StayRequests.AsNoTracking()
            .Include(x => x.Listing)
            .FirstOrDefaultAsync(x => x.Id == req.StayRequestId, cancellationToken);
        if (stay is null) return NotFound();
        if (stay.Status != StayRequestStatus.Accepted)
            return Problem(title: "Invalid State", detail: "Agreement is available only after the stay request is Accepted.", statusCode: 400);
        if (stay.Listing.OwnerId != userId && stay.SeekerId != userId)
            return Problem(title: "Forbidden", detail: "Only the listing owner or the accepted guest can generate this agreement.", statusCode: 403);

        if (string.IsNullOrWhiteSpace(req.OwnerName) || string.IsNullOrWhiteSpace(req.GuestName) || string.IsNullOrWhiteSpace(req.HouseAddress))
            return Problem(title: "Validation Error", detail: "Owner name, guest name, and house address are required.", statusCode: 400);
        if (req.PricePerUnitEtb <= 0)
            return Problem(title: "Validation Error", detail: "Price must be greater than 0.", statusCode: 400);

        var nights = stay.CheckOut.DayNumber - stay.CheckIn.DayNumber;
        var units = string.Equals(req.PriceUnit, "PerWeek", StringComparison.OrdinalIgnoreCase)
            ? Math.Ceiling(nights / 7m)
            : nights;
        var totalEtb = Math.Round(req.PricePerUnitEtb * units, 2);

        return Ok(new
        {
            type = "ShortTermStay",
            disclaimerEn = DisclaimerEn,
            disclaimerAm = DisclaimerAm,
            req.OwnerName,
            req.GuestName,
            req.HouseAddress,
            stay.CheckIn,
            stay.CheckOut,
            stay.People,
            req.PricePerUnitEtb,
            req.PriceUnit,
            totalEtb,
            req.HouseRules,
            signatureLines = new[] { "Owner Signature", "Guest Signature", "Witness 1 Signature", "Witness 2 Signature" }
        });
    }
}
