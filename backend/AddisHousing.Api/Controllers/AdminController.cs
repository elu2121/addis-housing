using System.Security.Claims;
using AddisHousing.Application.DTOs.Checker;
using AddisHousing.Application.DTOs.Moderation;
using AddisHousing.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = "AdminOnly")]
public class AdminController : ControllerBase
{
    private readonly IAdminModerationService _adminService;
    private readonly ICheckerService _checkerService;
    private readonly AddisHousing.Infrastructure.Persistence.AppDbContext _db;

    public AdminController(
        IAdminModerationService adminService,
        ICheckerService checkerService,
        AddisHousing.Infrastructure.Persistence.AppDbContext db)
    {
        _adminService = adminService;
        _checkerService = checkerService;
        _db = db;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var result = await _adminService.GetDashboardAsync(cancellationToken);
        return Ok(result.Data);
    }

    [HttpGet("listings")]
    public async Task<IActionResult> GetPendingListings(CancellationToken cancellationToken)
    {
        var result = await _adminService.GetPendingListingsAsync(cancellationToken);
        return Ok(result.Data);
    }

    [HttpGet("reports")]
    public async Task<IActionResult> GetOpenReports(CancellationToken cancellationToken)
    {
        var result = await _adminService.GetOpenReportsAsync(cancellationToken);
        return Ok(result.Data);
    }

