using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/admin/registry")]
[Authorize(Policy = "AdminOnly")]
public class RegistryController : ControllerBase
{
    private readonly SimulatedRegistryService _service;

    public RegistryController(SimulatedRegistryService service)
    {
        _service = service;
    }

    [HttpGet("queue")]
    public async Task<IActionResult> Queue([FromServices] AppDbContext db, CancellationToken cancellationToken)
    {
        var items = await db.Listings
            .AsNoTracking()
            .Where(x => x.IsPaid)
            .OrderByDescending(x => x.UpdatedAtUtc)
            .Select(x => new
            {
                x.Id,
                x.Title,
                x.OwnerFullName,
                x.OwnerNationalIdLast4,
                x.HouseNumber,
                RegistryStatus = x.RegistryStatus.ToString(),
                x.RegistryResultNote,
                x.RegistryRequestedAtUtc,
                x.RegistryRespondedAtUtc,
                Status = x.Status.ToString()
            })
            .ToListAsync(cancellationToken);

        return Ok(new { banner = SimulatedRegistryService.SimulationBanner, items });
    }

    [HttpPost("listings/{id:guid}/check")]
    public async Task<IActionResult> Check(Guid id, CancellationToken cancellationToken)
    {
        var result = await _service.CheckListingAsync(id, cancellationToken);
        return result.Succeeded ? Ok(result.Data) : Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
    }
}
