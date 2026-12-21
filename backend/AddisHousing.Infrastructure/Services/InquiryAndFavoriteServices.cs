using System.Text.Json;
using AddisHousing.Application.DTOs.Inquiries;
using AddisHousing.Application.DTOs.Listings;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Infrastructure.Services;

public class InquiryService : IInquiryService
{
    private readonly AppDbContext _dbContext;

    public InquiryService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServiceResult<SeekerInquiryDto>> SubmitAsync(
        Guid seekerId,
        CreateInquiryRequest request,
        CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.ListingId && x.Status == ListingStatus.Approved, cancellationToken);

        if (listing is null)
            return ServiceResult<SeekerInquiryDto>.Fail(404, "Not Found", "Approved listing not found.");

        if (listing.OwnerId == seekerId)
            return ServiceResult<SeekerInquiryDto>.Fail(400, "Validation Error", "You cannot send an inquiry on your own listing.");

        var duplicate = await _dbContext.Inquiries
            .AnyAsync(x => x.ListingId == request.ListingId && x.SeekerId == seekerId, cancellationToken);
        if (duplicate)
            return ServiceResult<SeekerInquiryDto>.Fail(409, "Conflict", "You have already submitted an inquiry for this listing.");

        var now = DateTime.UtcNow;
        var inquiry = new Inquiry
        {
            Id = Guid.NewGuid(),
            ListingId = request.ListingId,
            SeekerId = seekerId,
            IntendedMoveInDate = request.IntendedMoveInDate,
            BudgetConfirmed = request.BudgetConfirmed,
            OccupantsCount = request.OccupantsCount,
            IntendedDuration = request.IntendedDuration.Trim(),
            Message = request.Message?.Trim(),
            Status = InquiryStatus.New,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        _dbContext.Inquiries.Add(inquiry);
        _dbContext.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = listing.OwnerId,
            Type = "InquiryReceived",
            ParametersJson = JsonSerializer.Serialize(new { listingId = listing.Id, listingTitle = listing.Title }),
            LinkUrl = $"/owner/listings/{listing.Id}/inquiries",
            IsRead = false,
            CreatedAtUtc = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<SeekerInquiryDto>.Ok(new SeekerInquiryDto
        {
            Id = inquiry.Id,
            ListingId = inquiry.ListingId,
            ListingTitle = listing.Title,
            IntendedMoveInDate = inquiry.IntendedMoveInDate,
            BudgetConfirmed = inquiry.BudgetConfirmed,
            OccupantsCount = inquiry.OccupantsCount,
            IntendedDuration = inquiry.IntendedDuration,
            Message = inquiry.Message,
            Status = inquiry.Status.ToString(),
            CreatedAtUtc = inquiry.CreatedAtUtc
        }, 201);
    }

    public async Task<ServiceResult<List<SeekerInquiryDto>>> GetMyInquiriesAsync(
        Guid seekerId,
        CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.Inquiries
            .AsNoTracking()
            .Include(x => x.Listing)
            .Where(x => x.SeekerId == seekerId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new SeekerInquiryDto
            {
                Id = x.Id,
                ListingId = x.ListingId,
                ListingTitle = x.Listing.Title,
                IntendedMoveInDate = x.IntendedMoveInDate,
                BudgetConfirmed = x.BudgetConfirmed,
                OccupantsCount = x.OccupantsCount,
                IntendedDuration = x.IntendedDuration,
                Message = x.Message,
                Status = x.Status.ToString(),
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<List<SeekerInquiryDto>>.Ok(items);
    }

    public async Task<ServiceResult<List<OwnerInquiryDto>>> GetListingInquiriesForOwnerAsync(
        Guid ownerId,
        Guid listingId,
        CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);
        if (listing is null)
            return ServiceResult<List<OwnerInquiryDto>>.Fail(404, "Not Found", "Listing not found.");
        if (listing.OwnerId != ownerId)
            return ServiceResult<List<OwnerInquiryDto>>.Fail(403, "Forbidden", "You do not own this listing.");

        var inquiries = await _dbContext.Inquiries
            .AsNoTracking()
            .Include(x => x.Seeker)
            .Where(x => x.ListingId == listingId)
            .OrderBy(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return ServiceResult<List<OwnerInquiryDto>>.Ok(inquiries.Select(MapForOwner).ToList());
    }

    public async Task<ServiceResult<OwnerInquiryDto>> UpdateStatusAsync(
        Guid ownerId,
        Guid inquiryId,
        UpdateInquiryStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var inquiry = await _dbContext.Inquiries
            .Include(x => x.Listing)
            .Include(x => x.Seeker)
            .FirstOrDefaultAsync(x => x.Id == inquiryId, cancellationToken);

        if (inquiry is null)
            return ServiceResult<OwnerInquiryDto>.Fail(404, "Not Found", "Inquiry not found.");
        if (inquiry.Listing.OwnerId != ownerId)
            return ServiceResult<OwnerInquiryDto>.Fail(403, "Forbidden", "You do not own this listing.");

        inquiry.Status = request.Status;
        inquiry.UpdatedAtUtc = DateTime.UtcNow;

        _dbContext.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = inquiry.SeekerId,
            Type = "InquiryStatusChanged",
            ParametersJson = JsonSerializer.Serialize(new
            {
                listingId = inquiry.ListingId,
                listingTitle = inquiry.Listing.Title,
                status = inquiry.Status.ToString()
            }),
            LinkUrl = $"/listings/{inquiry.ListingId}",
            IsRead = false,
            CreatedAtUtc = DateTime.UtcNow
        });

        if (inquiry.Status == InquiryStatus.Selected)
        {
            _dbContext.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = inquiry.Listing.OwnerId,
                Type = "ConfirmRentedOrSold",
                ParametersJson = JsonSerializer.Serialize(new
                {
                    listingId = inquiry.ListingId,
                    listingTitle = inquiry.Listing.Title,
                    purpose = inquiry.Listing.Purpose.ToString()
                }),
                LinkUrl = $"/owner/listings/{inquiry.ListingId}/edit",
                IsRead = false,
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<OwnerInquiryDto>.Ok(MapForOwner(inquiry));
    }

    private static OwnerInquiryDto MapForOwner(Inquiry x)
    {
        var revealContact = x.Status is InquiryStatus.Shortlisted or InquiryStatus.Contacted or InquiryStatus.Selected;
        var firstName = x.Seeker.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? x.Seeker.FullName;

        return new OwnerInquiryDto
        {
            Id = x.Id,
            ListingId = x.ListingId,
            SeekerFirstName = firstName,
            IntendedMoveInDate = x.IntendedMoveInDate,
            BudgetConfirmed = x.BudgetConfirmed,
            OccupantsCount = x.OccupantsCount,
            IntendedDuration = x.IntendedDuration,
            Message = x.Message,
            Status = x.Status.ToString(),
            SeekerPhone = revealContact ? x.Seeker.Phone : null,
            SeekerEmail = revealContact ? x.Seeker.Email : null,
            CreatedAtUtc = x.CreatedAtUtc
        };
    }
}

public class FavoriteService : IFavoriteService
{
    private readonly AppDbContext _dbContext;

