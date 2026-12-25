using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Infrastructure.Services;

public sealed class CreateStayRequestDto
{
    public Guid ListingId { get; set; }
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public int People { get; set; }
    public string? Message { get; set; }
}

public sealed class StayRequestDto
{
    public Guid Id { get; set; }
    public Guid ListingId { get; set; }
    public string ListingTitle { get; set; } = string.Empty;
    public Guid SeekerId { get; set; }
    public string SeekerName { get; set; } = string.Empty;
    public string? SeekerContact { get; set; }
    public string? OwnerContact { get; set; }
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public int People { get; set; }
    public string? Message { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

public class StayRequestService
{
    private readonly AppDbContext _db;

    public StayRequestService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<StayRequestDto>> CreateAsync(
        Guid seekerId,
        CreateStayRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.CheckIn < today)
            return ServiceResult<StayRequestDto>.Fail(400, "Validation Error", "Check-in date cannot be in the past.");
        if (request.CheckOut <= request.CheckIn)
            return ServiceResult<StayRequestDto>.Fail(400, "Validation Error", "Check-out date must be after check-in date.");
        if (request.People < 1)
            return ServiceResult<StayRequestDto>.Fail(400, "Validation Error", "At least 1 person is required.");

        var listing = await _db.Listings
            .Include(x => x.Owner)
            .FirstOrDefaultAsync(x => x.Id == request.ListingId && x.Status == ListingStatus.Approved, cancellationToken);
        if (listing is null)
            return ServiceResult<StayRequestDto>.Fail(404, "Not Found", "Published listing not found.");
        if (listing.OwnerId == seekerId)
            return ServiceResult<StayRequestDto>.Fail(400, "Validation Error", "You cannot request a stay on your own listing.");
        if (request.CheckIn < listing.AvailableFrom)
            return ServiceResult<StayRequestDto>.Fail(400, "Validation Error", "Check-in date is before the listing is available.");
        if (listing.AvailableUntil.HasValue && request.CheckOut > listing.AvailableUntil.Value)
            return ServiceResult<StayRequestDto>.Fail(400, "Validation Error", "Check-out date is after the listing availability ends.");

        var nights = request.CheckOut.DayNumber - request.CheckIn.DayNumber;
        if (listing.MinimumStayDays.HasValue && nights < listing.MinimumStayDays.Value)
            return ServiceResult<StayRequestDto>.Fail(400, "Validation Error", $"Minimum stay is {listing.MinimumStayDays.Value} days.");

        var maxCapacity = listing.IsDorm ? (listing.DormTotalBeds ?? listing.Capacity) : listing.Capacity;
        if (maxCapacity.HasValue && request.People > maxCapacity.Value)
            return ServiceResult<StayRequestDto>.Fail(400, "Validation Error", $"Maximum capacity is {maxCapacity.Value} people.");

        var now = DateTime.UtcNow;
        var entity = new StayRequest
        {
            Id = Guid.NewGuid(),
            ListingId = listing.Id,
            SeekerId = seekerId,
            CheckIn = request.CheckIn,
            CheckOut = request.CheckOut,
            People = request.People,
            Message = request.Message?.Trim(),
            Status = StayRequestStatus.Pending,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        _db.StayRequests.Add(entity);

        _db.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = listing.OwnerId,
            Type = "StayRequestCreated",
            ParametersJson = System.Text.Json.JsonSerializer.Serialize(new { listingTitle = listing.Title, checkIn = request.CheckIn.ToString("yyyy-MM-dd"), checkOut = request.CheckOut.ToString("yyyy-MM-dd"), people = request.People }),
            LinkUrl = "/owner/stay-requests",
            IsRead = false,
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync(cancellationToken);

        var seeker = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == seekerId, cancellationToken);
        return ServiceResult<StayRequestDto>.Ok(Map(entity, listing, seeker, revealContact: false), 201);
    }

    public async Task<ServiceResult<List<StayRequestDto>>> GetMineAsync(Guid seekerId, CancellationToken cancellationToken = default)
    {
        var items = await _db.StayRequests
            .AsNoTracking()
            .Include(x => x.Listing).ThenInclude(l => l.Owner)
            .Include(x => x.Seeker)
            .Where(x => x.SeekerId == seekerId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return ServiceResult<List<StayRequestDto>>.Ok(
            items.Select(x => Map(x, x.Listing, x.Seeker, revealContact: x.Status == StayRequestStatus.Accepted)).ToList());
    }

    public async Task<ServiceResult<List<StayRequestDto>>> GetForOwnerAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        var items = await _db.StayRequests
            .AsNoTracking()
            .Include(x => x.Listing).ThenInclude(l => l.Owner)
            .Include(x => x.Seeker)
            .Where(x => x.Listing.OwnerId == ownerId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return ServiceResult<List<StayRequestDto>>.Ok(
            items.Select(x => Map(x, x.Listing, x.Seeker, revealContact: x.Status == StayRequestStatus.Accepted)).ToList());
    }

    public async Task<ServiceResult<StayRequestDto>> AcceptAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken = default)
    {
        var req = await _db.StayRequests
            .Include(x => x.Listing).ThenInclude(l => l.Owner)
            .Include(x => x.Seeker)
            .FirstOrDefaultAsync(x => x.Id == requestId, cancellationToken);
        if (req is null)
            return ServiceResult<StayRequestDto>.Fail(404, "Not Found", "Stay request not found.");
        if (req.Listing.OwnerId != ownerId)
            return ServiceResult<StayRequestDto>.Fail(403, "Forbidden", "Only the listing owner can accept this request.");
        if (req.Status != StayRequestStatus.Pending)
            return ServiceResult<StayRequestDto>.Fail(400, "Invalid State", "Only pending requests can be accepted.");

        // Check accepted overlapping stays: [CheckIn, CheckOut) so checkout day is free for the next guest.
        var acceptedOverlaps = await _db.StayRequests
            .AsNoTracking()
            .Where(x => x.ListingId == req.ListingId
                && x.Id != req.Id
                && x.Status == StayRequestStatus.Accepted
                && x.CheckIn < req.CheckOut
                && req.CheckIn < x.CheckOut)
            .ToListAsync(cancellationToken);

        if (!req.Listing.IsDorm)
        {
            if (acceptedOverlaps.Count > 0)
                return ServiceResult<StayRequestDto>.Fail(409, "Double Booking", "This listing already has an accepted stay for overlapping dates.");
        }
        else
        {
            var maxBeds = req.Listing.DormTotalBeds ?? req.Listing.Capacity ?? 1;
            for (var day = req.CheckIn; day < req.CheckOut; day = day.AddDays(1))
            {
                var usedBeds = acceptedOverlaps
                    .Where(x => x.CheckIn <= day && day < x.CheckOut)
                    .Sum(x => x.People);
                if (usedBeds + req.People > maxBeds)
                    return ServiceResult<StayRequestDto>.Fail(409, "Capacity Exceeded", $"Not enough beds available on {day:yyyy-MM-dd}.");
            }
        }

        var now = DateTime.UtcNow;
        req.Status = StayRequestStatus.Accepted;
        req.UpdatedAtUtc = now;

        _db.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = req.SeekerId,
            Type = "StayRequestAccepted",
            ParametersJson = System.Text.Json.JsonSerializer.Serialize(new { listingTitle = req.Listing.Title }),
            LinkUrl = "/seeker/stay-requests",
            IsRead = false,
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<StayRequestDto>.Ok(Map(req, req.Listing, req.Seeker, revealContact: true));
    }

    public async Task<ServiceResult<StayRequestDto>> RejectAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken = default)
    {
        var req = await _db.StayRequests
            .Include(x => x.Listing).ThenInclude(l => l.Owner)
            .Include(x => x.Seeker)
            .FirstOrDefaultAsync(x => x.Id == requestId, cancellationToken);
        if (req is null)
            return ServiceResult<StayRequestDto>.Fail(404, "Not Found", "Stay request not found.");
        if (req.Listing.OwnerId != ownerId)
            return ServiceResult<StayRequestDto>.Fail(403, "Forbidden", "Only the listing owner can reject this request.");
        if (req.Status != StayRequestStatus.Pending)
            return ServiceResult<StayRequestDto>.Fail(400, "Invalid State", "Only pending requests can be rejected.");

        var now = DateTime.UtcNow;
        req.Status = StayRequestStatus.Rejected;
        req.UpdatedAtUtc = now;

        _db.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = req.SeekerId,
            Type = "StayRequestRejected",
            ParametersJson = System.Text.Json.JsonSerializer.Serialize(new { listingTitle = req.Listing.Title }),
            LinkUrl = "/seeker/stay-requests",
            IsRead = false,
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<StayRequestDto>.Ok(Map(req, req.Listing, req.Seeker, revealContact: false));
    }

