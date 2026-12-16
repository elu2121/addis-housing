using AddisHousing.Application.DTOs.Matching;

namespace AddisHousing.Application.Interfaces;

public interface IHousingNeedService
{
    Task<ServiceResult<List<HousingNeedDto>>> GetMyNeedsAsync(Guid seekerId, CancellationToken cancellationToken = default);
    Task<ServiceResult<HousingNeedDto>> CreateAsync(Guid seekerId, UpsertHousingNeedRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<HousingNeedDto>> UpdateAsync(Guid seekerId, Guid needId, UpsertHousingNeedRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<HousingNeedDto>> SetActiveAsync(Guid seekerId, Guid needId, bool isActive, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> DeleteAsync(Guid seekerId, Guid needId, CancellationToken cancellationToken = default);
}

public interface IMatchingService
{
    Task<int> MatchForHousingNeedAsync(Guid housingNeedId, CancellationToken cancellationToken = default);
    Task<int> MatchForListingAsync(Guid listingId, CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task<ServiceResult<List<MatchAlertDto>>> GetMyMatchAlertsAsync(Guid seekerId, CancellationToken cancellationToken = default);
    Task<ServiceResult<List<NotificationDto>>> GetMyNotificationsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> MarkNotificationReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> MarkAllNotificationsReadAsync(Guid userId, CancellationToken cancellationToken = default);
}
