using System.Security.Claims;
using AddisHousing.Application.DTOs.Matching;
using AddisHousing.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/housing-needs")]
[Authorize(Policy = "SeekerOnly")]
public class HousingNeedsController : ControllerBase
{
    private readonly IHousingNeedService _housingNeedService;

    public HousingNeedsController(IHousingNeedService housingNeedService)
    {
        _housingNeedService = housingNeedService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var seekerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _housingNeedService.GetMyNeedsAsync(seekerId, cancellationToken);
        return Ok(result.Data);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] UpsertHousingNeedRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var seekerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _housingNeedService.CreateAsync(seekerId, request, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return StatusCode(result.StatusCode, result.Data);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpsertHousingNeedRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var seekerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _housingNeedService.UpdateAsync(seekerId, id, request, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return Ok(result.Data);
    }

    [HttpPatch("{id:guid}/pause")]
    public async Task<IActionResult> Pause(Guid id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var seekerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _housingNeedService.SetActiveAsync(seekerId, id, false, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return Ok(result.Data);
    }

    [HttpPatch("{id:guid}/resume")]
    public async Task<IActionResult> Resume(Guid id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var seekerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _housingNeedService.SetActiveAsync(seekerId, id, true, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return Ok(result.Data);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var seekerId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _housingNeedService.DeleteAsync(seekerId, id, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return NoContent();
    }
}
