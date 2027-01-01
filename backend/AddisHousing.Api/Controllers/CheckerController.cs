using System.Security.Claims;
using AddisHousing.Application.DTOs.Checker;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/checker")]
[Authorize(Policy = "CheckerOnly")]
public class CheckerController : ControllerBase
{
    private static readonly HashSet<string> AllowedImageTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/webp"
    };
    private const long MaxPhotoBytes = 10 * 1024 * 1024; // 10 MB

    private readonly ICheckerService _checkerService;
    private readonly LocalPhotoStorage _photoStorage;
    private readonly AppDbContext _db;

    public CheckerController(
        ICheckerService checkerService,
        LocalPhotoStorage photoStorage,
        AppDbContext db)
    {
        _checkerService = checkerService;
        _photoStorage = photoStorage;
        _db = db;
    }

    [HttpGet("assignments")]
    public async Task<IActionResult> GetAssignments(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var checkerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _checkerService.GetMyAssignmentsAsync(checkerId, cancellationToken);
        return Ok(result.Data);
    }

    [HttpPost("listings/{listingId:guid}/inspect")]
    public async Task<IActionResult> Inspect(
        Guid listingId,
        [FromBody] SubmitInspectionRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var checkerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _checkerService.SubmitInspectionAsync(checkerId, listingId, request, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return NoContent();
    }

    [HttpGet("listings/{listingId:guid}/details")]
    public async Task<IActionResult> GetAssignedListingDetails(Guid listingId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var checkerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var listing = await _db.Listings
            .AsNoTracking()
            .Include(l => l.Neighborhood)
            .Include(l => l.Photos)
            .FirstOrDefaultAsync(l => l.Id == listingId, cancellationToken);

        if (listing is null)
            return Problem(title: "Not Found", detail: "Listing not found.", statusCode: StatusCodes.Status404NotFound);

        if (listing.AssignedCheckerId != checkerId)
            return Problem(title: "Forbidden", detail: "You can only view listings assigned to you.", statusCode: StatusCodes.Status403Forbidden);

        return Ok(new
        {
            listing.Id,
            listing.Title,
            listing.Description,
            listing.Bedrooms,
            listing.Bathrooms,
            listing.AreaSqm,
            listing.NeighborhoodId,
            neighborhoodName = listing.Neighborhood.NameEn,
            priceEtb = listing.PriceEtb,
            status = listing.Status.ToString(),
            inspectionStatus = listing.InspectionStatus.ToString(),
            posterType = listing.PosterType.ToString(),
            photos = listing.Photos
                .OrderBy(p => p.DisplayOrder)
                .Select(p => new { p.Id, url = $"/api/listings/{listing.Id}/photos/{p.Id}" })
                .ToList()
        });
    }

    public record CheckerUpdateListingDetailsRequest(
        string? Description,
        int? Bedrooms,
        int? Bathrooms,
        decimal? AreaSqm,
        int? NeighborhoodId);

    [HttpPatch("listings/{listingId:guid}/details")]
    public async Task<IActionResult> UpdateAssignedListingDetails(
        Guid listingId,
        [FromBody] CheckerUpdateListingDetailsRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var checkerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var listing = await _db.Listings.FirstOrDefaultAsync(l => l.Id == listingId, cancellationToken);
        if (listing is null)
            return Problem(title: "Not Found", detail: "Listing not found.", statusCode: StatusCodes.Status404NotFound);

        if (listing.AssignedCheckerId != checkerId)
            return Problem(title: "Forbidden", detail: "You can only edit listings assigned to you.", statusCode: StatusCodes.Status403Forbidden);

        if (listing.InspectionStatus != InspectionStatus.Assigned)
            return Problem(title: "Validation Error", detail: "Listing can only be edited while inspection is assigned.", statusCode: StatusCodes.Status400BadRequest);

        if (request.Description is not null && string.IsNullOrWhiteSpace(request.Description))
            return Problem(title: "Validation Error", detail: "Description cannot be empty.", statusCode: StatusCodes.Status400BadRequest);

        if (request.Bedrooms.HasValue && request.Bedrooms.Value < 0)
            return Problem(title: "Validation Error", detail: "Bedrooms cannot be negative.", statusCode: StatusCodes.Status400BadRequest);

        if (request.Bathrooms.HasValue && request.Bathrooms.Value < 0)
            return Problem(title: "Validation Error", detail: "Bathrooms cannot be negative.", statusCode: StatusCodes.Status400BadRequest);

        if (request.AreaSqm.HasValue && request.AreaSqm.Value <= 0)
            return Problem(title: "Validation Error", detail: "Area must be greater than zero.", statusCode: StatusCodes.Status400BadRequest);

        if (request.NeighborhoodId.HasValue && request.NeighborhoodId.Value != listing.NeighborhoodId)
        {
            var exists = await _db.Neighborhoods.AnyAsync(n => n.Id == request.NeighborhoodId.Value && n.IsActive, cancellationToken);
            if (!exists)
                return Problem(title: "Validation Error", detail: "Invalid location.", statusCode: StatusCodes.Status400BadRequest);
        }

        var now = DateTime.UtcNow;

        void LogChange(string field, string oldVal, string newVal)
        {
            if (oldVal == newVal) return;
            _db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                ActorUserId = checkerId,
                Action = $"CheckerEdit:{field}",
                TargetType = nameof(Listing),
                TargetId = listing.Id.ToString(),
                Reason = $"{oldVal} -> {newVal}",
                CreatedAtUtc = now
            });
        }

        if (request.Description is not null)
        {
            var trimmed = request.Description.Trim();
            LogChange("Description", listing.Description, trimmed);
            listing.Description = trimmed;
        }
        if (request.Bedrooms.HasValue)
        {
            LogChange("Bedrooms", listing.Bedrooms.ToString(), request.Bedrooms.Value.ToString());
            listing.Bedrooms = request.Bedrooms.Value;
        }
        if (request.Bathrooms.HasValue)
        {
            LogChange("Bathrooms", listing.Bathrooms.ToString(), request.Bathrooms.Value.ToString());
            listing.Bathrooms = request.Bathrooms.Value;
        }
        if (request.AreaSqm.HasValue)
        {
            LogChange("AreaSqm", listing.AreaSqm.ToString(), request.AreaSqm.Value.ToString());
            listing.AreaSqm = request.AreaSqm.Value;
        }
        if (request.NeighborhoodId.HasValue)
        {
            LogChange("NeighborhoodId", listing.NeighborhoodId.ToString(), request.NeighborhoodId.Value.ToString());
            listing.NeighborhoodId = request.NeighborhoodId.Value;
        }

        listing.UpdatedAtUtc = now;
        await _db.SaveChangesAsync(cancellationToken);
        return Ok(new { updated = true, id = listing.Id });
    }

    [HttpPost("listings/{listingId:guid}/photos")]
    public async Task<IActionResult> AddPhotos(
        Guid listingId,
        [FromForm] List<IFormFile> photos,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var checkerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        if (photos is null || photos.Count == 0)
            return Problem(title: "Validation Error", detail: "At least one photo is required.", statusCode: StatusCodes.Status400BadRequest);

        var listing = await _db.Listings
            .Include(l => l.Photos)
            .FirstOrDefaultAsync(l => l.Id == listingId, cancellationToken);
        if (listing is null)
            return Problem(title: "Not Found", detail: "Listing not found.", statusCode: StatusCodes.Status404NotFound);
        if (listing.AssignedCheckerId != checkerId)
            return Problem(title: "Forbidden", detail: "You can only edit photos for listings assigned to you.", statusCode: StatusCodes.Status403Forbidden);
        if (listing.InspectionStatus != InspectionStatus.Assigned)
            return Problem(title: "Validation Error", detail: "Photos can only be edited while inspection is assigned.", statusCode: StatusCodes.Status400BadRequest);

        foreach (var file in photos)
        {
            if (file.Length <= 0 || file.Length > MaxPhotoBytes)
                return Problem(title: "Validation Error", detail: "Each photo must be between 1 byte and 10 MB.", statusCode: StatusCodes.Status400BadRequest);
            if (!AllowedImageTypes.Contains(file.ContentType))
                return Problem(title: "Validation Error", detail: "Only JPEG, PNG, and WebP images are allowed.", statusCode: StatusCodes.Status400BadRequest);
        }

        var nextOrder = listing.Photos.Count == 0 ? 0 : listing.Photos.Max(p => p.DisplayOrder) + 1;
        var added = new List<object>();
        var savedPaths = new List<string>();
        var now = DateTime.UtcNow;

        try
        {
            foreach (var file in photos)
            {
                await using var stream = file.OpenReadStream();
                var upload = new PhotoUploadFile(file.FileName, file.ContentType, file.Length, stream);
                var photoId = Guid.NewGuid();
                var storagePath = await _photoStorage.SavePhotoAsync(listing.Id, photoId, upload, cancellationToken);
                savedPaths.Add(storagePath);
                var photo = new ListingPhoto
                {
                    Id = photoId,
                    ListingId = listing.Id,
                    StoragePath = storagePath,
                    DisplayOrder = nextOrder++
                };
                _db.ListingPhotos.Add(photo);
                _db.AuditLogs.Add(new AuditLog
                {
                    Id = Guid.NewGuid(),
                    ActorUserId = checkerId,
                    Action = "CheckerAddPhoto",
                    TargetType = nameof(Listing),
                    TargetId = listing.Id.ToString(),
                    Reason = $"Added photo {photo.Id} ({file.FileName})",
                    CreatedAtUtc = now
                });
                added.Add(new { id = photo.Id, url = $"/api/listings/{listing.Id}/photos/{photo.Id}" });
            }

            await _db.SaveChangesAsync(cancellationToken);
            return Ok(added);
        }
        catch
        {
            foreach (var path in savedPaths)
            {
                try
                {
                    _photoStorage.DeletePhoto(path);
                }
                catch
                {
                    // Swallow cleanup failure so the original exception is preserved.
                }
            }
            throw;
        }
    }

    [HttpDelete("listings/{listingId:guid}/photos/{photoId:guid}")]
    public async Task<IActionResult> DeletePhoto(
        Guid listingId,
        Guid photoId,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var checkerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var listing = await _db.Listings
            .Include(l => l.Photos)
            .FirstOrDefaultAsync(l => l.Id == listingId, cancellationToken);
        if (listing is null)
            return Problem(title: "Not Found", detail: "Listing not found.", statusCode: StatusCodes.Status404NotFound);
        if (listing.AssignedCheckerId != checkerId)
            return Problem(title: "Forbidden", detail: "You can only remove photos from listings assigned to you.", statusCode: StatusCodes.Status403Forbidden);
        if (listing.InspectionStatus != InspectionStatus.Assigned)
            return Problem(title: "Validation Error", detail: "Photos can only be removed while inspection is assigned.", statusCode: StatusCodes.Status400BadRequest);

        var photo = listing.Photos.FirstOrDefault(p => p.Id == photoId);
        if (photo is null)
            return Problem(title: "Not Found", detail: "Photo not found.", statusCode: StatusCodes.Status404NotFound);

        var oldPath = photo.StoragePath;
        _db.ListingPhotos.Remove(photo);
        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = checkerId,
            Action = "CheckerDeletePhoto",
            TargetType = nameof(Listing),
            TargetId = listing.Id.ToString(),
            Reason = $"Deleted photo {photo.Id} (was {oldPath})",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);
        _photoStorage.DeletePhoto(oldPath);
        return NoContent();
    }
}