    public FavoriteService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServiceResult<bool>> AddAsync(Guid userId, Guid listingId, CancellationToken cancellationToken = default)
    {
        var listingExists = await _dbContext.Listings.AnyAsync(x => x.Id == listingId && x.Status == ListingStatus.Approved, cancellationToken);
        if (!listingExists)
            return ServiceResult<bool>.Fail(404, "Not Found", "Approved listing not found.");

        var exists = await _dbContext.Favorites.AnyAsync(x => x.UserId == userId && x.ListingId == listingId, cancellationToken);
        if (!exists)
        {
            _dbContext.Favorites.Add(new Favorite
            {
                UserId = userId,
                ListingId = listingId,
                CreatedAtUtc = DateTime.UtcNow
            });
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return ServiceResult<bool>.Ok(true, 201);
    }

    public async Task<ServiceResult<bool>> RemoveAsync(Guid userId, Guid listingId, CancellationToken cancellationToken = default)
    {
        var favorite = await _dbContext.Favorites.FirstOrDefaultAsync(x => x.UserId == userId && x.ListingId == listingId, cancellationToken);
        if (favorite is null)
            return ServiceResult<bool>.Fail(404, "Not Found", "Favorite not found.");

        _dbContext.Favorites.Remove(favorite);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Ok(true);
    }

    public async Task<ServiceResult<List<ListingSummaryDto>>> GetMyFavoritesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var items = await _dbContext.Favorites
            .AsNoTracking()
            .Where(x => x.UserId == userId
                && x.Listing.Status == ListingStatus.Approved
                && !x.Listing.IsHiddenForUnconfirmedAvailability
                && (x.Listing.ExpiresAtUtc == null || x.Listing.ExpiresAtUtc > now))
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new ListingSummaryDto
            {
                Id = x.Listing.Id,
                Title = x.Listing.Title,
                Purpose = x.Listing.Purpose.ToString(),
                PropertyType = x.Listing.PropertyType.NameEn,
                PropertyTypeNameAm = x.Listing.PropertyType.NameAm,
                Neighborhood = x.Listing.Neighborhood.NameEn,
                NeighborhoodNameAm = x.Listing.Neighborhood.NameAm,
                PriceEtb = x.Listing.PriceEtb,
                PriceType = x.Listing.PriceType.ToString(),
                Bedrooms = x.Listing.Bedrooms,
                Tier = x.Listing.Tier.ToString(),
                Status = x.Listing.Status.ToString(),
                PosterType = x.Listing.PosterType.ToString(),
                PrimaryPhotoUrl = x.Listing.Photos.OrderBy(p => p.DisplayOrder).Select(p => $"/api/listings/{x.Listing.Id}/photos/{p.Id}").FirstOrDefault(),
                ApprovedAtUtc = x.Listing.ApprovedAtUtc
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<List<ListingSummaryDto>>.Ok(items);
    }
}