    [HttpGet("reports/all")]
    public async Task<IActionResult> GetAllReports(CancellationToken cancellationToken)
    {
        var items = await _db.ListingReports
            .AsNoTracking()
            .Include(r => r.Reporter)
            .Include(r => r.Listing).ThenInclude(l => l.Neighborhood)
            .Include(r => r.Listing).ThenInclude(l => l.Owner)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new
            {
                r.Id,
                r.ListingId,
                listingTitle = r.Listing.Title,
                listingPurpose = r.Listing.Purpose.ToString(),
                listingLocation = r.Listing.Neighborhood.NameEn,
                listingStatus = r.Listing.Status.ToString(),
                posterName = r.Listing.Owner.FullName,
                reporterName = r.Reporter.FullName,
                reporterEmail = r.Reporter.Email,
                reporterPhone = r.Reporter.Phone,
                reason = r.Reason.ToString(),
                r.Note,
                status = r.Status.ToString(),
                r.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    public record UpdateReportStatusRequest(string Status, string? Reason);

    [HttpPost("reports/{reportId:guid}/status")]
    public async Task<IActionResult> UpdateReportStatus(
        Guid reportId,
        [FromBody] UpdateReportStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var adminId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        if (!Enum.TryParse<AddisHousing.Domain.Enums.ReportStatus>(request.Status, true, out var newStatus))
            return Problem(title: "Validation Error", detail: "Invalid report status.", statusCode: StatusCodes.Status400BadRequest);

        if (newStatus == AddisHousing.Domain.Enums.ReportStatus.Rejected && string.IsNullOrWhiteSpace(request.Reason))
            return Problem(title: "Validation Error", detail: "A rejection reason is required.", statusCode: StatusCodes.Status400BadRequest);

        var report = await _db.ListingReports.FirstOrDefaultAsync(r => r.Id == reportId, cancellationToken);
        if (report is null)
            return Problem(title: "Not Found", detail: "Complaint not found.", statusCode: StatusCodes.Status404NotFound);

        var oldStatus = report.Status;
        report.Status = newStatus;

        _db.AuditLogs.Add(new AddisHousing.Domain.Entities.AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = adminId,
            Action = "UpdateReportStatus",
            TargetType = nameof(AddisHousing.Domain.Entities.ListingReport),
            TargetId = report.Id.ToString(),
            Reason = $"{oldStatus} -> {newStatus}" + (string.IsNullOrWhiteSpace(request.Reason) ? "" : $". Reason: {request.Reason.Trim()}"),
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(new { id = report.Id, status = report.Status.ToString() });
    }

    [HttpGet("checker-problems")]
    public async Task<IActionResult> GetCheckerProblems(CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var inspections = await _db.ListingInspections
            .AsNoTracking()
            .Include(i => i.Checker).ThenInclude(c => c.Neighborhood)
            .Include(i => i.Listing).ThenInclude(l => l.Neighborhood)
            .OrderByDescending(i => i.CreatedAtUtc)
            .Select(i => new
            {
                i.Id,
                i.CheckerId,
                checkerName = i.Checker.FullName,
                checkerEmail = i.Checker.Email,
                checkerPhone = i.Checker.Phone,
                checkerActive = i.Checker.IsActive,
                checkerArea = i.Checker.Neighborhood != null ? i.Checker.Neighborhood.NameEn : null,
                i.ListingId,
                listingTitle = i.Listing.Title,
                listingPurpose = i.Listing.Purpose.ToString(),
                listingLocation = i.Listing.Neighborhood.NameEn,
                houseNumber = i.Listing.HouseNumber,
                status = i.Status.ToString(),
                visitDate = i.VisitDate.ToString("yyyy-MM-dd"),
                i.Notes,
                i.CreatedAtUtc,
                daysPending = (int)Math.Max(0, (nowUtc - i.CreatedAtUtc).TotalDays)
            })
            .ToListAsync(cancellationToken);

        return Ok(inspections);
    }

    [HttpPost("listings/{listingId:guid}/moderate")]
    public async Task<IActionResult> ModerateListing(
        Guid listingId,
        [FromBody] ModerateListingRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var adminId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await _adminService.ModerateListingAsync(adminId, listingId, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
        }

        return NoContent();
    }

    [HttpPatch("listings/{listingId:guid}/tier")]
    public async Task<IActionResult> AssignTier(
        Guid listingId,
        [FromBody] AssignTierRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var adminId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await _adminService.AssignListingTierAsync(adminId, listingId, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
        }

        return NoContent();
    }

    [HttpPatch("users/{userId:guid}/active")]
    public async Task<IActionResult> SetUserActive(
        Guid userId,
        [FromBody] SetUserActiveRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var adminId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await _adminService.SetUserActiveAsync(adminId, userId, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
        }

        return NoContent();
    }

    [HttpPost("checkers")]
    public async Task<IActionResult> CreateChecker([FromBody] CreateCheckerRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var adminId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _checkerService.CreateCheckerAsync(adminId, request, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return StatusCode(result.StatusCode, new { id = result.Data });
    }

    [HttpPost("listings/{listingId:guid}/assign-checker")]
    public async Task<IActionResult> AssignChecker(
        Guid listingId,
        [FromBody] AssignCheckerRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var adminId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _checkerService.AssignCheckerAsync(adminId, listingId, request, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return NoContent();
    }

    [HttpGet("checkers/workload")]
    public async Task<IActionResult> GetCheckerWorkload(CancellationToken cancellationToken)
    {
        var checkers = await _db.Users
            .Include(u => u.Neighborhood)
            .Where(u => u.IsChecker)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                u.Phone,
                u.IsActive,
                u.NeighborhoodId,
                neighborhoodNameEn = u.Neighborhood != null ? u.Neighborhood.NameEn : null,
                neighborhoodNameAm = u.Neighborhood != null ? u.Neighborhood.NameAm : null,
                openCount = _db.ListingInspections.Count(i => i.CheckerId == u.Id && (i.Status == AddisHousing.Domain.Enums.InspectionStatus.Assigned || i.Status == AddisHousing.Domain.Enums.InspectionStatus.PendingAssignment)),
                completedCount = _db.ListingInspections.Count(i => i.CheckerId == u.Id && i.Status == AddisHousing.Domain.Enums.InspectionStatus.Approved),
                rejectedCount = _db.ListingInspections.Count(i => i.CheckerId == u.Id && i.Status == AddisHousing.Domain.Enums.InspectionStatus.Rejected)
            })
            .ToListAsync(cancellationToken);

        return Ok(checkers);
    }

    public sealed record UpdateCheckerLocationRequest(int? NeighborhoodId);

    [HttpPatch("checkers/{id:guid}/location")]
    public async Task<IActionResult> UpdateCheckerLocation(
        Guid id,
        [FromBody] UpdateCheckerLocationRequest request,
        CancellationToken cancellationToken)
    {
        var checker = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.IsChecker, cancellationToken);
        if (checker is null)
            return Problem(title: "Not Found", detail: "Checker not found.", statusCode: StatusCodes.Status404NotFound);

        if (request.NeighborhoodId.HasValue)
        {
            var exists = await _db.Neighborhoods.AnyAsync(n => n.Id == request.NeighborhoodId.Value, cancellationToken);
            if (!exists)
                return Problem(title: "Validation Error", detail: "Location not found.", statusCode: StatusCodes.Status400BadRequest);
        }

        checker.NeighborhoodId = request.NeighborhoodId;
        await _db.SaveChangesAsync(cancellationToken);
        return Ok(new { id = checker.Id, neighborhoodId = checker.NeighborhoodId });
    }

    public sealed record UpdateCheckerRequest(string FullName, string? Phone, int? NeighborhoodId);

    [HttpPatch("checkers/{id:guid}")]
    public async Task<IActionResult> UpdateChecker(
        Guid id,
        [FromBody] UpdateCheckerRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var adminId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var checker = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.IsChecker, cancellationToken);
        if (checker is null)
            return Problem(title: "Not Found", detail: "Checker not found.", statusCode: StatusCodes.Status404NotFound);

        if (string.IsNullOrWhiteSpace(request.FullName))
            return Problem(title: "Validation Error", detail: "Full name is required.", statusCode: StatusCodes.Status400BadRequest);

        if (request.NeighborhoodId.HasValue)
        {
            var exists = await _db.Neighborhoods.AnyAsync(n => n.Id == request.NeighborhoodId.Value, cancellationToken);
            if (!exists)
                return Problem(title: "Validation Error", detail: "Location not found.", statusCode: StatusCodes.Status400BadRequest);
        }

        checker.FullName = request.FullName.Trim();
        checker.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        checker.NeighborhoodId = request.NeighborhoodId;

        _db.AuditLogs.Add(new AddisHousing.Domain.Entities.AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = adminId,
            Action = "UpdateChecker",
            TargetType = nameof(AddisHousing.Domain.Entities.User),
            TargetId = checker.Id.ToString(),
            Reason = $"Updated checker {checker.FullName}",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(new { id = checker.Id, checker.FullName, checker.Phone, checker.NeighborhoodId });
    }

    [HttpPost("listings/{listingId:guid}/reassign-checker")]
    public async Task<IActionResult> ReassignChecker(
        Guid listingId,
        [FromBody] AssignCheckerRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var adminId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var listing = await _db.Listings.FirstOrDefaultAsync(l => l.Id == listingId, cancellationToken);
        if (listing is null)
            return Problem(title: "Not Found", detail: "Listing not found.", statusCode: StatusCodes.Status404NotFound);

        var oldCheckerId = listing.AssignedCheckerId;
        var newChecker = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.CheckerId && u.IsChecker && u.IsActive, cancellationToken);
        if (newChecker is null)
            return Problem(title: "Not Found", detail: "Active target checker not found.", statusCode: StatusCodes.Status404NotFound);

        if (listing.OwnerId == newChecker.Id)
            return Problem(title: "Validation Error", detail: "Cannot assign a checker to their own listing.", statusCode: StatusCodes.Status400BadRequest);

        var now = DateTime.UtcNow;
        listing.AssignedCheckerId = newChecker.Id;
        listing.InspectionStatus = AddisHousing.Domain.Enums.InspectionStatus.Assigned;
        listing.UpdatedAtUtc = now;

        _db.ListingInspections.Add(new AddisHousing.Domain.Entities.ListingInspection
        {
            Id = Guid.NewGuid(),
            ListingId = listing.Id,
            CheckerId = newChecker.Id,
            VisitDate = DateOnly.FromDateTime(now),
            Status = AddisHousing.Domain.Enums.InspectionStatus.Assigned,
            CreatedAtUtc = now
        });

        _db.AuditLogs.Add(new AddisHousing.Domain.Entities.AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = adminId,
            Action = "ReassignChecker",
            TargetType = nameof(AddisHousing.Domain.Entities.Listing),
            TargetId = listing.Id.ToString(),
            Reason = $"Moved from {oldCheckerId} to {newChecker.FullName}",
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(new { listingId = listing.Id, assignedCheckerId = newChecker.Id });
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
    {
        var users = await _db.Users
            .AsNoTracking()
            .OrderByDescending(u => u.CreatedAtUtc)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                u.Phone,
                u.IsActive,
                u.IsAdmin,
                u.IsChecker,
                u.IsOwner,
                u.IsSeeker,
                verificationStatus = u.VerificationStatus.ToString(),
                u.CreatedAtUtc,
                listingsCount = _db.Listings.Count(l => l.OwnerId == u.Id)
            })
            .ToListAsync(cancellationToken);

        return Ok(users);
    }

    [HttpGet("users/{userId:guid}")]
    public async Task<IActionResult> GetUserDetail(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                u.Phone,
                u.IsActive,
                u.IsAdmin,
                u.IsChecker,
                u.IsOwner,
                u.IsSeeker,
                verificationStatus = u.VerificationStatus.ToString(),
                u.CreatedAtUtc
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
            return Problem(title: "Not Found", detail: "User not found.", statusCode: StatusCodes.Status404NotFound);

        var listings = await _db.Listings
            .AsNoTracking()
            .Include(l => l.Neighborhood)
            .Where(l => l.OwnerId == userId)
            .OrderByDescending(l => l.CreatedAtUtc)
            .Select(l => new
            {
                l.Id,
                l.Title,
                neighborhood = l.Neighborhood.NameEn,
                status = l.Status.ToString(),
                purpose = l.Purpose.ToString(),
                l.PriceEtb
            })
            .ToListAsync(cancellationToken);

        return Ok(new { user, listings });
    }

    [HttpPost("users/{userId:guid}/toggle-active")]
    public async Task<IActionResult> ToggleUserActive(Guid userId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var adminId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        if (userId == adminId)
            return Problem(title: "Validation Error", detail: "Admins cannot deactivate their own account.", statusCode: StatusCodes.Status400BadRequest);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
            return Problem(title: "Not Found", detail: "User not found.", statusCode: StatusCodes.Status404NotFound);

        user.IsActive = !user.IsActive;

        _db.AuditLogs.Add(new AddisHousing.Domain.Entities.AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = adminId,
            Action = "UpdateUserStatus",
            TargetType = nameof(AddisHousing.Domain.Entities.User),
            TargetId = user.Id.ToString(),
            Reason = user.IsActive ? "Activated user account" : "Deactivated user account",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(new { id = user.Id, isActive = user.IsActive });
    }

    [HttpGet("listings/{listingId:guid}/eligible-checkers")]
    public async Task<IActionResult> GetEligibleCheckers(Guid listingId, CancellationToken cancellationToken)
    {
        var listing = await _db.Listings
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == listingId, cancellationToken);
        if (listing is null)
            return Problem(title: "Not Found", detail: "Listing not found.", statusCode: StatusCodes.Status404NotFound);

        var nearbyIds = await _db.NearbyNeighborhoods
            .AsNoTracking()
            .Where(n => n.NeighborhoodId == listing.NeighborhoodId)
            .Select(n => n.NearbyNeighborhoodId)
            .ToListAsync(cancellationToken);

        var activeCheckers = await _db.Users
            .AsNoTracking()
            .Include(u => u.Neighborhood)
            .Where(u => u.IsChecker && u.IsActive && u.Id != listing.OwnerId)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                u.Phone,
                u.IsActive,
                u.NeighborhoodId,
                neighborhoodNameEn = u.Neighborhood != null ? u.Neighborhood.NameEn : null,
                neighborhoodNameAm = u.Neighborhood != null ? u.Neighborhood.NameAm : null,
                openCount = _db.ListingInspections.Count(i => i.CheckerId == u.Id && (i.Status == AddisHousing.Domain.Enums.InspectionStatus.Assigned || i.Status == AddisHousing.Domain.Enums.InspectionStatus.PendingAssignment)),
                completedCount = _db.ListingInspections.Count(i => i.CheckerId == u.Id && i.Status == AddisHousing.Domain.Enums.InspectionStatus.Approved),
                rejectedCount = _db.ListingInspections.Count(i => i.CheckerId == u.Id && i.Status == AddisHousing.Domain.Enums.InspectionStatus.Rejected)
            })
            .ToListAsync(cancellationToken);

