using System.Security.Claims;
using AddisHousing.Application.DTOs.Checker;
using AddisHousing.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/checker")]
[Authorize(Policy = "CheckerOnly")]
public class CheckerController : ControllerBase
{
    private readonly ICheckerService _checkerService;

    public CheckerController(ICheckerService checkerService)
    {
        _checkerService = checkerService;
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
}
