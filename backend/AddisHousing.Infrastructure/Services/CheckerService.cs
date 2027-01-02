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

        var normalizedPhone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        if (normalizedPhone is not null && await _dbContext.Users.AnyAsync(x => x.Phone == normalizedPhone, cancellationToken))
            return ServiceResult<Guid>.Fail(409, "Conflict", "Phone number is already in use.");

        if (request.NeighborhoodId.HasValue &&
            !await _dbContext.Neighborhoods.AnyAsync(n => n.Id == request.NeighborhoodId.Value && n.IsActive, cancellationToken))
            return ServiceResult<Guid>.Fail(400, "Validation Error", "Selected location was not found.");

        var now = DateTime.UtcNow;
        var checker = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = normalizedPhone,
            IsSeeker = false,
            IsOwner = false,
            IsAdmin = false,
            IsChecker = true,
            IsEmailVerified = true,
            IsPhoneVerified = true,
            VerificationStatus = VerificationStatus.Verified,
            PreferredLanguage = "en",
            IsActive = true,
            NeighborhoodId = request.NeighborhoodId,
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
        var listing = await _dbContext.Listings
            .Include(x => x.Owner)
            .FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);
        if (listing is null)
            return ServiceResult<bool>.Fail(404, "Not Found", "Listing not found.");

        if (!listing.IsPaid)
            return ServiceResult<bool>.Fail(400, "Payment Required", "Unpaid listings cannot be assigned a checker.");

        if (!listing.Owner.IsTrustedOrganization && listing.RegistryStatus != RegistryStatus.Match)
            return ServiceResult<bool>.Fail(400, "Registry Match Required", "A checker can only be assigned after a Registry Match (or for Trusted Organizations).");

        if (listing.AssignedCheckerId.HasValue && listing.InspectionStatus == InspectionStatus.Assigned)
            return ServiceResult<bool>.Fail(409, "Already Assigned", "This listing already has an assigned checker.");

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

        _dbContext.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = checker.Id,
            Type = "CheckerAssigned",
            ParametersJson = System.Text.Json.JsonSerializer.Serialize(new
            {
                listingId,
                listingTitle = listing.Title,
                isExpress = listing.IsExpress,
                deadlineUtc = listing.ExpressInspectionDeadlineUtc
            }),
            LinkUrl = "/checker",
            IsRead = false,
            CreatedAtUtc = now
        });

        if (!listing.Owner.IsTrustedOrganization)
        {
            _dbContext.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = listing.OwnerId,
                Type = "CheckerAssignedToOwner",
                ParametersJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    listingId,
                    listingTitle = listing.Title,
                    messageEn = "A checker has been assigned to visit your house. Please be available and cooperate.",
                    messageAm = "Checker ተመድቧል። ቤትዎን ለማየት ይመጣል፤ እባክዎ ይተባበሩት።"
                }),
                LinkUrl = "/owner/listings",
                IsRead = false,
                CreatedAtUtc = now
            });
        }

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
            .Include(x => x.Listing).ThenInclude(l => l.Owner)
            .Where(x => x.CheckerId == checkerId)
            .OrderByDescending(x => x.Listing.IsExpress)
            .ThenByDescending(x => x.CreatedAtUtc)
            .Select(x => new CheckerAssignmentDto
            {
                InspectionId = x.Id,
                ListingId = x.ListingId,
                ListingTitle = x.Listing.Title,
                Neighborhood = x.Listing.Neighborhood.NameEn,
                Purpose = x.Listing.Purpose.ToString(),
                PriceEtb = x.Listing.PriceEtb,
                AreaSqm = x.Listing.AreaSqm,
                Status = x.Status.ToString(),
                PosterType = x.Listing.PosterType.ToString(),
                OwnerName = x.Listing.Owner.FullName,
                OwnerPhone = x.Listing.Owner.Phone,
                IsExpress = x.Listing.IsExpress,
                ExpressInspectionDeadlineUtc = x.Listing.ExpressInspectionDeadlineUtc,
                AssignedAtUtc = x.CreatedAtUtc,
                InspectedAtUtc = x.InspectedAtUtc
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
        var listing = await _dbContext.Listings
            .Include(x => x.Owner)
            .FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);
        if (listing is null)
            return ServiceResult<bool>.Fail(404, "Not Found", "Listing not found.");

        if (listing.OwnerId == checkerId)
            return ServiceResult<bool>.Fail(403, "Forbidden", "A checker cannot inspect their own listing.");

        if (listing.AssignedCheckerId != checkerId)
            return ServiceResult<bool>.Fail(403, "Forbidden", "You are not assigned to inspect this listing.");

        if (request.CorrectedPriceEtb.HasValue)
            return ServiceResult<bool>.Fail(400, "Forbidden Edit", "Checkers cannot edit listing price. Reject the inspection with a reason instead.");

        if (!request.Approve && string.IsNullOrWhiteSpace(request.RejectionReason))
            return ServiceResult<bool>.Fail(400, "Validation Error", "Rejection reason is required when rejecting an inspection.");

        if (request.Approve && !request.PriceConfirmed)
            return ServiceResult<bool>.Fail(400, "Validation Error", "If the price does not match, reject the inspection with a reason instead of approving.");

        if (request.Approve && listing.PosterType == PosterType.Agent
            && (!request.EnteredHouseConfirmed || !request.PhotosMatchConfirmed))
            return ServiceResult<bool>.Fail(400, "Validation Error", "For agent-posted listings, confirm you entered the house and that photos match the house before approving.");

        if (request.CorrectedAreaSqm.HasValue)
        {
            if (request.CorrectedAreaSqm.Value <= 0)
                return ServiceResult<bool>.Fail(400, "Validation Error", "Corrected area in square meters must be greater than 0.");
            if (string.IsNullOrWhiteSpace(request.CorrectionReason))
                return ServiceResult<bool>.Fail(400, "Validation Error", "A reason is required when correcting area.");
        }

        var inspection = await _dbContext.ListingInspections
            .Where(x => x.ListingId == listingId && x.CheckerId == checkerId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (inspection is null)
            return ServiceResult<bool>.Fail(404, "Not Found", "Inspection assignment not found.");

        var now = DateTime.UtcNow;
        var areaChanged = request.CorrectedAreaSqm.HasValue && request.CorrectedAreaSqm.Value != listing.AreaSqm;
        if (areaChanged)
        {
            var oldArea = listing.AreaSqm;
            var newArea = request.CorrectedAreaSqm!.Value;
            inspection.OldAreaSqm = oldArea;
            inspection.NewAreaSqm = newArea;
            inspection.CorrectionReason = request.CorrectionReason!.Trim();
            listing.AreaSqm = newArea;

            _dbContext.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                ActorUserId = checkerId,
                Action = "CheckerCorrectedArea",
                TargetType = nameof(Listing),
                TargetId = listingId.ToString(),
                Reason = $"Area {oldArea} -> {newArea} sqm. Reason: {inspection.CorrectionReason}",
                CreatedAtUtc = now
            });

            _dbContext.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = listing.OwnerId,
                Type = "CheckerCorrectedListing",
                ParametersJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    listingId,
                    listingTitle = listing.Title,
                    field = "AreaSqm",
                    oldValue = oldArea,
                    newValue = newArea,
                    reason = inspection.CorrectionReason
                }),
                LinkUrl = $"/owner/listings/{listingId}/edit",
                IsRead = false,
                CreatedAtUtc = now
            });
        }

        var wasAvailable = !listing.IsHiddenForUnconfirmedAvailability;
        if (wasAvailable != request.AvailabilityConfirmed)
        {
            inspection.OldAvailabilityConfirmed = wasAvailable;
            inspection.NewAvailabilityConfirmed = request.AvailabilityConfirmed;
            listing.IsHiddenForUnconfirmedAvailability = !request.AvailabilityConfirmed;

            _dbContext.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                ActorUserId = checkerId,
                Action = "CheckerCorrectedAvailability",
                TargetType = nameof(Listing),
                TargetId = listingId.ToString(),
                Reason = $"Availability {wasAvailable} -> {request.AvailabilityConfirmed}. Reason: {request.CorrectionReason ?? request.RejectionReason ?? request.Notes}",
                CreatedAtUtc = now
            });

            _dbContext.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = listing.OwnerId,
                Type = "CheckerCorrectedListing",
                ParametersJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    listingId,
                    listingTitle = listing.Title,
                    field = "Availability",
                    oldValue = wasAvailable,
                    newValue = request.AvailabilityConfirmed,
                    reason = request.CorrectionReason ?? request.RejectionReason ?? request.Notes
                }),
                LinkUrl = $"/owner/listings/{listingId}/edit",
                IsRead = false,
                CreatedAtUtc = now
            });
        }
        else
        {
            inspection.OldAvailabilityConfirmed = wasAvailable;
            inspection.NewAvailabilityConfirmed = request.AvailabilityConfirmed;
        }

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

        if (!request.Approve)
        {
            listing.RejectionReason = inspection.RejectionReason;
            listing.RejectedAtUtc = now;
            listing.ResubmitDeadlineUtc = now.AddDays(10);
            _dbContext.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = listing.OwnerId,
                Type = "InspectionRejected",
                ParametersJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    listingId,
                    listingTitle = listing.Title,
                    reason = inspection.RejectionReason,
                    resubmitDeadlineUtc = listing.ResubmitDeadlineUtc
                }),
                LinkUrl = $"/owner/listings/{listingId}/edit",
                IsRead = false,
                CreatedAtUtc = now
            });
        }
        else
        {
            listing.RejectionReason = null;
        }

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
