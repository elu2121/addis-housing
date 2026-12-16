using System.Security.Claims;
using AddisHousing.Application.DTOs.Moderation;
using AddisHousing.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/verification")]
[Authorize]
public class VerificationController : ControllerBase
{
    private readonly IVerificationService _verificationService;

    public VerificationController(IVerificationService verificationService)
    {
        _verificationService = verificationService;
    }

    [HttpPost]
    public async Task<IActionResult> Submit(
        [FromForm] SubmitVerificationRequest request,
        [FromForm] IFormFile frontPhoto,
        [FromForm] IFormFile? backPhoto,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var frontUpload = new PhotoUploadFile(frontPhoto.FileName, frontPhoto.ContentType, frontPhoto.Length, frontPhoto.OpenReadStream());
        PhotoUploadFile? backUpload = backPhoto is not null
            ? new PhotoUploadFile(backPhoto.FileName, backPhoto.ContentType, backPhoto.Length, backPhoto.OpenReadStream())
            : null;

        try
        {
            var result = await _verificationService.SubmitAsync(userId, request, frontUpload, backUpload, cancellationToken);
            if (!result.Succeeded)
            {
                return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
            }

            return StatusCode(result.StatusCode, result.Data);
        }
        finally
        {
            await frontUpload.Content.DisposeAsync();
            if (backUpload is not null)
            {
                await backUpload.Content.DisposeAsync();
            }
        }
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMyStatus(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await _verificationService.GetMyStatusAsync(userId, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpGet("{submissionId:guid}/photos/{side}")]
    public async Task<IActionResult> GetDocumentPhoto(Guid submissionId, string side, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var requesterId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var isAdmin = string.Equals(User.FindFirstValue("is_admin"), "true", StringComparison.OrdinalIgnoreCase);
        var result = await _verificationService.GetDocumentPhotoAsync(submissionId, side, requesterId, isAdmin, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
        }

        return File(result.Data.Stream, result.Data.ContentType);
    }
}
