using AddisHousing.Application.DTOs.Moderation;

namespace AddisHousing.Application.Interfaces;

public interface IVerificationService
{
    Task<ServiceResult<VerificationStatusDto>> SubmitAsync(
        Guid userId,
        SubmitVerificationRequest request,
        PhotoUploadFile frontPhoto,
        PhotoUploadFile? backPhoto,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<VerificationStatusDto>> GetMyStatusAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<(Stream Stream, string ContentType)>> GetDocumentPhotoAsync(
        Guid submissionId,
        string side, // "front" or "back"
        Guid requesterUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}

public interface IAdminModerationService
{
    Task<ServiceResult<AdminDashboardDto>> GetDashboardAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<List<AdminListingQueueItemDto>>> GetPendingListingsAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<List<AdminVerificationQueueItemDto>>> GetPendingVerificationsAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<List<AdminReportQueueItemDto>>> GetOpenReportsAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> ReviewVerificationAsync(
        Guid adminId,
        Guid submissionId,
        ReviewVerificationRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> ModerateListingAsync(
        Guid adminId,
        Guid listingId,
        ModerateListingRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> AssignListingTierAsync(
        Guid adminId,
        Guid listingId,
        AssignTierRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> SetUserActiveAsync(
        Guid adminId,
        Guid targetUserId,
        SetUserActiveRequest request,
        CancellationToken cancellationToken = default);
}
