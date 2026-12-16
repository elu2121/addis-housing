using AddisHousing.Application.DTOs.Inquiries;
using AddisHousing.Application.DTOs.Listings;

namespace AddisHousing.Application.Interfaces;

public interface IInquiryService
{
    Task<ServiceResult<SeekerInquiryDto>> SubmitAsync(Guid seekerId, CreateInquiryRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<List<SeekerInquiryDto>>> GetMyInquiriesAsync(Guid seekerId, CancellationToken cancellationToken = default);
    Task<ServiceResult<List<OwnerInquiryDto>>> GetListingInquiriesForOwnerAsync(Guid ownerId, Guid listingId, CancellationToken cancellationToken = default);
    Task<ServiceResult<OwnerInquiryDto>> UpdateStatusAsync(Guid ownerId, Guid inquiryId, UpdateInquiryStatusRequest request, CancellationToken cancellationToken = default);
}

public interface IFavoriteService
{
    Task<ServiceResult<bool>> AddAsync(Guid userId, Guid listingId, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> RemoveAsync(Guid userId, Guid listingId, CancellationToken cancellationToken = default);
    Task<ServiceResult<List<ListingSummaryDto>>> GetMyFavoritesAsync(Guid userId, CancellationToken cancellationToken = default);
}