        var exact = activeCheckers
            .Where(c => c.NeighborhoodId == listing.NeighborhoodId)
            .OrderBy(c => c.openCount)
            .ToList();

        var nearby = exact.Count == 0
            ? activeCheckers
                .Where(c => c.NeighborhoodId.HasValue && nearbyIds.Contains(c.NeighborhoodId.Value))
                .OrderBy(c => c.openCount)
                .ToList()
            : [];

        return Ok(new { exactLocationCheckers = exact, nearbyLocationCheckers = nearby });
    }

    [HttpPost("checkers/{id:guid}/toggle-active")]
    public async Task<IActionResult> ToggleCheckerActive(Guid id, CancellationToken cancellationToken)
    {
        var checker = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.IsChecker, cancellationToken);
        if (checker is null)
            return Problem(title: "Not Found", detail: "Checker not found.", statusCode: StatusCodes.Status404NotFound);

        checker.IsActive = !checker.IsActive;
        await _db.SaveChangesAsync(cancellationToken);
        return Ok(new { id = checker.Id, isActive = checker.IsActive });
    }

    [HttpPost("checkers/{id:guid}/reset-password")]
    public async Task<IActionResult> ResetCheckerPassword(
        Guid id,
        [FromServices] IPasswordHasherService passwordHasher,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var adminId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var checker = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.IsChecker, cancellationToken);
        if (checker is null)
            return Problem(title: "Not Found", detail: "Checker not found.", statusCode: StatusCodes.Status404NotFound);

        // Cryptographically secure temporary password (12 chars, mixed classes)
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "!@#$%*";
        const string all = upper + lower + digits + symbols;

        var chars = new char[12];
        chars[0] = upper[System.Security.Cryptography.RandomNumberGenerator.GetInt32(upper.Length)];
        chars[1] = lower[System.Security.Cryptography.RandomNumberGenerator.GetInt32(lower.Length)];
        chars[2] = digits[System.Security.Cryptography.RandomNumberGenerator.GetInt32(digits.Length)];
        chars[3] = symbols[System.Security.Cryptography.RandomNumberGenerator.GetInt32(symbols.Length)];
        for (var i = 4; i < chars.Length; i++)
            chars[i] = all[System.Security.Cryptography.RandomNumberGenerator.GetInt32(all.Length)];

        var tempPassword = new string(chars);
        checker.PasswordHash = passwordHasher.HashPassword(checker, tempPassword);

        _db.AuditLogs.Add(new AddisHousing.Domain.Entities.AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = adminId,
            Action = "ResetCheckerPassword",
            TargetType = nameof(AddisHousing.Domain.Entities.User),
            TargetId = checker.Id.ToString(),
            Reason = "Admin reset checker password",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(new { temporaryPassword = tempPassword });
    }

    [HttpGet("checkers/{id:guid}/assignments")]
    public async Task<IActionResult> GetCheckerAssignments(Guid id, CancellationToken cancellationToken)
    {
        var checker = await _db.Users
            .AsNoTracking()
            .Include(u => u.Neighborhood)
            .FirstOrDefaultAsync(u => u.Id == id && u.IsChecker, cancellationToken);
        if (checker is null)
            return Problem(title: "Not Found", detail: "Checker not found.", statusCode: StatusCodes.Status404NotFound);

        var inspections = await _db.ListingInspections
            .AsNoTracking()
            .Include(i => i.Listing)
            .ThenInclude(l => l.Neighborhood)
            .Where(i => i.CheckerId == id)
            .OrderByDescending(i => i.CreatedAtUtc)
            .Select(i => new
            {
                listingId = i.ListingId,
                title = i.Listing.Title,
                neighborhood = i.Listing.Neighborhood.NameEn,
                status = i.Status.ToString(),
                visitDate = i.VisitDate
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            checker.Id,
            checker.FullName,
            checker.Email,
            checker.Phone,
            checker.IsActive,
            neighborhoodNameEn = checker.Neighborhood != null ? checker.Neighborhood.NameEn : null,
            neighborhoodNameAm = checker.Neighborhood != null ? checker.Neighborhood.NameAm : null,
            openCount = inspections.Count(i => i.status == "Assigned" || i.status == "PendingAssignment"),
            completedCount = inspections.Count(i => i.status == "Approved"),
            rejectedCount = inspections.Count(i => i.status == "Rejected"),
            assignments = inspections
        });
    }

    [HttpPatch("users/{userId:guid}/trusted-org")]
    public async Task<IActionResult> SetTrustedOrganization(
        Guid userId,
        [FromBody] SetTrustedOrgRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var adminId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
            return Problem(title: "Not Found", detail: "User not found.", statusCode: StatusCodes.Status404NotFound);

        if (string.IsNullOrWhiteSpace(request.Reason))
            return Problem(title: "Validation Error", detail: "Reason is required.", statusCode: StatusCodes.Status400BadRequest);

        var now = DateTime.UtcNow;
        user.IsTrustedOrganization = request.IsTrustedOrganization;
        user.TrustedOrgName = request.IsTrustedOrganization ? request.OrganizationName?.Trim() : null;
        user.TrustedOrgApprovedByAdminId = request.IsTrustedOrganization ? adminId : null;
        user.TrustedOrgApprovedAtUtc = request.IsTrustedOrganization ? now : null;
        user.TrustedOrgApprovalReason = request.Reason.Trim();

        _db.AuditLogs.Add(new AddisHousing.Domain.Entities.AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = adminId,
            Action = request.IsTrustedOrganization ? "GrantTrustedOrganization" : "RevokeTrustedOrganization",
            TargetType = "User",
            TargetId = userId.ToString(),
            Reason = request.Reason.Trim(),
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public record SetTrustedOrgRequest(bool IsTrustedOrganization, string? OrganizationName, string Reason);