    public async Task<ServiceResult<StayRequestDto>> CancelAsync(Guid seekerId, Guid requestId, CancellationToken cancellationToken = default)
    {
        var req = await _db.StayRequests
            .Include(x => x.Listing).ThenInclude(l => l.Owner)
            .Include(x => x.Seeker)
            .FirstOrDefaultAsync(x => x.Id == requestId, cancellationToken);
        if (req is null)
            return ServiceResult<StayRequestDto>.Fail(404, "Not Found", "Stay request not found.");
        if (req.SeekerId != seekerId)
            return ServiceResult<StayRequestDto>.Fail(403, "Forbidden", "Only the requester can cancel this stay request.");
        if (req.Status != StayRequestStatus.Pending)
            return ServiceResult<StayRequestDto>.Fail(400, "Invalid State", "Only pending requests can be cancelled.");

        req.Status = StayRequestStatus.Cancelled;
        req.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<StayRequestDto>.Ok(Map(req, req.Listing, req.Seeker, revealContact: false));
    }

    private static StayRequestDto Map(StayRequest x, Listing listing, User? seeker, bool revealContact) => new()
    {
        Id = x.Id,
        ListingId = x.ListingId,
        ListingTitle = listing.Title,
        SeekerId = x.SeekerId,
        SeekerName = seeker?.FullName ?? string.Empty,
        SeekerContact = revealContact ? (seeker?.Phone ?? seeker?.Email) : null,
        OwnerContact = revealContact ? (listing.Owner?.Phone ?? listing.Owner?.Email) : null,
        CheckIn = x.CheckIn,
        CheckOut = x.CheckOut,
        People = x.People,
        Message = x.Message,
        Status = x.Status.ToString(),
        CreatedAtUtc = x.CreatedAtUtc
    };
}
