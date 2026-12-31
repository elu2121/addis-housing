using AddisHousing.Application.DTOs.Listings;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Infrastructure.Services;

public class ListingsService : IListingsService
{
    private readonly AppDbContext _dbContext;
    private readonly LocalPhotoStorage _photoStorage;

    public ListingsService(AppDbContext dbContext, LocalPhotoStorage photoStorage)
    {
        _dbContext = dbContext;
        _photoStorage = photoStorage;
    }

    public async Task<ServiceResult<List<ReferenceItemDto>>> GetPropertyTypesAsync(CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.PropertyTypes
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new ReferenceItemDto { Id = x.Id, NameEn = x.NameEn, NameAm = x.NameAm })
            .ToListAsync(cancellationToken);

        return ServiceResult<List<ReferenceItemDto>>.Ok(items);
    }

    public async Task<ServiceResult<List<ReferenceItemDto>>> GetNeighborhoodsAsync(CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.Neighborhoods
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Id)
            .Select(x => new ReferenceItemDto { Id = x.Id, NameEn = x.NameEn, NameAm = x.NameAm, SubCity = x.SubCity })
            .ToListAsync(cancellationToken);

        return ServiceResult<List<ReferenceItemDto>>.Ok(items);
    }

    public async Task<ServiceResult<List<ReferenceItemDto>>> GetFacilitiesAsync(CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.Facilities
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new ReferenceItemDto { Id = x.Id, NameEn = x.NameEn, NameAm = x.NameAm })
            .ToListAsync(cancellationToken);

        return ServiceResult<List<ReferenceItemDto>>.Ok(items);
    }

    public async Task<ServiceResult<ListingDetailDto>> CreateListingAsync(
        Guid ownerId,
        CreateListingRequest request,
        IReadOnlyList<PhotoUploadFile> photos,
        CancellationToken cancellationToken = default)
    {
        var photoError = LocalPhotoStorage.ValidatePhotos(photos);
        if (photoError is not null)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", photoError);
        }

        var owner = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == ownerId, cancellationToken);
        if (owner is null || !owner.IsActive)
        {
            return ServiceResult<ListingDetailDto>.Fail(401, "Unauthorized", "Owner account not found or inactive.");
        }

        if (request.PosterType == PosterType.Agent)
        {
            if (string.IsNullOrWhiteSpace(request.HouseNumber))
                return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "House number is required for agent listings.");
            if (!request.OwnerConsentAccepted)
                return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Agents must confirm they have the owner's permission to post this house.");
        }

        if (request.Purpose == ListingPurpose.ForRent && request.PriceType == PriceType.PerMonth && request.PriceEtb < 3000m)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Minimum price for rent listings is 3,000 ETB.");
        }
        if (request.PriceType == PriceType.PerDay && request.PriceEtb < 500m)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Minimum price for short-term listings is 500 ETB per night.");
        }
        if (request.Purpose == ListingPurpose.ForSale && request.PriceEtb < 3000000m)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Minimum price for sale listings is 3,000,000 ETB.");
        }

        if (request.LandAreaSqm.HasValue && request.LandAreaSqm.Value <= 0)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Total land / gibi area must be greater than 0 square meters.");
        }
        if (request.BuildingAreaSqm.HasValue && request.BuildingAreaSqm.Value <= 0)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Building / house area must be greater than 0 square meters.");
        }
        if (request.Capacity.HasValue && request.Capacity.Value <= 0)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Capacity must be greater than 0.");
        }
        if (request.MinimumStayDays.HasValue && request.MinimumStayDays.Value <= 0)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Minimum stay must be at least 1 day.");
        }
        if (request.AvailableUntil.HasValue && request.AvailableUntil.Value < request.AvailableFrom)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Available Until date must be on or after Available From date.");
        }

        // FR-SCAM-03: Unverified users max 2 active listings and max 5 created per day; Verified users max 20 active.
        var activeCount = await _dbContext.Listings.CountAsync(
            x => x.OwnerId == ownerId && (x.Status == ListingStatus.Pending || x.Status == ListingStatus.Approved),
            cancellationToken);

        if (owner.VerificationStatus == VerificationStatus.Verified)
        {
            if (activeCount >= 20)
            {
                return ServiceResult<ListingDetailDto>.Fail(400, "Listing Limit Reached", "Verified users may have at most 20 active listings.");
            }
        }
        else
        {
            if (activeCount >= 2)
            {
                return ServiceResult<ListingDetailDto>.Fail(400, "Listing Limit Reached", "Unverified users may have at most 2 active listings. Verify your National ID to increase your limit.");
            }

            var todayUtc = DateTime.UtcNow.Date;
            var createdToday = await _dbContext.Listings.CountAsync(
                x => x.OwnerId == ownerId && x.CreatedAtUtc >= todayUtc,
                cancellationToken);
            if (createdToday >= 5)
            {
                return ServiceResult<ListingDetailDto>.Fail(400, "Daily Limit Reached", "Unverified users may create at most 5 listings per day.");
            }
        }

        if (!await _dbContext.PropertyTypes.AnyAsync(x => x.Id == request.PropertyTypeId, cancellationToken))
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Invalid PropertyTypeId.");
        }

        if (!await _dbContext.Neighborhoods.AnyAsync(x => x.Id == request.NeighborhoodId && x.IsActive, cancellationToken))
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Invalid NeighborhoodId.");
        }

        var distinctFacilityIds = request.FacilityIds.Distinct().ToList();
        if (distinctFacilityIds.Count > 0)
        {
            var validCount = await _dbContext.Facilities.CountAsync(x => distinctFacilityIds.Contains(x.Id), cancellationToken);
            if (validCount != distinctFacilityIds.Count)
            {
                return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "One or more FacilityIds are invalid.");
            }
        }

        var listingId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var listing = new Listing
        {
            Id = listingId,
            OwnerId = ownerId,
            PropertyTypeId = request.PropertyTypeId,
            NeighborhoodId = request.NeighborhoodId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Purpose = request.Purpose,
            PriceEtb = request.PriceEtb,
            PriceType = request.PriceType,
            Bedrooms = request.Bedrooms,
            Bathrooms = request.Bathrooms,
            AreaSqm = request.AreaSqm,
            LandAreaSqm = request.LandAreaSqm,
            BuildingAreaSqm = request.BuildingAreaSqm,
            Capacity = request.Capacity,
            MinimumStayDays = request.MinimumStayDays,
            OwnerFullName = request.OwnerFullName?.Trim(),
            OwnerNationalIdPending = string.IsNullOrWhiteSpace(request.OwnerNationalId) ? null : request.OwnerNationalId.Trim(),
            HouseNumber = request.HouseNumber?.Trim(),
            OwnerConsentAccepted = request.OwnerConsentAccepted,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            AvailableFrom = request.AvailableFrom,
            AvailableUntil = request.AvailableUntil,
            PosterType = request.PosterType,
            IsDorm = request.IsDorm,
            DormTotalBeds = request.DormTotalBeds,
            DormPricePerBed = request.DormPricePerBed,
            DormGenderPolicy = request.DormGenderPolicy,
            DormAllowedPurposes = request.DormAllowedPurposes,
            Status = ListingStatus.Pending,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        for (var i = 0; i < photos.Count; i++)
        {
            var photoId = Guid.NewGuid();
            var relativePath = await _photoStorage.SavePhotoAsync(listingId, photoId, photos[i], cancellationToken);
            listing.Photos.Add(new ListingPhoto
            {
                Id = photoId,
                ListingId = listingId,
                StoragePath = relativePath,
                DisplayOrder = i + 1
            });
        }

        foreach (var facilityId in distinctFacilityIds)
        {
            listing.Facilities.Add(new ListingFacility
            {
                ListingId = listingId,
                FacilityId = facilityId
            });
        }

        _dbContext.Listings.Add(listing);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await RecordPriceFlagIfNeededAsync(ownerId, listing, null, listing.PriceEtb, cancellationToken);

        return await GetOwnerDetailAsync(ownerId, listingId, 201, cancellationToken);
    }

    public async Task<ServiceResult<ListingDetailDto>> UpdateListingAsync(
        Guid ownerId,
        Guid listingId,
        UpdateListingRequest request,
        CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings
            .Include(x => x.Facilities)
            .FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);

        if (listing is null)
        {
            return ServiceResult<ListingDetailDto>.Fail(404, "Not Found", "Listing not found.");
        }

        if (listing.OwnerId != ownerId)
        {
            return ServiceResult<ListingDetailDto>.Fail(403, "Forbidden", "You do not own this listing.");
        }

        if (request.Purpose == ListingPurpose.ForRent && request.PriceType == PriceType.PerMonth && request.PriceEtb < 3000m)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Minimum price for rent listings is 3,000 ETB.");
        }
        if (request.PriceType == PriceType.PerDay && request.PriceEtb < 500m)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Minimum price for short-term listings is 500 ETB per night.");
        }
        if (request.Purpose == ListingPurpose.ForSale && request.PriceEtb < 3000000m)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Minimum price for sale listings is 3,000,000 ETB.");
        }

        if (request.LandAreaSqm.HasValue && request.LandAreaSqm.Value <= 0)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Total land / gibi area must be greater than 0 square meters.");
        }
        if (request.BuildingAreaSqm.HasValue && request.BuildingAreaSqm.Value <= 0)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Building / house area must be greater than 0 square meters.");
        }
        if (request.Capacity.HasValue && request.Capacity.Value <= 0)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Capacity must be greater than 0.");
        }
        if (request.MinimumStayDays.HasValue && request.MinimumStayDays.Value <= 0)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Minimum stay must be at least 1 day.");
        }
        if (request.AvailableUntil.HasValue && request.AvailableUntil.Value < request.AvailableFrom)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Available Until date must be on or after Available From date.");
        }
        if (request.AreaSqm <= 0)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Area in square meters must be greater than 0.");
        }
        if (request.LandAreaSqm.HasValue && request.LandAreaSqm.Value <= 0)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Total land / gibi area must be greater than 0.");
        }
        if (request.BuildingAreaSqm.HasValue && request.BuildingAreaSqm.Value <= 0)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Building / house area must be greater than 0.");
        }

        var now = DateTime.UtcNow;
        if (request.PriceEtb != listing.PriceEtb)
        {
            if (listing.PriceChangeCount >= 2)
            {
                return ServiceResult<ListingDetailDto>.Fail(400, "Price Limit Reached", "At most 2 price changes are allowed per posting period.");
            }

            var approvalSetting = await _dbContext.FeeSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Key == "Price:IncreaseApprovalPercent", cancellationToken);
            var approvalPct = approvalSetting?.Value ?? 10m;
            var pctIncrease = listing.PriceEtb > 0
                ? (request.PriceEtb - listing.PriceEtb) / listing.PriceEtb * 100m
                : 0m;

            if (pctIncrease > approvalPct)
            {
                listing.PendingPriceEtb = request.PriceEtb;
                _dbContext.AuditLogs.Add(new AuditLog
                {
                    Id = Guid.NewGuid(),
                    ActorUserId = ownerId,
                    Action = "PriceIncreasePendingApproval",
                    TargetType = nameof(Listing),
                    TargetId = listing.Id.ToString(),
                    Reason = $"Requested price {listing.PriceEtb} -> {request.PriceEtb} ({pctIncrease:0.#}% increase)",
                    CreatedAtUtc = now
                });
            }
            else
            {
                var oldPrice = listing.PriceEtb;
                listing.PriceEtb = request.PriceEtb;
                listing.PriceUpdatedAtUtc = now;
                listing.PriceChangeCount++;
                listing.PendingPriceEtb = null;

                _dbContext.AuditLogs.Add(new AuditLog
                {
                    Id = Guid.NewGuid(),
                    ActorUserId = ownerId,
                    Action = "PriceChanged",
                    TargetType = nameof(Listing),
                    TargetId = listing.Id.ToString(),
                    Reason = $"Price {oldPrice} -> {request.PriceEtb}",
                    CreatedAtUtc = now
                });
            }
        }

        listing.Title = request.Title.Trim();
        listing.Description = request.Description.Trim();
        listing.Purpose = request.Purpose;
        listing.PropertyTypeId = request.PropertyTypeId;
        listing.NeighborhoodId = request.NeighborhoodId;
        listing.PriceType = request.PriceType;
        listing.Bedrooms = request.Bedrooms;
        listing.Bathrooms = request.Bathrooms;
        listing.AreaSqm = request.AreaSqm;
        listing.LandAreaSqm = request.LandAreaSqm;
        listing.BuildingAreaSqm = request.BuildingAreaSqm;
        listing.Latitude = request.Latitude;
        listing.Longitude = request.Longitude;
        listing.AvailableFrom = request.AvailableFrom;
        listing.AvailableUntil = request.AvailableUntil;
        listing.PosterType = request.PosterType;
        listing.IsDorm = request.IsDorm;
        listing.DormTotalBeds = request.DormTotalBeds;
        listing.DormPricePerBed = request.DormPricePerBed;
        listing.DormGenderPolicy = request.DormGenderPolicy;
        listing.DormAllowedPurposes = request.DormAllowedPurposes;
        listing.UpdatedAtUtc = DateTime.UtcNow;

        listing.Facilities.Clear();
        foreach (var facilityId in request.FacilityIds.Distinct())
        {
            listing.Facilities.Add(new ListingFacility { ListingId = listing.Id, FacilityId = facilityId });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await RecordPriceFlagIfNeededAsync(ownerId, listing, listing.ApprovedAtUtc.HasValue ? listing.PriceEtb : null, listing.PriceEtb, cancellationToken);
        return await GetOwnerDetailAsync(ownerId, listingId, 200, cancellationToken);
    }

    public async Task<ServiceResult<ListingDetailDto>> AddPhotosAsync(
        Guid ownerId,
        Guid listingId,
        IReadOnlyList<PhotoUploadFile> photos,
        CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings
            .Include(x => x.Photos)
            .FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);

        if (listing is null)
            return ServiceResult<ListingDetailDto>.Fail(404, "Not Found", "Listing not found.");
        if (listing.OwnerId != ownerId)
            return ServiceResult<ListingDetailDto>.Fail(403, "Forbidden", "You do not own this listing.");

        var photoError = LocalPhotoStorage.ValidatePhotos(photos);
        if (photoError is not null)
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", photoError);

        if (listing.Photos.Count + photos.Count > 10)
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "A listing can have at most 10 photos.");

        var nextOrder = listing.Photos.Count == 0 ? 1 : listing.Photos.Max(p => p.DisplayOrder) + 1;
        foreach (var file in photos)
        {
            var photoId = Guid.NewGuid();
            var path = await _photoStorage.SavePhotoAsync(listingId, photoId, file, cancellationToken);
            listing.Photos.Add(new ListingPhoto
            {
                Id = photoId,
                ListingId = listingId,
                StoragePath = path,
                DisplayOrder = nextOrder++
            });
        }

        listing.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        await RecordPriceFlagIfNeededAsync(ownerId, listing, listing.ApprovedAtUtc.HasValue ? listing.PriceEtb : null, listing.PriceEtb, cancellationToken);
        return await GetOwnerDetailAsync(ownerId, listingId, 200, cancellationToken);
    }

    public async Task<ServiceResult<ListingDetailDto>> DeletePhotoAsync(
        Guid ownerId,
        Guid listingId,
        Guid photoId,
        CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings
            .Include(x => x.Photos)
            .FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);

        if (listing is null)
            return ServiceResult<ListingDetailDto>.Fail(404, "Not Found", "Listing not found.");
        if (listing.OwnerId != ownerId)
            return ServiceResult<ListingDetailDto>.Fail(403, "Forbidden", "You do not own this listing.");

        var photo = listing.Photos.FirstOrDefault(p => p.Id == photoId);
        if (photo is null)
            return ServiceResult<ListingDetailDto>.Fail(404, "Not Found", "Photo not found.");

        if (listing.Photos.Count <= 1)
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "A listing must keep at least 1 photo.");

        _photoStorage.DeletePhoto(photo.StoragePath);
        _dbContext.ListingPhotos.Remove(photo);
        listing.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        await RecordPriceFlagIfNeededAsync(ownerId, listing, listing.ApprovedAtUtc.HasValue ? listing.PriceEtb : null, listing.PriceEtb, cancellationToken);
        return await GetOwnerDetailAsync(ownerId, listingId, 200, cancellationToken);
    }

    public async Task<ServiceResult<ListingDetailDto>> ResubmitListingAsync(
        Guid ownerId,
        Guid listingId,
        CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings.FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);
        if (listing is null)
        {
            return ServiceResult<ListingDetailDto>.Fail(404, "Not Found", "Listing not found.");
        }

        if (listing.OwnerId != ownerId)
        {
            return ServiceResult<ListingDetailDto>.Fail(403, "Forbidden", "You do not own this listing.");
        }

        if (listing.Status != ListingStatus.Rejected)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Only rejected listings can be resubmitted.");
        }

        // One free correction and resubmission within 10 days of rejection.
        var now = DateTime.UtcNow;
        var withinDeadline = listing.ResubmitDeadlineUtc.HasValue && now <= listing.ResubmitDeadlineUtc.Value;
        if (!listing.ResubmitUsed && withinDeadline)
        {
            listing.ResubmitUsed = true;
        }
        else if (!listing.IsPaid)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Payment Required", "The 10-day free resubmission window has expired or was already used. A new payment is required.");
        }

        listing.Status = ListingStatus.Pending;
        listing.RejectionReason = null;
        listing.UpdatedAtUtc = now;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetOwnerDetailAsync(ownerId, listingId, 200, cancellationToken);
    }

    public async Task<ServiceResult<ListingDetailDto>> SetLifecycleStatusAsync(
        Guid ownerId,
        Guid listingId,
        UpdateListingStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings.FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);
        if (listing is null)
        {
            return ServiceResult<ListingDetailDto>.Fail(404, "Not Found", "Listing not found.");
        }

        if (listing.OwnerId != ownerId)
        {
            return ServiceResult<ListingDetailDto>.Fail(403, "Forbidden", "You do not own this listing.");
        }

        if (request.Status is not (ListingStatus.Rented or ListingStatus.Sold or ListingStatus.Inactive or ListingStatus.Approved))
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Owners may only set status to Rented, Sold, Inactive, or reactivate to Approved.");
        }

        if (listing.Status == ListingStatus.Sold)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Sold listings cannot be reactivated.");
        }

        if (request.Status == ListingStatus.Approved && listing.Status == ListingStatus.Rented)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Payment Required", "Rented listings require a new fee and inspection to be listed again.");
        }

        if (request.Status == ListingStatus.Approved && listing.Status != ListingStatus.Inactive)
        {
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Only paused (Inactive) listings can be reactivated directly.");
        }

        listing.Status = request.Status;
        listing.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetOwnerDetailAsync(ownerId, listingId, 200, cancellationToken);
    }

    public async Task<ServiceResult<List<ListingSummaryDto>>> SearchApprovedAsync(
        ListingSearchQuery query,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var q = _dbContext.Listings
            .AsNoTracking()
            .Include(x => x.PropertyType)
            .Include(x => x.Neighborhood)
            .Include(x => x.Photos)
            .Where(x => x.Status == ListingStatus.Approved
                && !x.IsHiddenForUnconfirmedAvailability
                && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now));

        if (query.Purpose.HasValue) q = q.Where(x => x.Purpose == query.Purpose.Value);
        if (query.PropertyTypeId.HasValue) q = q.Where(x => x.PropertyTypeId == query.PropertyTypeId.Value);
        if (query.NeighborhoodId.HasValue) q = q.Where(x => x.NeighborhoodId == query.NeighborhoodId.Value);
        if (query.MinPriceEtb.HasValue) q = q.Where(x => x.PriceEtb >= query.MinPriceEtb.Value);
        if (query.MaxPriceEtb.HasValue) q = q.Where(x => x.PriceEtb <= query.MaxPriceEtb.Value);
        if (query.MinBedrooms.HasValue) q = q.Where(x => x.Bedrooms >= query.MinBedrooms.Value);
        if (query.MinBathrooms.HasValue) q = q.Where(x => x.Bathrooms >= query.MinBathrooms.Value);
        if (query.MinAreaSqm.HasValue) q = q.Where(x => x.AreaSqm >= query.MinAreaSqm.Value);
        if (query.MaxAreaSqm.HasValue) q = q.Where(x => x.AreaSqm <= query.MaxAreaSqm.Value);
        if (query.CheckIn.HasValue) q = q.Where(x => x.AvailableFrom <= query.CheckIn.Value);
        if (query.CheckOut.HasValue) q = q.Where(x => x.AvailableUntil == null || x.AvailableUntil >= query.CheckOut.Value);
        if (query.CheckIn.HasValue && query.CheckOut.HasValue)
        {
            var stayDays = query.CheckOut.Value.DayNumber - query.CheckIn.Value.DayNumber;
            if (stayDays > 0)
            {
                q = q.Where(x => x.MinimumStayDays == null || x.MinimumStayDays <= stayDays);
            }
        }
        if (query.People.HasValue && query.People.Value > 0)
        {
            var people = query.People.Value;
            q = q.Where(x => (x.IsDorm ? (x.DormTotalBeds ?? x.Capacity) : x.Capacity) == null
                || (x.IsDorm ? (x.DormTotalBeds ?? x.Capacity) : x.Capacity) >= people);
        }
        if (query.Tier.HasValue) q = q.Where(x => x.Tier == query.Tier.Value);

        if (query.FacilityIds is { Count: > 0 })
        {
            foreach (var fid in query.FacilityIds.Distinct())
            {
                var facilityId = fid;
                q = q.Where(x => x.Facilities.Any(f => f.FacilityId == facilityId));
            }
        }

        // Default ordering (FR-TIER-04): Premium -> Featured -> Free, then newest approved/updated first.
        var items = await q.ToListAsync(cancellationToken);

        IEnumerable<Listing> ordered = query.SortBy?.ToLowerInvariant() switch
        {
            "price_asc" => items.OrderBy(x => x.PriceEtb),
            "price_desc" => items.OrderByDescending(x => x.PriceEtb),
            _ => items.OrderByDescending(x => x.ExpressBoostUntilUtc.HasValue && x.ExpressBoostUntilUtc.Value > now)
                      .ThenByDescending(x => (int)x.Tier)
                      .ThenByDescending(x => x.ApprovedAtUtc ?? x.UpdatedAtUtc)
        };

        var result = ordered.Select(x => new ListingSummaryDto
        {
            Id = x.Id,
            Title = x.Title,
            Purpose = x.Purpose.ToString(),
            PropertyType = x.PropertyType.NameEn,
            PropertyTypeNameAm = x.PropertyType.NameAm,
            Neighborhood = x.Neighborhood.NameEn,
            NeighborhoodNameAm = x.Neighborhood.NameAm,
            PriceEtb = x.PriceEtb,
            PriceType = x.PriceType.ToString(),
            Bedrooms = x.Bedrooms,
            Bathrooms = x.Bathrooms,
            AreaSqm = x.AreaSqm,
            LandAreaSqm = x.LandAreaSqm,
            BuildingAreaSqm = x.BuildingAreaSqm,
            Capacity = x.Capacity,
            MinimumStayDays = x.MinimumStayDays,
            PriceUpdatedAtUtc = x.PriceUpdatedAtUtc,
            Tier = x.Tier.ToString(),
            Status = x.Status.ToString(),
            PosterType = x.PosterType.ToString(),
            PrimaryPhotoUrl = x.Photos.OrderBy(p => p.DisplayOrder).Select(p => $"/api/listings/{x.Id}/photos/{p.Id}").FirstOrDefault(),
            ApprovedAtUtc = x.ApprovedAtUtc
        }).ToList();

        return ServiceResult<List<ListingSummaryDto>>.Ok(result);
    }

    public async Task<ServiceResult<ListingDetailDto>> GetApprovedDetailAsync(
        Guid listingId,
        bool isAuthenticated,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var listing = await _dbContext.Listings
            .AsNoTracking()
            .Include(x => x.Owner)
            .Include(x => x.PropertyType)
            .Include(x => x.Neighborhood)
            .Include(x => x.Photos)
            .Include(x => x.Facilities).ThenInclude(f => f.Facility)
            .FirstOrDefaultAsync(x => x.Id == listingId
                && x.Status == ListingStatus.Approved
                && !x.IsHiddenForUnconfirmedAvailability
                && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now), cancellationToken);

        if (listing is null)
        {
            return ServiceResult<ListingDetailDto>.Fail(404, "Not Found", "Listing not found.");
        }

        return ServiceResult<ListingDetailDto>.Ok(MapDetail(listing, includeOwnerPhone: isAuthenticated, includeExactLocation: false));
    }

    public async Task<(Stream? Stream, string? ContentType)> GetPhotoAsync(
        Guid listingId,
        Guid photoId,
        CancellationToken cancellationToken = default)
    {
        var photo = await _dbContext.ListingPhotos
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ListingId == listingId && x.Id == photoId, cancellationToken);

        if (photo is null)
        {
            return (null, null);
        }

        return _photoStorage.OpenRead(photo.StoragePath);
    }

    public async Task<ServiceResult<bool>> ReportListingAsync(
        Guid reporterId,
        Guid listingId,
        AddisHousing.Application.DTOs.Moderation.ReportListingRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Note))
        {
            return ServiceResult<bool>.Fail(400, "Validation Error", "An explanation is required when submitting a report.");
        }

        var listing = await _dbContext.Listings.FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);
        if (listing is null || listing.Status != ListingStatus.Approved)
        {
            return ServiceResult<bool>.Fail(404, "Not Found", "Approved listing not found.");
        }

        var alreadyReported = await _dbContext.ListingReports
            .AnyAsync(x => x.ListingId == listingId && x.ReporterId == reporterId && x.Status == ReportStatus.Open, cancellationToken);
        if (alreadyReported)
        {
            return ServiceResult<bool>.Fail(409, "Conflict", "You have already reported this listing.");
        }

        _dbContext.ListingReports.Add(new ListingReport
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            ReporterId = reporterId,
            Reason = request.Reason,
            Note = request.Note?.Trim(),
            Status = ReportStatus.Open,
            CreatedAtUtc = DateTime.UtcNow
        });

        var adminIds = await _dbContext.Users
            .Where(u => u.IsAdmin && u.IsActive)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;
        foreach (var adminId in adminIds)
        {
            _dbContext.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = adminId,
                Type = "ListingReported",
                ParametersJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    listingId,
                    listingTitle = listing.Title,
                    reason = request.Reason.ToString(),
                    reporterId
                }),
                LinkUrl = "/admin/reports",
                IsRead = false,
                CreatedAtUtc = now
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        // FR-SCAM-02 / BR-16: Auto-suspend at 3 distinct open reports.
        var openReportCount = await _dbContext.ListingReports
            .CountAsync(x => x.ListingId == listingId && x.Status == ReportStatus.Open, cancellationToken);

        var alreadyRentedReportCount = await _dbContext.ListingReports
            .Where(x => x.ListingId == listingId && x.Status == ReportStatus.Open && x.Reason == ReportReason.AlreadyRented)
            .Select(x => x.ReporterId)
            .Distinct()
            .CountAsync(cancellationToken);

        if (alreadyRentedReportCount >= 3 && listing.Status == ListingStatus.Approved)
        {
            listing.Status = ListingStatus.Suspended;
            listing.InspectionStatus = InspectionStatus.PendingAssignment;
            listing.UpdatedAtUtc = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        else if (openReportCount >= 3 && listing.Status == ListingStatus.Approved)
        {
            listing.Status = ListingStatus.Suspended;
            listing.UpdatedAtUtc = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return ServiceResult<bool>.Ok(true, 201);
    }

    public async Task<ServiceResult<ListingDetailDto>> ConfirmAvailabilityAsync(
        Guid ownerId,
        Guid listingId,
        CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings.FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);
        if (listing is null)
            return ServiceResult<ListingDetailDto>.Fail(404, "Not Found", "Listing not found.");
        if (listing.OwnerId != ownerId)
            return ServiceResult<ListingDetailDto>.Fail(403, "Forbidden", "You do not own this listing.");
        if (listing.Status != ListingStatus.Approved)
            return ServiceResult<ListingDetailDto>.Fail(400, "Validation Error", "Only approved listings can have availability confirmed.");

        var now = DateTime.UtcNow;
        listing.AvailabilityConfirmedAtUtc = now;
        listing.AvailabilityReminderSentAtUtc = null;
        listing.IsHiddenForUnconfirmedAvailability = false;
        listing.UpdatedAtUtc = now;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetOwnerDetailAsync(ownerId, listingId, 200, cancellationToken);
    }

    public async Task<ServiceResult<List<ListingSummaryDto>>> GetOwnerListingsAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.Listings
            .AsNoTracking()
            .Include(x => x.PropertyType)
            .Include(x => x.Neighborhood)
            .Include(x => x.Photos)
            .Where(x => x.OwnerId == ownerId)
            .OrderByDescending(x => x.UpdatedAtUtc)
            .ToListAsync(cancellationToken);

        return ServiceResult<List<ListingSummaryDto>>.Ok(items.Select(x => new ListingSummaryDto
        {
            Id = x.Id,
            Title = x.Title,
            Purpose = x.Purpose.ToString(),
            PropertyType = x.PropertyType.NameEn,
            PropertyTypeNameAm = x.PropertyType.NameAm,
            Neighborhood = x.Neighborhood.NameEn,
            NeighborhoodNameAm = x.Neighborhood.NameAm,
            PriceEtb = x.PriceEtb,
            PriceType = x.PriceType.ToString(),
            Bedrooms = x.Bedrooms,
            Bathrooms = x.Bathrooms,
            AreaSqm = x.AreaSqm,
            LandAreaSqm = x.LandAreaSqm,
            BuildingAreaSqm = x.BuildingAreaSqm,
            Capacity = x.Capacity,
            MinimumStayDays = x.MinimumStayDays,
            PriceUpdatedAtUtc = x.PriceUpdatedAtUtc,
            Tier = x.Tier.ToString(),
            Status = x.Status.ToString(),
            PosterType = x.PosterType.ToString(),
            PrimaryPhotoUrl = x.Photos.OrderBy(p => p.DisplayOrder).Select(p => $"/api/listings/{x.Id}/photos/{p.Id}").FirstOrDefault(),
            ApprovedAtUtc = x.ApprovedAtUtc
        }).ToList());
    }

    public async Task<ServiceResult<ListingDetailDto>> GetOwnerListingDetailAsync(
        Guid ownerId,
        Guid listingId,
        CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);
        if (listing is null)
        {
            return ServiceResult<ListingDetailDto>.Fail(404, "Not Found", "Listing not found.");
        }

        if (listing.OwnerId != ownerId)
        {
            return ServiceResult<ListingDetailDto>.Fail(403, "Forbidden", "You do not own this listing.");
        }

        return await GetOwnerDetailAsync(ownerId, listingId, 200, cancellationToken);
    }

    private async Task<ServiceResult<ListingDetailDto>> GetOwnerDetailAsync(
        Guid ownerId,
        Guid listingId,
        int statusCode,
        CancellationToken cancellationToken)
    {
        var listing = await _dbContext.Listings
            .AsNoTracking()
            .Include(x => x.Owner)
            .Include(x => x.PropertyType)
            .Include(x => x.Neighborhood)
            .Include(x => x.Photos)
            .Include(x => x.Facilities).ThenInclude(f => f.Facility)
            .FirstAsync(x => x.Id == listingId && x.OwnerId == ownerId, cancellationToken);

        return ServiceResult<ListingDetailDto>.Ok(MapDetail(listing, includeOwnerPhone: true, includeExactLocation: true), statusCode);
    }

    public static (double Lat, double Lng) GetApproximateLocation(Guid listingId, double lat, double lng)
    {
        var bytes = listingId.ToByteArray();
        var angle = (bytes[0] / 255.0) * 2.0 * Math.PI;
        var distMeters = 120.0 + (bytes[1] / 255.0) * 140.0; // stable 120m..260m offset within ~300m circle
        var dLat = (distMeters * Math.Cos(angle)) / 111_320.0;
        var dLng = (distMeters * Math.Sin(angle)) / (111_320.0 * Math.Cos(lat * Math.PI / 180.0));
        return (Math.Round(lat + dLat, 6), Math.Round(lng + dLng, 6));
    }

    private async Task RecordPriceFlagIfNeededAsync(
        Guid actorUserId,
        Listing listing,
        decimal? oldPrice,
        decimal newPrice,
        CancellationToken cancellationToken)
    {
        try
        {
            var check = await new PriceCheckService(_dbContext)
                .CheckAsync(listing, newPrice, oldPrice, cancellationToken);
            if (!check.FlaggedForAdmin) return;

            var targetId = listing.Id.ToString();
            var reviewed = await _dbContext.AuditLogs.AsNoTracking()
                .AnyAsync(a => a.Action == "PriceFlagReviewed" && a.TargetId == targetId, cancellationToken);
            var existingOpen = await _dbContext.AuditLogs.AsNoTracking()
                .Where(a => a.Action == "PriceFlagged" && a.TargetId == targetId)
                .OrderByDescending(a => a.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);
            if (!reviewed && existingOpen != null && existingOpen.Reason?.Contains($"\"newPrice\":{newPrice}") == true)
                return;

            var payload = System.Text.Json.JsonSerializer.Serialize(new
            {
                oldPrice,
                newPrice,
                median = check.MedianPriceEtb,
                reason = string.Join(" ", check.Warnings)
            });

            _dbContext.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                ActorUserId = actorUserId,
                Action = "PriceFlagged",
                TargetType = "Listing",
                TargetId = targetId,
                Reason = payload,
                CreatedAtUtc = DateTime.UtcNow
            });
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // A failed price check must never block saving a listing.
        }
    }

    private static ListingDetailDto MapDetail(Listing x, bool includeOwnerPhone, bool includeExactLocation = false)
    {
        double? outLat = x.Latitude;
        double? outLng = x.Longitude;
        var isApprox = false;
        int? approxRadius = null;

        if (!includeExactLocation && x.Latitude.HasValue && x.Longitude.HasValue)
        {
            var (aLat, aLng) = GetApproximateLocation(x.Id, x.Latitude.Value, x.Longitude.Value);
            outLat = aLat;
            outLng = aLng;
            isApprox = true;
            approxRadius = 300;
        }

        return new()
    {
        Id = x.Id,
        Title = x.Title,
        Description = x.Description,
        Purpose = x.Purpose.ToString(),
        PropertyType = x.PropertyType.NameEn,
        PropertyTypeNameAm = x.PropertyType.NameAm,
        Neighborhood = x.Neighborhood.NameEn,
        NeighborhoodNameAm = x.Neighborhood.NameAm,
        PriceEtb = x.PriceEtb,
        PriceType = x.PriceType.ToString(),
        Bedrooms = x.Bedrooms,
        Bathrooms = x.Bathrooms,
        AreaSqm = x.AreaSqm,
        LandAreaSqm = x.LandAreaSqm,
        BuildingAreaSqm = x.BuildingAreaSqm,
        PriceUpdatedAtUtc = x.PriceUpdatedAtUtc,
        PriceChangeCount = x.PriceChangeCount,
        PendingPriceEtb = x.PendingPriceEtb,
        AvailableFrom = x.AvailableFrom,
        AvailableUntil = x.AvailableUntil,
        Tier = x.Tier.ToString(),
        Status = x.Status.ToString(),
        PosterType = x.PosterType.ToString(),
        RejectionReason = x.RejectionReason,
        ResubmitDeadlineUtc = x.ResubmitDeadlineUtc,
        ApprovedAtUtc = x.ApprovedAtUtc,
        ExpiresAtUtc = x.ExpiresAtUtc,
        AvailabilityConfirmedAtUtc = x.AvailabilityConfirmedAtUtc,
        IsHiddenForUnconfirmedAvailability = x.IsHiddenForUnconfirmedAvailability,
        IsDorm = x.IsDorm,
        DormTotalBeds = x.DormTotalBeds,
        DormPricePerBed = x.DormPricePerBed,
        DormGenderPolicy = x.DormGenderPolicy,
        DormAllowedPurposes = x.DormAllowedPurposes,
        OwnerVerified = x.Owner.VerificationStatus == VerificationStatus.Verified,
        Latitude = outLat,
        Longitude = outLng,
        IsApproximateLocation = isApprox,
        ApproxRadiusMeters = approxRadius,
        OwnerPhone = includeOwnerPhone ? x.Owner.Phone : null,
        SafetyNoticeEn = "Before you pay or sign anything, visit the property and meet the owner in person. Addis Housing cannot take responsibility for agreements between owners and seekers. Report anything suspicious.",
        SafetyNoticeAm = "ገንዘብ ከመክፈልዎ ወይም ከመፈረምዎ በፊት ቤቱን በአካል ይጎብኙ። Addis Housing በባለቤቶችና በፈላጊዎች መካከል ለሚደረግ ስምምነት ኃላፊነት አይወስድም። አጠራጣሪ ነገር ካዩ ሪፖርት ያድርጉ።",
        PrimaryPhotoUrl = x.Photos.OrderBy(p => p.DisplayOrder).Select(p => $"/api/listings/{x.Id}/photos/{p.Id}").FirstOrDefault(),
        PhotoUrls = x.Photos.OrderBy(p => p.DisplayOrder).Select(p => $"/api/listings/{x.Id}/photos/{p.Id}").ToList(),
        Facilities = x.Facilities.Select(f => new ReferenceItemDto
        {
            Id = f.FacilityId,
            NameEn = f.Facility.NameEn,
            NameAm = f.Facility.NameAm
        }).ToList()
    };
    }
}
