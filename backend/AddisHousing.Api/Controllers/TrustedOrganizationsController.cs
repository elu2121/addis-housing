using System.Security.Claims;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Api.Controllers;

public sealed class ApplyTrustedOrgRequest
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string ContactPerson { get; set; } = string.Empty;
}

public sealed class TrustedOrgDecisionRequest
{
    public string Reason { get; set; } = string.Empty;
}

[ApiController]
[Route("api")]
[Authorize]
public class TrustedOrganizationsController : ControllerBase
{
    [HttpPost("organizations/apply")]
    public async Task<IActionResult> Apply(
        [FromServices] AppDbContext db,
        [FromBody] ApplyTrustedOrgRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Name))
            return Problem(title: "Validation Error", detail: "Organization name is required.", statusCode: 400);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null) return NotFound();

        user.TrustedOrgName = $"{request.Name.Trim()} ({request.Type.Trim()}) - {request.ContactPerson.Trim()}";
        user.TrustedOrgApprovedAtUtc = null;
        user.TrustedOrgApprovalReason = null;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { applied = true, organizationName = user.TrustedOrgName, isApproved = user.IsTrustedOrganization });
    }

    [HttpGet("organizations/my-application")]
    public async Task<IActionResult> MyApplication(
        [FromServices] AppDbContext db,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null) return NotFound();

        var status = user.IsTrustedOrganization
            ? "Approved"
            : (user.TrustedOrgName == null ? "None" : (user.TrustedOrgApprovedAtUtc.HasValue ? "Rejected" : "Pending"));

        return Ok(new
        {
            hasApplied = user.TrustedOrgName != null,
            organizationName = user.TrustedOrgName,
            status,
            reason = user.TrustedOrgApprovalReason,
            decidedAtUtc = user.TrustedOrgApprovedAtUtc
        });
    }

    [HttpGet("admin/organizations")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> ListApplications(
        [FromServices] AppDbContext db,
        CancellationToken cancellationToken)
    {
        var items = await db.Users
            .AsNoTracking()
            .Where(u => u.TrustedOrgName != null)
            .OrderByDescending(u => u.TrustedOrgApprovedAtUtc ?? u.CreatedAtUtc)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                u.TrustedOrgName,
                u.IsTrustedOrganization,
                Status = u.IsTrustedOrganization
                    ? "Approved"
                    : (u.TrustedOrgApprovedAtUtc.HasValue ? "Rejected" : "Pending"),
                u.TrustedOrgApprovalReason,
                u.TrustedOrgApprovedAtUtc
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpPost("admin/organizations/{userId:guid}/approve")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Approve(
        [FromServices] AppDbContext db,
        Guid userId,
        [FromBody] TrustedOrgDecisionRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var adminId))
            return Unauthorized();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null) return NotFound();

        user.IsTrustedOrganization = true;
        user.TrustedOrgApprovedByAdminId = adminId;
        user.TrustedOrgApprovedAtUtc = DateTime.UtcNow;
        user.TrustedOrgApprovalReason = request.Reason?.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { userId = user.Id, isTrustedOrganization = true });
    }

    [HttpPost("admin/organizations/{userId:guid}/reject")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Reject(
        [FromServices] AppDbContext db,
        Guid userId,
        [FromBody] TrustedOrgDecisionRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var adminId))
            return Unauthorized();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null) return NotFound();

        user.IsTrustedOrganization = false;
        user.TrustedOrgApprovedByAdminId = adminId;
        user.TrustedOrgApprovedAtUtc = DateTime.UtcNow;
        user.TrustedOrgApprovalReason = request.Reason?.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { userId = user.Id, isTrustedOrganization = false });
    }

    [HttpGet("organizations/group-matches")]
    public async Task<IActionResult> GroupMatches(
        [FromServices] AppDbContext db,
        [FromQuery] int people = 1,
        [FromQuery] DateOnly? checkIn = null,
        [FromQuery] DateOnly? checkOut = null,
        [FromQuery] decimal? budgetPerPerson = null,
        [FromQuery] int? neighborhoodId = null,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null || !user.IsTrustedOrganization)
            return Problem(title: "Forbidden", detail: "Only Admin-approved organizations can search group matches.", statusCode: 403);

        var now = DateTime.UtcNow;
        var q = db.Listings.AsNoTracking()
            .Where(x => x.Status == ListingStatus.Approved
                && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now)
                && (x.IsDorm || x.PriceType == PriceType.PerDay || x.PriceType == PriceType.PerWeek));

        if (neighborhoodId.HasValue && neighborhoodId.Value > 0)
            q = q.Where(x => x.NeighborhoodId == neighborhoodId.Value);
        if (checkIn.HasValue)
            q = q.Where(x => x.AvailableFrom <= checkIn.Value);
        if (checkOut.HasValue)
            q = q.Where(x => x.AvailableUntil == null || x.AvailableUntil >= checkOut.Value);
        if (people > 0)
            q = q.Where(x => (x.IsDorm ? (x.DormTotalBeds ?? x.Capacity) : x.Capacity) >= people);
        if (budgetPerPerson.HasValue && budgetPerPerson.Value > 0)
            q = q.Where(x => (x.IsDorm && x.DormPricePerBed.HasValue ? x.DormPricePerBed.Value : x.PriceEtb) <= budgetPerPerson.Value);

        var items = await q.Select(x => new
        {
            x.Id,
            x.Title,
            x.IsDorm,
            Capacity = x.IsDorm ? (x.DormTotalBeds ?? x.Capacity) : x.Capacity,
            PricePerPerson = x.IsDorm && x.DormPricePerBed.HasValue ? x.DormPricePerBed.Value : x.PriceEtb,
            x.AvailableFrom,
            x.AvailableUntil
        }).ToListAsync(cancellationToken);

        return Ok(items);
    }
}
