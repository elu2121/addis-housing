using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/admin/audit-logs")]
[Authorize(Policy = "AdminOnly")]
public class AdminAuditLogsController : ControllerBase
{
    private const int PageSize = 20;

    [HttpGet]
    public async Task<IActionResult> GetLogs(
        [FromServices] AppDbContext db,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null,
        [FromQuery] string? action = null,
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        if (page < 1) page = 1;

        var query = db.AuditLogs.AsNoTracking().AsQueryable();
        if (from.HasValue)
            query = query.Where(x => x.CreatedAtUtc >= from.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        if (to.HasValue)
            query = query.Where(x => x.CreatedAtUtc <= to.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc));
        if (!string.IsNullOrWhiteSpace(action))
        {
            var act = action.Trim();
            query = query.Where(x => x.Action.Contains(act));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var logs = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        var actorIds = logs.Select(x => x.ActorUserId).Distinct().ToList();
        var userNames = await db.Users
            .AsNoTracking()
            .Where(u => actorIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);

        var items = logs.Select(x => new
        {
            id = x.Id,
            createdAtUtc = x.CreatedAtUtc,
            actorName = userNames.TryGetValue(x.ActorUserId, out var name) ? name : "System",
            action = x.Action,
            targetType = x.TargetType,
            targetId = x.TargetId,
            reason = x.Reason
        }).ToList();

        return Ok(new { page, pageSize = PageSize, totalCount, items });
    }
}
