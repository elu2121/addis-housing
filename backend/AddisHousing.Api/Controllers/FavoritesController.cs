using System.Security.Claims;
using AddisHousing.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/favorites")]
[Authorize]
public class FavoritesController : ControllerBase
{
    private readonly IFavoriteService _favoriteService;

    public FavoritesController(IFavoriteService favoriteService)
    {
        _favoriteService = favoriteService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _favoriteService.GetMyFavoritesAsync(userId, cancellationToken);
        return Ok(result.Data);
    }

    [HttpPost("{listingId:guid}")]
    public async Task<IActionResult> Add(Guid listingId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _favoriteService.AddAsync(userId, listingId, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return StatusCode(result.StatusCode);
    }

    [HttpDelete("{listingId:guid}")]
    public async Task<IActionResult> Remove(Guid listingId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        var result = await _favoriteService.RemoveAsync(userId, listingId, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return NoContent();
    }
}
