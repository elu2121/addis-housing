using AddisHousing.Api.Controllers;
using AddisHousing.Domain.Entities;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AddisHousing.Tests;

public class AdminAuditLogsTests
{
    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"AddisHousing_AuditTests_{Guid.NewGuid()}")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public void Controller_RequiresAdminOnlyPolicy()
    {
        var attr = typeof(AdminAuditLogsController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .FirstOrDefault();

        Assert.NotNull(attr);
        Assert.Equal("AdminOnly", attr!.Policy);
    }

    [Fact]
    public async Task GetLogs_ReturnsNewestFirst_InPagesOf20()
    {
        using var db = CreateDb();
        var admin = new User { Id = Guid.NewGuid(), FullName = "Admin User", Email = "admin@test.local", IsAdmin = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        db.Users.Add(admin);

        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (var i = 1; i <= 25; i++)
        {
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                ActorUserId = admin.Id,
                Action = $"Action_{i:00}",
                TargetType = "Listing",
                TargetId = i.ToString(),
                Reason = $"Reason {i}",
                CreatedAtUtc = start.AddMinutes(i)
            });
        }
        await db.SaveChangesAsync();

        var controller = new AdminAuditLogsController();
        var page1 = await controller.GetLogs(db, page: 1);
        var ok1 = Assert.IsType<OkObjectResult>(page1);
        var json1 = System.Text.Json.JsonSerializer.Serialize(ok1.Value);
        using var doc1 = System.Text.Json.JsonDocument.Parse(json1);
        Assert.Equal(25, doc1.RootElement.GetProperty("totalCount").GetInt32());
        Assert.Equal(20, doc1.RootElement.GetProperty("items").GetArrayLength());
        Assert.Equal("Action_25", doc1.RootElement.GetProperty("items")[0].GetProperty("action").GetString());

        var page2 = await controller.GetLogs(db, page: 2);
        var ok2 = Assert.IsType<OkObjectResult>(page2);
        var json2 = System.Text.Json.JsonSerializer.Serialize(ok2.Value);
        using var doc2 = System.Text.Json.JsonDocument.Parse(json2);
        Assert.Equal(5, doc2.RootElement.GetProperty("items").GetArrayLength());
        Assert.Equal("Action_05", doc2.RootElement.GetProperty("items")[0].GetProperty("action").GetString());
    }
}
