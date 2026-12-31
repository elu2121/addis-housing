using AddisHousing.Application.DTOs.Listings;

namespace AddisHousing.Application.Interfaces;

public record PhotoUploadFile(string FileName, string ContentType, long Length, Stream Content);

public interface IListingsService
{
    Task<ServiceResult<List<ReferenceItemDto>>> GetPropertyTypesAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<List<ReferenceItemDto>>> GetNeighborhoodsAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<List<ReferenceItemDto>>> GetFacilitiesAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<List<ListingSummaryDto>>> GetOwnerListingsAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ListingDetailDto>> GetOwnerListingDetailAsync(
        Guid ownerId,
        Guid listingId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ListingDetailDto>> CreateListingAsync(
        Guid ownerId,
        CreateListingRequest request,
        IReadOnlyList<PhotoUploadFile> photos,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ListingDetailDto>> UpdateListingAsync(
        Guid ownerId,
        Guid listingId,
        UpdateListingRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ListingDetailDto>> AddPhotosAsync(
        Guid ownerId,
        Guid listingId,
        IReadOnlyList<PhotoUploadFile> photos,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ListingDetailDto>> DeletePhotoAsync(
        Guid ownerId,
        Guid listingId,
        Guid photoId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ListingDetailDto>> ResubmitListingAsync(
        Guid ownerId,
        Guid listingId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ListingDetailDto>> SetLifecycleStatusAsync(
        Guid ownerId,
        Guid listingId,
        UpdateListingStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<List<ListingSummaryDto>>> SearchApprovedAsync(
        ListingSearchQuery query,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ListingDetailDto>> GetApprovedDetailAsync(
        Guid listingId,
        bool isAuthenticated,
        CancellationToken cancellationToken = default);

    Task<(Stream? Stream, string? ContentType)> GetPhotoAsync(
        Guid listingId,
        Guid photoId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> ReportListingAsync(
        Guid reporterId,
        Guid listingId,
        AddisHousing.Application.DTOs.Moderation.ReportListingRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ListingDetailDto>> ConfirmAvailabilityAsync(
        Guid ownerId,
        Guid listingId,
        CancellationToken cancellationToken = default);
}
