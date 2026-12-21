using AddisHousing.Application.DTOs.Checker;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Infrastructure.Services;

public class CheckerService : ICheckerService
{
    private readonly AppDbContext _dbContext;
    private readonly IPasswordHasherService _passwordHasher;

    public CheckerService(AppDbContext dbContext, IPasswordHasherService passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public async Task<ServiceResult<Guid>> CreateCheckerAsync(
        Guid adminId,
        CreateCheckerRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _dbContext.Users.AnyAsync(x => x.Email != null && x.Email.ToLower() == email, cancellationToken))
            return ServiceResult<Guid>.Fail(409, "Conflict", "Email is already in use.");

        var now = DateTime.UtcNow;
        var checker = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            IsSeeker = false,
            IsOwner = false,
            IsAdmin = false,
            IsChecker = true,
            IsEmailVerified = true,
            IsPhoneVerified = true,
            VerificationStatus = VerificationStatus.Verified,
            PreferredLanguage = "en",
            IsActive = true,
            CreatedAtUtc = now
        };
        checker.PasswordHash = _passwordHasher.HashPassword(checker, request.Password);

        _dbContext.Users.Add(checker);
        _dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = adminId,
            Action = "CreateChecker",
            TargetType = nameof(User),
            TargetId = checker.Id.ToString(),
            CreatedAtUtc = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<Guid>.Ok(checker.Id, 201);
    }

    public async Task<ServiceResult<bool>> AssignCheckerAsync(
        Guid adminId,
        Guid listingId,
        AssignCheckerRequest request,
        CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings.FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);
        if (listing is null)
            return ServiceResult<bool>.Fail(404, "Not Found", "Listing not found.");

        var checker = await _dbContext.Users.FirstOrDefaultAsync(x => x.Id == request.CheckerId && x.IsChecker && x.IsActive, cancellationToken);
        if (checker is null)
            return ServiceResult<bool>.Fail(404, "Not Found", "Active checker account not found.");

        // A checker cannot inspect their own listing.
        if (listing.OwnerId == checker.Id)
            return ServiceResult<bool>.Fail(400, "Validation Error", "A checker cannot be assigned to inspect their own listing.");

        var now = DateTime.UtcNow;
        listing.AssignedCheckerId = checker.Id;
        listing.InspectionStatus = InspectionStatus.Assigned;
        listing.UpdatedAtUtc = now;

        _dbContext.ListingInspections.Add(new ListingInspection
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            CheckerId = checker.Id,
            VisitDate = DateOnly.FromDateTime(now),
            Status = InspectionStatus.Assigned,
            CreatedAtUtc = now
        });

        _dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = adminId,
            Action = "AssignChecker",
            TargetType = nameof(Listing),
            TargetId = listingId.ToString(),
            Reason = checker.FullName,
            CreatedAtUtc = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Ok(true);
    }

    public async Task<ServiceResult<List<CheckerAssignmentDto>>> GetMyAssignmentsAsync(
        Guid checkerId,
        CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.ListingInspections
            .AsNoTracking()
            .Include(x => x.Listing).ThenInclude(l => l.Neighborhood)
            .Where(x => x.CheckerId == checkerId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new CheckerAssignmentDto
            {
                InspectionId = x.Id,
                ListingId = x.ListingId,
                ListingTitle = x.Listing.Title,
                Neighborhood = x.Listing.Neighborhood.NameEn,
                Purpose = x.Listing.Purpose.ToString(),
                PriceEtb = x.Listing.PriceEtb,
                Status = x.Status.ToString(),
                AssignedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<List<CheckerAssignmentDto>>.Ok(items);
    }

    public async Task<ServiceResult<bool>> SubmitInspectionAsync(
        Guid checkerId,
        Guid listingId,
        SubmitInspectionRequest request,
        CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings.FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);
        if (listing is null)
            return ServiceResult<bool>.Fail(404, "Not Found", "Listing not found.");

        if (listing.OwnerId == checkerId)
            return ServiceResult<bool>.Fail(403, "Forbidden", "A checker cannot inspect their own listing.");

        if (listing.AssignedCheckerId != checkerId)
            return ServiceResult<bool>.Fail(403, "Forbidden", "You are not assigned to inspect this listing.");

        if (!request.Approve && string.IsNullOrWhiteSpace(request.RejectionReason))
            return ServiceResult<bool>.Fail(400, "Validation Error", "Rejection reason is required when rejecting an inspection.");

        var inspection = await _dbContext.ListingInspections
            .Where(x => x.ListingId == listingId && x.CheckerId == checkerId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (inspection is null)
            return ServiceResult<bool>.Fail(404, "Not Found", "Inspection assignment not found.");

        var now = DateTime.UtcNow;
        inspection.VisitDate = request.VisitDate;
        inspection.AvailabilityConfirmed = request.AvailabilityConfirmed;
        inspection.PriceConfirmed = request.PriceConfirmed;
        inspection.RightToTransactConfirmed = request.RightToTransactConfirmed;
        inspection.Notes = request.Notes?.Trim();
        inspection.Status = request.Approve ? InspectionStatus.Approved : InspectionStatus.Rejected;
        inspection.RejectionReason = request.Approve ? null : request.RejectionReason!.Trim();
        inspection.InspectedAtUtc = now;

        listing.InspectionStatus = inspection.Status;
        listing.UpdatedAtUtc = now;

        _dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = checkerId,
            Action = request.Approve ? "InspectionApproved" : "InspectionRejected",
            TargetType = nameof(Listing),
            TargetId = listingId.ToString(),
            Reason = inspection.RejectionReason,
            CreatedAtUtc = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Ok(true);
    }
}
