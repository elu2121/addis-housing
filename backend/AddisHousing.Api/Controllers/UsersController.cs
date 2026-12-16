using System.Security.Claims;
using AddisHousing.Application.DTOs.Auth;
using AddisHousing.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IAuthService _authService;

    public UsersController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var sub = User.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var userId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await _authService.GetProfileAsync(userId, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(
                title: result.ErrorTitle,
                detail: result.ErrorDetail,
                statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var sub = User.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var userId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await _authService.UpdateProfileAsync(userId, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(
                title: result.ErrorTitle,
                detail: result.ErrorDetail,
                statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }
}
