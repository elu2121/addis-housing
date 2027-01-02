using AddisHousing.Application.DTOs.Matching;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AddisHousing.Infrastructure.Services;

public class HousingNeedService : IHousingNeedService
{
    private readonly AppDbContext _dbContext;
    private readonly IMatchingService _matchingService;
    private readonly ILogger<HousingNeedService>? _logger;

    public HousingNeedService(
        AppDbContext dbContext,
        IMatchingService matchingService,
        ILogger<HousingNeedService>? logger = null)
    {
        _dbContext = dbContext;
        _matchingService = matchingService;
        _logger = logger;
    }

    public async Task<ServiceResult<List<HousingNeedDto>>> GetMyNeedsAsync(Guid seekerId, CancellationToken cancellationToken = default)
    {
        var needs = await _dbContext.HousingNeeds
            .AsNoTracking()
            .Include(x => x.PropertyTypes)
            .Include(x => x.Neighborhoods)
            .Include(x => x.Facilities)
            .Where(x => x.SeekerId == seekerId)
            .OrderByDescending(x => x.UpdatedAtUtc)
            .ToListAsync(cancellationToken);

        return ServiceResult<List<HousingNeedDto>>.Ok(needs.Select(MapDto).ToList());
    }

    public async Task<ServiceResult<HousingNeedDto>> CreateAsync(Guid seekerId, UpsertHousingNeedRequest request, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var need = new HousingNeed
        {
            Id = Guid.NewGuid(),
            SeekerId = seekerId,
            Purpose = request.Purpose,
            MinBedrooms = request.MinBedrooms,
            MinBudgetEtb = request.MinBudgetEtb,
            MaxBudgetEtb = request.MaxBudgetEtb,
            MoveInFrom = request.MoveInFrom,
            MoveInUntil = request.MoveInUntil,
            IsActive = request.IsActive,
            IsCompleteForMatching = IsComplete(request),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        foreach (var ptId in request.PropertyTypeIds.Distinct())
            need.PropertyTypes.Add(new HousingNeedPropertyType { HousingNeedId = need.Id, PropertyTypeId = ptId });

        foreach (var nId in request.NeighborhoodIds.Distinct())
            need.Neighborhoods.Add(new HousingNeedNeighborhood { HousingNeedId = need.Id, NeighborhoodId = nId });

        foreach (var f in request.Facilities.DistinctBy(x => x.FacilityId))
            need.Facilities.Add(new HousingNeedFacility { HousingNeedId = need.Id, FacilityId = f.FacilityId, IsRequired = f.IsRequired });

        _dbContext.HousingNeeds.Add(need);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (need.IsActive && need.IsCompleteForMatching)
        {
            try
            {
                await _matchingService.MatchForHousingNeedAsync(need.Id, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Automatic matching failed after HousingNeed {Operation} for need {HousingNeedId} (seeker {SeekerId}).", "create/update/activate", need.Id, seekerId);
            }
        }

        return ServiceResult<HousingNeedDto>.Ok(MapDto(need), 201);
    }

    public async Task<ServiceResult<HousingNeedDto>> UpdateAsync(Guid seekerId, Guid needId, UpsertHousingNeedRequest request, CancellationToken cancellationToken = default)
    {
        var need = await _dbContext.HousingNeeds
            .Include(x => x.PropertyTypes)
            .Include(x => x.Neighborhoods)
            .Include(x => x.Facilities)
            .FirstOrDefaultAsync(x => x.Id == needId, cancellationToken);

        if (need is null)
            return ServiceResult<HousingNeedDto>.Fail(404, "Not Found", "Housing Need not found.");
        if (need.SeekerId != seekerId)
            return ServiceResult<HousingNeedDto>.Fail(403, "Forbidden", "You do not own this Housing Need.");

        need.Purpose = request.Purpose;
        need.MinBedrooms = request.MinBedrooms;
        need.MinBudgetEtb = request.MinBudgetEtb;
        need.MaxBudgetEtb = request.MaxBudgetEtb;
        need.MoveInFrom = request.MoveInFrom;
        need.MoveInUntil = request.MoveInUntil;
        need.IsActive = request.IsActive;
        need.IsCompleteForMatching = IsComplete(request);
        need.UpdatedAtUtc = DateTime.UtcNow;

        need.PropertyTypes.Clear();
        foreach (var ptId in request.PropertyTypeIds.Distinct())
            need.PropertyTypes.Add(new HousingNeedPropertyType { HousingNeedId = need.Id, PropertyTypeId = ptId });

        need.Neighborhoods.Clear();
        foreach (var nId in request.NeighborhoodIds.Distinct())
            need.Neighborhoods.Add(new HousingNeedNeighborhood { HousingNeedId = need.Id, NeighborhoodId = nId });

        need.Facilities.Clear();
        foreach (var f in request.Facilities.DistinctBy(x => x.FacilityId))
            need.Facilities.Add(new HousingNeedFacility { HousingNeedId = need.Id, FacilityId = f.FacilityId, IsRequired = f.IsRequired });

        await _dbContext.SaveChangesAsync(cancellationToken);

        if (need.IsActive && need.IsCompleteForMatching)
        {
            try
            {
                await _matchingService.MatchForHousingNeedAsync(need.Id, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Automatic matching failed after HousingNeed {Operation} for need {HousingNeedId} (seeker {SeekerId}).", "create/update/activate", need.Id, seekerId);
            }
        }

        return ServiceResult<HousingNeedDto>.Ok(MapDto(need));
    }

    public async Task<ServiceResult<HousingNeedDto>> SetActiveAsync(Guid seekerId, Guid needId, bool isActive, CancellationToken cancellationToken = default)
    {
        var need = await _dbContext.HousingNeeds
            .Include(x => x.PropertyTypes)
            .Include(x => x.Neighborhoods)
            .Include(x => x.Facilities)
            .FirstOrDefaultAsync(x => x.Id == needId, cancellationToken);

        if (need is null)
            return ServiceResult<HousingNeedDto>.Fail(404, "Not Found", "Housing Need not found.");
        if (need.SeekerId != seekerId)
            return ServiceResult<HousingNeedDto>.Fail(403, "Forbidden", "You do not own this Housing Need.");

        need.IsActive = isActive;
        need.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (need.IsActive && need.IsCompleteForMatching)
        {
            try
            {
                await _matchingService.MatchForHousingNeedAsync(need.Id, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Automatic matching failed after HousingNeed {Operation} for need {HousingNeedId} (seeker {SeekerId}).", "create/update/activate", need.Id, seekerId);
            }
        }

        return ServiceResult<HousingNeedDto>.Ok(MapDto(need));
    }

    public async Task<ServiceResult<bool>> DeleteAsync(Guid seekerId, Guid needId, CancellationToken cancellationToken = default)
    {
        var need = await _dbContext.HousingNeeds.FirstOrDefaultAsync(x => x.Id == needId, cancellationToken);
        if (need is null)
            return ServiceResult<bool>.Fail(404, "Not Found", "Housing Need not found.");
        if (need.SeekerId != seekerId)
            return ServiceResult<bool>.Fail(403, "Forbidden", "You do not own this Housing Need.");

        _dbContext.HousingNeeds.Remove(need);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Ok(true);
    }

    private static bool IsComplete(UpsertHousingNeedRequest request) =>
        request.Purpose.HasValue &&
        request.NeighborhoodIds.Count > 0 &&
        request.PropertyTypeIds.Count > 0 &&
        request.MaxBudgetEtb is > 0;

    private static HousingNeedDto MapDto(HousingNeed x) => new()
    {
        Id = x.Id,
        Purpose = x.Purpose?.ToString(),
        MinBedrooms = x.MinBedrooms,
        MinBudgetEtb = x.MinBudgetEtb,
        MaxBudgetEtb = x.MaxBudgetEtb,
        MoveInFrom = x.MoveInFrom,
        MoveInUntil = x.MoveInUntil,
        IsActive = x.IsActive,
        IsCompleteForMatching = x.IsCompleteForMatching,
        PropertyTypeIds = x.PropertyTypes.Select(pt => pt.PropertyTypeId).ToList(),
        NeighborhoodIds = x.Neighborhoods.Select(n => n.NeighborhoodId).ToList(),
        Facilities = x.Facilities.Select(f => new FacilityPreferenceDto { FacilityId = f.FacilityId, IsRequired = f.IsRequired }).ToList(),
        CreatedAtUtc = x.CreatedAtUtc,
        UpdatedAtUtc = x.UpdatedAtUtc
    };
}

public class NotificationService : INotificationService
{
    private readonly AppDbContext _dbContext;

    public NotificationService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServiceResult<List<MatchAlertDto>>> GetMyMatchAlertsAsync(Guid seekerId, CancellationToken cancellationToken = default)
    {
        var alerts = await _dbContext.MatchAlerts
            .AsNoTracking()
            .Where(x => x.HousingNeed.SeekerId == seekerId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new MatchAlertDto
            {
                Id = x.Id,
                HousingNeedId = x.HousingNeedId,
                ListingId = x.ListingId,
                Type = x.Type,
                ParametersJson = x.ParametersJson,
                IsRead = x.IsRead,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<List<MatchAlertDto>>.Ok(alerts);
    }

    public async Task<ServiceResult<List<NotificationDto>>> GetMyNotificationsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.Notifications
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new NotificationDto
            {
                Id = x.Id,
                Type = x.Type,
                ParametersJson = x.ParametersJson,
                LinkUrl = x.LinkUrl,
                IsRead = x.IsRead,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<List<NotificationDto>>.Ok(items);
    }

    public async Task<ServiceResult<bool>> MarkNotificationReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default)
    {
        var notification = await _dbContext.Notifications.FirstOrDefaultAsync(x => x.Id == notificationId, cancellationToken);
        if (notification is null)
            return ServiceResult<bool>.Fail(404, "Not Found", "Notification not found.");
        if (notification.UserId != userId)
            return ServiceResult<bool>.Fail(403, "Forbidden", "You do not own this notification.");

        notification.IsRead = true;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Ok(true);
    }

    public async Task<ServiceResult<bool>> MarkAllNotificationsReadAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var unread = await _dbContext.Notifications
            .Where(x => x.UserId == userId && !x.IsRead)
            .ToListAsync(cancellationToken);

        foreach (var item in unread)
        {
            item.IsRead = true;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Ok(true);
    }
}
