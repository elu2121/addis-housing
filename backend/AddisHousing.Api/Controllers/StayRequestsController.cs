using System.Security.Claims;
using AddisHousing.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/stay-requests")]
[Authorize]
public class StayRequestsController : ControllerBase
{
    private readonly StayRequestService _service;

    public StayRequestsController(StayRequestService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStayRequestDto request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();
        var result = await _service.CreateAsync(userId, request, cancellationToken);
        return result.Succeeded ? StatusCode(result.StatusCode, result.Data) : Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();
        var result = await _service.GetMineAsync(userId, cancellationToken);
        return Ok(result.Data);
    }

    [HttpGet("owner")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> ForOwner(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var ownerId))
            return Unauthorized();
        var result = await _service.GetForOwnerAsync(ownerId, cancellationToken);
        return Ok(result.Data);
    }

    [HttpPost("{id:guid}/accept")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> Accept(Guid id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var ownerId))
            return Unauthorized();
        var result = await _service.AcceptAsync(ownerId, id, cancellationToken);
        return result.Succeeded ? Ok(result.Data) : Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> Reject(Guid id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var ownerId))
            return Unauthorized();
        var result = await _service.RejectAsync(ownerId, id, cancellationToken);
        return result.Succeeded ? Ok(result.Data) : Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();
        var result = await _service.CancelAsync(userId, id, cancellationToken);
        return result.Succeeded ? Ok(result.Data) : Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
    }
}
