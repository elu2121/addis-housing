using AddisHousing.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/reference-data")]
[AllowAnonymous]
public class ReferenceDataController : ControllerBase
{
    private readonly IListingsService _listingsService;

    public ReferenceDataController(IListingsService listingsService)
    {
        _listingsService = listingsService;
    }

    [HttpGet("property-types")]
    public async Task<IActionResult> GetPropertyTypes(CancellationToken cancellationToken)
    {
        var result = await _listingsService.GetPropertyTypesAsync(cancellationToken);
        return Ok(result.Data);
    }

    [HttpGet("neighborhoods")]
    public async Task<IActionResult> GetNeighborhoods(CancellationToken cancellationToken)
    {
        var result = await _listingsService.GetNeighborhoodsAsync(cancellationToken);
        return Ok(result.Data);
    }

    [HttpGet("facilities")]
    public async Task<IActionResult> GetFacilities(CancellationToken cancellationToken)
    {
        var result = await _listingsService.GetFacilitiesAsync(cancellationToken);
        return Ok(result.Data);
    }
}
