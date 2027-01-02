using AddisHousing.Application.DTOs.Moderation;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AddisHousing.Infrastructure.Services;

public class AdminModerationService : IAdminModerationService
{
    private readonly AppDbContext _dbContext;
    private readonly IMatchingService? _matchingService;
    private readonly ILogger<AdminModerationService>? _logger;

    public AdminModerationService(
        AppDbContext dbContext,
        IMatchingService? matchingService = null,
        ILogger<AdminModerationService>? logger = null)
    {
        _dbContext = dbContext;
        _matchingService = matchingService;
        _logger = logger;
    }

    public async Task<ServiceResult<AdminDashboardDto>> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var dto = new AdminDashboardDto
        {
            PendingListingsCount = await _dbContext.Listings.CountAsync(x => x.Status == ListingStatus.Pending, cancellationToken),
            SuspendedListingsCount = await _dbContext.Listings.CountAsync(x => x.Status == ListingStatus.Suspended, cancellationToken),
            PendingVerificationsCount = await _dbContext.VerificationSubmissions.CountAsync(x => x.Status == VerificationStatus.Pending, cancellationToken),
            OpenReportsCount = await _dbContext.ListingReports.CountAsync(x => x.Status == ReportStatus.Open, cancellationToken),
            PendingRegistryChecksCount = await _dbContext.Listings.CountAsync(x => x.IsPaid && x.RegistryStatus == RegistryStatus.None && x.Status == ListingStatus.Pending, cancellationToken),
            WaitingForCheckerAssignmentCount = await _dbContext.Listings.CountAsync(x => x.IsPaid && x.AssignedCheckerId == null && (x.RegistryStatus == RegistryStatus.Match || x.RegistryStatus == RegistryStatus.SkippedTrustedOrg) && x.Status == ListingStatus.Pending, cancellationToken),
            InspectionsAwaitingApprovalCount = await _dbContext.Listings.CountAsync(x => x.InspectionStatus == InspectionStatus.Approved && x.Status == ListingStatus.Pending, cancellationToken)
        };

