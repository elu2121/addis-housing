using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AddisHousing.Domain.Entities;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/admin/fees")]
[Authorize(Policy = "AdminOnly")]
public class AdminFeesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AdminFeesController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        await EnsureSeededAsync(cancellationToken);
        var items = await _db.FeeSettings
            .AsNoTracking()
            .OrderBy(x => x.Key)
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpPut("{key}")]
    public async Task<IActionResult> Update(string key, [FromBody] UpdateFeeSettingRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var adminId))
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);

        await EnsureSeededAsync(cancellationToken);
        var decodedKey = Uri.UnescapeDataString(key);
        var setting = await _db.FeeSettings.FirstOrDefaultAsync(x => x.Key == decodedKey, cancellationToken);
        if (setting is null)
            return Problem(title: "Not Found", detail: $"Fee setting '{decodedKey}' not found.", statusCode: StatusCodes.Status404NotFound);

        if (request.Value < 0)
            return Problem(title: "Validation Error", detail: "Fee values cannot be negative.", statusCode: StatusCodes.Status400BadRequest);

        if (setting.IsPercent && request.Value > 100)
            return Problem(title: "Validation Error", detail: "Percentage values must be between 0 and 100.", statusCode: StatusCodes.Status400BadRequest);

        if ((decodedKey is "PriceCheck:HighAboveMedianPercent" or "PriceCheck:RentIncreaseWarningPercent")
            && (request.Value < 1 || request.Value > 100))
            return Problem(title: "Validation Error", detail: "Price check percentages must be between 1 and 100.", statusCode: StatusCodes.Status400BadRequest);

        if (string.IsNullOrWhiteSpace(request.Reason))
            return Problem(title: "Validation Error", detail: "A reason is required for every fee change.", statusCode: StatusCodes.Status400BadRequest);

        var oldValue = setting.Value;
        var warningOver50Percent = oldValue > 0 && Math.Abs(request.Value - oldValue) / oldValue > 0.5m;
        var now = DateTime.UtcNow;

        setting.Value = request.Value;
        setting.UpdatedAtUtc = now;
        setting.UpdatedByAdminId = adminId;

        _db.FeeSettingChangeLogs.Add(new FeeSettingChangeLog
        {
            Id = Guid.NewGuid(),
            Key = setting.Key,
            OldValue = oldValue,
            NewValue = request.Value,
            Reason = request.Reason.Trim(),
            ChangedByAdminId = adminId,
            ChangedAtUtc = now
        });

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = adminId,
            Action = "UpdateFeeSetting",
            TargetType = nameof(FeeSetting),
            TargetId = setting.Key,
            Reason = $"{oldValue} -> {request.Value}. Reason: {request.Reason.Trim()}",
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(new { setting, warningOver50Percent });
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory(CancellationToken cancellationToken)
    {
        var items = await _db.FeeSettingChangeLogs
            .AsNoTracking()
            .OrderByDescending(x => x.ChangedAtUtc)
            .Take(200)
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    private async Task EnsureSeededAsync(CancellationToken cancellationToken)
    {
        if (await _db.FeeSettings.AnyAsync(cancellationToken))
            return;

        var now = DateTime.UtcNow;
        var defaults = new List<FeeSetting>
        {
            new() { Key = "Posting:PeriodDays", Value = 15, Description = "Posting period (days)", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Fees:Rent:15", Value = _config.GetValue("Fees:Rent:15", 300m), Description = "Base rent fee (ETB)", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Fees:Sale:15", Value = _config.GetValue("Fees:Sale:15", 600m), Description = "Base sale fee (ETB)", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Fees:DoubleThreshold:Rent", Value = _config.GetValue("Fees:DoubleThreshold:Rent", 50000m), Description = "Monthly rent threshold above which base fee doubles (ETB)", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Fees:DoubleThreshold:Sale", Value = _config.GetValue("Fees:DoubleThreshold:Sale", 15000000m), Description = "Sale price threshold above which base fee doubles (ETB)", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Fees:TierAddOn:Rent:Featured", Value = _config.GetValue("Fees:TierAddOn:Rent:Featured", 50m), Description = "Rent Featured add-on (ETB)", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Fees:TierAddOn:Rent:Premium", Value = _config.GetValue("Fees:TierAddOn:Rent:Premium", 100m), Description = "Rent Premium add-on (ETB)", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Fees:TierAddOn:Sale:Featured", Value = _config.GetValue("Fees:TierAddOn:Sale:Featured", 100m), Description = "Sale Featured add-on (ETB)", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Fees:TierAddOn:Sale:Premium", Value = _config.GetValue("Fees:TierAddOn:Sale:Premium", 200m), Description = "Sale Premium add-on (ETB)", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Fees:Express:Rent", Value = _config.GetValue("Fees:Express:Rent", 300m), Description = "Express add-on for rent (ETB)", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Fees:Express:Sale", Value = _config.GetValue("Fees:Express:Sale", 600m), Description = "Express add-on for sale (ETB)", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Express:DailyLimit", Value = _config.GetValue("Express:DailyLimit", 10m), Description = "Express daily limit", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Fees:SeekerCheck", Value = _config.GetValue("Fees:SeekerCheck", 150m), Description = "Paid availability check fee (ETB)", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Booking:CommissionPercent", Value = 5m, Description = "Dorm booking commission (%)", IsPercent = true, UpdatedAtUtc = now },
            new() { Key = "Discount:Tier2Percent", Value = 20m, Description = "Discount for 2nd-4th paid listing (%)", IsPercent = true, UpdatedAtUtc = now },
            new() { Key = "Discount:Tier3Percent", Value = 40m, Description = "Discount for 5th+ paid listing (%)", IsPercent = true, UpdatedAtUtc = now },
            new() { Key = "Discount:Tier2MinListings", Value = 1m, Description = "Prior paid listings required for tier 2 discount", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Discount:Tier3MinListings", Value = 4m, Description = "Prior paid listings required for tier 3 discount", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Price:MinRent", Value = 1000m, Description = "Minimum rent price (ETB)", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Price:MinSale", Value = 500000m, Description = "Minimum sale price (ETB)", IsPercent = false, UpdatedAtUtc = now },
            new() { Key = "Price:IncreaseApprovalPercent", Value = 10m, Description = "Price increase requiring Admin approval (%)", IsPercent = true, UpdatedAtUtc = now },
            new() { Key = "PriceCheck:HighAboveMedianPercent", Value = 30m, Description = "Warn/flag price above neighborhood median (%)", IsPercent = true, UpdatedAtUtc = now },
            new() { Key = "PriceCheck:RentIncreaseWarningPercent", Value = 11.5m, Description = "Warn/flag monthly rent increase above (%)", IsPercent = true, UpdatedAtUtc = now }
        };

        _db.FeeSettings.AddRange(defaults);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public class UpdateFeeSettingRequest
{
    public decimal Value { get; set; }

    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}
