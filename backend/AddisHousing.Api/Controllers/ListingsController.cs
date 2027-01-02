using System.Security.Claims;
using AddisHousing.Application.DTOs.Listings;
using AddisHousing.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/listings")]
public class ListingsController : ControllerBase
{
    private readonly IListingsService _listingsService;

    public ListingsController(IListingsService listingsService)
    {
        _listingsService = listingsService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Search([FromQuery] ListingSearchQuery query, CancellationToken cancellationToken)
    {
        var result = await _listingsService.SearchApprovedAsync(query, cancellationToken);
        return Ok(result.Data);
    }

    [HttpGet("my")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> GetMyListings(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var ownerId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await _listingsService.GetOwnerListingsAsync(ownerId, cancellationToken);
        return Ok(result.Data);
    }

    [HttpGet("my/{id:guid}")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> GetMyListing(Guid id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var ownerId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await _listingsService.GetOwnerListingDetailAsync(ownerId, id, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetDetail(Guid id, CancellationToken cancellationToken)
    {
        var isAuthenticated = User.Identity?.IsAuthenticated ?? false;
        var result = await _listingsService.GetApprovedDetailAsync(id, isAuthenticated, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpGet("{id:guid}/photos/{photoId:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPhoto(Guid id, Guid photoId, CancellationToken cancellationToken)
    {
        var (stream, contentType) = await _listingsService.GetPhotoAsync(id, photoId, cancellationToken);
        if (stream is null || contentType is null)
        {
            return NotFound();
        }

        return File(stream, contentType);
    }

    [HttpPost]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> Create(
        [FromForm] CreateListingRequest request,
        [FromForm] List<IFormFile> photos,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var ownerId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var uploadFiles = photos.Select(f =>
            new PhotoUploadFile(f.FileName, f.ContentType, f.Length, f.OpenReadStream())).ToList();

        try
        {
            var result = await _listingsService.CreateListingAsync(ownerId, request, uploadFiles, cancellationToken);
            if (!result.Succeeded)
            {
                return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
            }

            return StatusCode(result.StatusCode, result.Data);
        }
        finally
        {
            foreach (var file in uploadFiles)
            {
                await file.Content.DisposeAsync();
            }
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateListingRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var ownerId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await _listingsService.UpdateListingAsync(ownerId, id, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpPost("{id:guid}/photos")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> AddPhotos(
        Guid id,
        [FromForm] List<IFormFile> photos,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var ownerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var uploadFiles = photos.Select(f =>
            new PhotoUploadFile(f.FileName, f.ContentType, f.Length, f.OpenReadStream())).ToList();

        try
        {
            var result = await _listingsService.AddPhotosAsync(ownerId, id, uploadFiles, cancellationToken);
            if (!result.Succeeded)
                return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

            return Ok(result.Data);
        }
        finally
        {
            foreach (var file in uploadFiles)
            {
                await file.Content.DisposeAsync();
            }
        }
    }

    [HttpDelete("{id:guid}/photos/{photoId:guid}")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> DeletePhoto(Guid id, Guid photoId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var ownerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _listingsService.DeletePhotoAsync(ownerId, id, photoId, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return Ok(result.Data);
    }

    [HttpPost("{id:guid}/resubmit")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> Resubmit(Guid id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var ownerId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await _listingsService.ResubmitListingAsync(ownerId, id, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpPost("{id:guid}/confirm-availability")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> ConfirmAvailability(Guid id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var ownerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _listingsService.ConfirmAvailabilityAsync(ownerId, id, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return Ok(result.Data);
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] UpdateListingStatusRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var ownerId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await _listingsService.SetLifecycleStatusAsync(ownerId, id, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpPost("{id:guid}/report")]
    [Authorize(Policy = "SeekerOnly")]
    public async Task<IActionResult> Report(
        Guid id,
        [FromBody] AddisHousing.Application.DTOs.Moderation.ReportListingRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var reporterId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await _listingsService.ReportListingAsync(reporterId, id, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
        }

        return StatusCode(result.StatusCode);
    }

    [HttpGet("{id:guid}/public-check")]
    [AllowAnonymous]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("AuthRateLimit")]
    public async Task<IActionResult> PublicCheck(
        Guid id,
        [FromServices] AddisHousing.Infrastructure.Persistence.AppDbContext db,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var listing = await db.Listings
            .Where(x => x.Id == id)
            .Select(x => new
            {
                listingId = x.Id,
                checkedByAddisHousing = x.InspectionStatus == AddisHousing.Domain.Enums.InspectionStatus.Approved,
                checkedDateUtc = x.ApprovedAtUtc,
                isAvailable = x.Status == AddisHousing.Domain.Enums.ListingStatus.Approved
                    && !x.IsHiddenForUnconfirmedAvailability
                    && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now),
                availabilityConfirmedAtUtc = x.AvailabilityConfirmedAtUtc
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (listing is null)
            return Problem(title: "Not Found", detail: "Listing code not found.", statusCode: StatusCodes.Status404NotFound);

        return Ok(listing);
    }
}