        return ServiceResult<AdminDashboardDto>.Ok(dto);
    }

    public async Task<ServiceResult<List<AdminListingQueueItemDto>>> GetPendingListingsAsync(CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.Listings
            .AsNoTracking()
            .Include(x => x.Owner)
            .Where(x => x.Status == ListingStatus.Pending
                || x.Status == ListingStatus.Suspended
                || x.Status == ListingStatus.Approved
                || x.Status == ListingStatus.Rejected)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new AdminListingQueueItemDto
            {
                Id = x.Id,
                Title = x.Title,
                OwnerName = x.Owner.FullName,
                PosterType = x.PosterType.ToString(),
                Status = x.Status.ToString(),
                Tier = x.Tier.ToString(),
                IsPaid = x.IsPaid,
                InspectionStatus = x.InspectionStatus.ToString(),
                AssignedCheckerId = x.AssignedCheckerId,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<List<AdminListingQueueItemDto>>.Ok(items);
    }

    public async Task<ServiceResult<List<AdminVerificationQueueItemDto>>> GetPendingVerificationsAsync(CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.VerificationSubmissions
            .AsNoTracking()
            .Include(x => x.User)
            .Where(x => x.Status == VerificationStatus.Pending)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new AdminVerificationQueueItemDto
            {
                Id = x.Id,
                UserName = x.User.FullName,
                DocumentType = x.DocumentType.ToString(),
                Status = x.Status.ToString(),
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<List<AdminVerificationQueueItemDto>>.Ok(items);
    }

    public async Task<ServiceResult<List<AdminReportQueueItemDto>>> GetOpenReportsAsync(CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.ListingReports
            .AsNoTracking()
            .Include(x => x.Listing)
            .Where(x => x.Status == ReportStatus.Open)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new AdminReportQueueItemDto
            {
                Id = x.Id,
                ListingId = x.ListingId,
                ListingTitle = x.Listing.Title,
                Reason = x.Reason.ToString(),
                Status = x.Status.ToString(),
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<List<AdminReportQueueItemDto>>.Ok(items);
    }

    public async Task<ServiceResult<bool>> ReviewVerificationAsync(
        Guid adminId,
        Guid submissionId,
        ReviewVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var submission = await _dbContext.VerificationSubmissions
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.Id == submissionId, cancellationToken);

        if (submission is null)
        {
            return ServiceResult<bool>.Fail(404, "Not Found", "Verification submission not found.");
        }

        if (!request.Approve && string.IsNullOrWhiteSpace(request.Reason))
        {
            return ServiceResult<bool>.Fail(400, "Validation Error", "Rejection reason is required.");
        }

        var now = DateTime.UtcNow;
        submission.Status = request.Approve ? VerificationStatus.Verified : VerificationStatus.Rejected;
        submission.RejectionReason = request.Approve ? null : request.Reason!.Trim();
        submission.ReviewedByAdminId = adminId;
        submission.ReviewedAtUtc = now;
        submission.User.VerificationStatus = submission.Status;

        _dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = adminId,
            Action = request.Approve ? "ApproveVerification" : "RejectVerification",
            TargetType = nameof(VerificationSubmission),
            TargetId = submissionId.ToString(),
            Reason = submission.RejectionReason,
            CreatedAtUtc = now
        });

        _dbContext.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = submission.UserId,
            Type = request.Approve ? "VerificationApproved" : "VerificationRejected",
            ParametersJson = System.Text.Json.JsonSerializer.Serialize(new
            {
                submissionId = submission.Id,
                status = submission.Status.ToString(),
                reason = submission.RejectionReason
            }),
            LinkUrl = "/verification",
            IsRead = false,
            CreatedAtUtc = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Ok(true);
    }

    public async Task<ServiceResult<bool>> ModerateListingAsync(
        Guid adminId,
        Guid listingId,
        ModerateListingRequest request,
        CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings
            .Include(x => x.Owner)
            .FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);

        if (listing is null)
        {
            return ServiceResult<bool>.Fail(404, "Not Found", "Listing not found.");
        }

        var action = request.Action.Trim().ToLowerInvariant();
        var now = DateTime.UtcNow;

        switch (action)
        {
            case "approve":
                if (!listing.IsPaid)
                {
                    return ServiceResult<bool>.Fail(400, "Payment Required", "Listing fee must be paid and verified before approval.");
                }
                var canSkipInspection = listing.Owner.IsTrustedOrganization && listing.PosterType != PosterType.Agent;
                if (listing.InspectionStatus != InspectionStatus.Approved && !canSkipInspection)
                {
                    return ServiceResult<bool>.Fail(400, "Inspection Required", "Listing must be approved by a checker before Admin approval.");
                }
                listing.Status = ListingStatus.Approved;
                listing.RejectionReason = null;
                listing.ApprovedAtUtc = now;
                listing.ExpiresAtUtc = now.AddDays(listing.PeriodDays > 0 ? listing.PeriodDays : 30);
                listing.ExpiryReminderSentAtUtc = null;
                listing.AvailabilityConfirmedAtUtc = now;
                listing.AvailabilityReminderSentAtUtc = null;
                listing.IsHiddenForUnconfirmedAvailability = false;
                if (listing.IsExpress)
                {
                    listing.ExpressBoostUntilUtc = now.AddDays(3);
                }
                break;

            case "reject":
                if (string.IsNullOrWhiteSpace(request.Reason))
                {
                    return ServiceResult<bool>.Fail(400, "Validation Error", "Rejection reason is required.");
                }
                listing.Status = ListingStatus.Rejected;
                listing.RejectionReason = request.Reason.Trim();
                listing.RejectedAtUtc = now;
                listing.ResubmitDeadlineUtc = now.AddDays(10);
                _dbContext.Notifications.Add(new Notification
                {
                    Id = Guid.NewGuid(),
                    UserId = listing.OwnerId,
                    Type = "ListingRejected",
                    ParametersJson = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        listingId,
                        listingTitle = listing.Title,
                        reason = listing.RejectionReason,
                        resubmitDeadlineUtc = listing.ResubmitDeadlineUtc
                    }),
                    LinkUrl = $"/owner/listings/{listingId}/edit",
                    IsRead = false,
                    CreatedAtUtc = now
                });
                await CloseOpenReportsAsync(listingId, cancellationToken);
                break;

            case "suspend":
                if (string.IsNullOrWhiteSpace(request.Reason))
                {
                    return ServiceResult<bool>.Fail(400, "Validation Error", "Suspension reason is required.");
                }
                listing.Status = ListingStatus.Suspended;
                listing.RejectionReason = request.Reason.Trim();
                break;

            case "restore":
                listing.Status = ListingStatus.Approved;
                listing.RejectionReason = null;
                listing.ApprovedAtUtc ??= now;
                await CloseOpenReportsAsync(listingId, cancellationToken);
                break;

            default:
                return ServiceResult<bool>.Fail(400, "Validation Error", "Action must be Approve, Reject, Suspend, or Restore.");
        }

        listing.UpdatedAtUtc = now;

        _dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = adminId,
            Action = $"ModerateListing:{action}",
            TargetType = nameof(Listing),
            TargetId = listingId.ToString(),
            Reason = request.Reason?.Trim(),
            CreatedAtUtc = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        if ((action == "approve" || action == "restore") && _matchingService is not null)
        {
            try
            {
                await _matchingService.MatchForListingAsync(listingId, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Automatic seeker matching failed after {Action} for listing {ListingId}.", action, listingId);
            }
        }

        return ServiceResult<bool>.Ok(true);
    }

    public async Task<ServiceResult<bool>> AssignListingTierAsync(
        Guid adminId,
        Guid listingId,
        AssignTierRequest request,
        CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings.FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);
        if (listing is null)
        {
            return ServiceResult<bool>.Fail(404, "Not Found", "Listing not found.");
        }

        listing.Tier = request.Tier;
        listing.UpdatedAtUtc = DateTime.UtcNow;

        _dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = adminId,
            Action = $"AssignTier:{request.Tier}",
            TargetType = nameof(Listing),
            TargetId = listingId.ToString(),
            CreatedAtUtc = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Ok(true);
    }

    public async Task<ServiceResult<bool>> SetUserActiveAsync(
        Guid adminId,
        Guid targetUserId,
        SetUserActiveRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(x => x.Id == targetUserId, cancellationToken);
        if (user is null)
        {
            return ServiceResult<bool>.Fail(404, "Not Found", "User not found.");
        }

        user.IsActive = request.IsActive;

        _dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = adminId,
            Action = request.IsActive ? "ActivateUser" : "DeactivateUser",
            TargetType = nameof(User),
            TargetId = targetUserId.ToString(),
            Reason = request.Reason?.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Ok(true);
    }

    private async Task CloseOpenReportsAsync(Guid listingId, CancellationToken cancellationToken)
    {
        var openReports = await _dbContext.ListingReports
            .Where(x => x.ListingId == listingId && x.Status == ReportStatus.Open)
            .ToListAsync(cancellationToken);

        foreach (var report in openReports)
        {
            report.Status = ReportStatus.Closed;
        }
    }
}
