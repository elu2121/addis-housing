using AddisHousing.Application.DTOs.Moderation;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Infrastructure.Services;

public class VerificationService : IVerificationService
{
    private readonly AppDbContext _dbContext;
    private readonly LocalPhotoStorage _photoStorage;

    public VerificationService(AppDbContext dbContext, LocalPhotoStorage photoStorage)
    {
        _dbContext = dbContext;
        _photoStorage = photoStorage;
    }

    public async Task<ServiceResult<VerificationStatusDto>> SubmitAsync(
        Guid userId,
        SubmitVerificationRequest request,
        PhotoUploadFile frontPhoto,
        PhotoUploadFile? backPhoto,
        CancellationToken cancellationToken = default)
    {
        var photosToValidate = backPhoto is null
            ? new List<PhotoUploadFile> { frontPhoto }
            : new List<PhotoUploadFile> { frontPhoto, backPhoto };

        var photoError = LocalPhotoStorage.ValidatePhotos(photosToValidate);
        if (photoError is not null)
        {
            return ServiceResult<VerificationStatusDto>.Fail(400, "Validation Error", photoError);
        }

        var user = await _dbContext.Users.FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return ServiceResult<VerificationStatusDto>.Fail(401, "Unauthorized", "User not found or inactive.");
        }

        if (user.VerificationStatus == VerificationStatus.Pending)
        {
            return ServiceResult<VerificationStatusDto>.Fail(409, "Conflict", "A verification request is already pending.");
        }

        var submissionId = Guid.NewGuid();
        var frontPath = await _photoStorage.SaveVerificationPhotoAsync(submissionId, "front", frontPhoto, cancellationToken);
        string? backPath = backPhoto is not null
            ? await _photoStorage.SaveVerificationPhotoAsync(submissionId, "back", backPhoto, cancellationToken)
            : null;

        var submission = new VerificationSubmission
        {
            Id = submissionId,
            UserId = userId,
            DocumentType = request.DocumentType,
            FrontPhotoPath = frontPath,
            BackPhotoPath = backPath,
            Status = VerificationStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        };

        user.VerificationStatus = VerificationStatus.Pending;

        _dbContext.VerificationSubmissions.Add(submission);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<VerificationStatusDto>.Ok(new VerificationStatusDto
        {
            SubmissionId = submission.Id,
            Status = submission.Status.ToString(),
            DocumentType = submission.DocumentType.ToString(),
            CreatedAtUtc = submission.CreatedAtUtc
        }, 201);
    }

    public async Task<ServiceResult<VerificationStatusDto>> GetMyStatusAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null)
        {
            return ServiceResult<VerificationStatusDto>.Fail(404, "Not Found", "User not found.");
        }

        var latest = await _dbContext.VerificationSubmissions
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        return ServiceResult<VerificationStatusDto>.Ok(new VerificationStatusDto
        {
            SubmissionId = latest?.Id,
            Status = user.VerificationStatus.ToString(),
            DocumentType = latest?.DocumentType.ToString(),
            RejectionReason = latest?.RejectionReason,
            ReviewedAtUtc = latest?.ReviewedAtUtc,
            CreatedAtUtc = latest?.CreatedAtUtc
        });
    }

    public async Task<ServiceResult<(Stream Stream, string ContentType)>> GetDocumentPhotoAsync(
        Guid submissionId,
        string side,
        Guid requesterUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var submission = await _dbContext.VerificationSubmissions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == submissionId, cancellationToken);

        if (submission is null)
        {
            return ServiceResult<(Stream, string)>.Fail(404, "Not Found", "Verification submission not found.");
        }

        // SR-05 / NFR-SEC-03: Only document owner or Admin may access ID photos.
        if (!isAdmin && submission.UserId != requesterUserId)
        {
            return ServiceResult<(Stream, string)>.Fail(403, "Forbidden", "You are not authorized to access this verification document.");
        }

        var path = side.Equals("back", StringComparison.OrdinalIgnoreCase)
            ? submission.BackPhotoPath
            : submission.FrontPhotoPath;

        if (string.IsNullOrWhiteSpace(path))
        {
            return ServiceResult<(Stream, string)>.Fail(404, "Not Found", "Document photo not found.");
        }

        var (stream, contentType) = _photoStorage.OpenVerificationRead(path);
        if (stream is null || contentType is null)
        {
            return ServiceResult<(Stream, string)>.Fail(404, "Not Found", "Document photo file not found.");
        }

        // Audit-log every access (FR-VER-05 / NFR-SEC-03).
        _dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = requesterUserId,
            Action = $"ViewVerificationPhoto:{side.ToLowerInvariant()}",
            TargetType = nameof(VerificationSubmission),
            TargetId = submissionId.ToString(),
            CreatedAtUtc = DateTime.UtcNow
        });
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<(Stream, string)>.Ok((stream, contentType));
    }
}
