using AddisHousing.Api.Controllers;
using AddisHousing.Application.DTOs.Checker;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Xunit;

namespace AddisHousing.Tests;

public class ManageCheckersTests
{
    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"AddisHousing_ManageCheckers_{Guid.NewGuid()}")
            .Options;
        return new AppDbContext(options);
    }

    private static AdminController CreateController(AppDbContext db, Guid adminId)
    {
        var controller = new AdminController(null!, null!, db);
        var identity = new ClaimsIdentity([new Claim("sub", adminId.ToString())], "Test");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
        return controller;
    }

    [Fact]
    public void AdminController_RequiresAdminOnlyPolicy()
    {
        var attr = typeof(AdminController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .FirstOrDefault();

        Assert.NotNull(attr);
        Assert.Equal("AdminOnly", attr!.Policy);
    }

    [Fact]
    public async Task UpdateChecker_UpdatesFields_AndWritesAuditLog()
    {
        using var db = CreateDb();
        var adminId = Guid.NewGuid();
        var bole = new Neighborhood { Id = 1, SubCity = "Bole", NameEn = "Bole", NameAm = "ቦሌ", IsActive = true };
        var checker = new User { Id = Guid.NewGuid(), FullName = "Old Name", Email = "c@t.local", Phone = "0911000000", IsChecker = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        db.Neighborhoods.Add(bole);
        db.Users.Add(checker);
        await db.SaveChangesAsync();

        var controller = CreateController(db, adminId);
        var res = await controller.UpdateChecker(checker.Id, new AdminController.UpdateCheckerRequest("New Name", "0912345678", bole.Id), default);

        Assert.IsType<OkObjectResult>(res);
        var updated = await db.Users.FindAsync(checker.Id);
        Assert.Equal("New Name", updated!.FullName);
        Assert.Equal("0912345678", updated.Phone);
        Assert.Equal(bole.Id, updated.NeighborhoodId);
        Assert.True(await db.AuditLogs.AnyAsync(a => a.Action == "UpdateChecker" && a.TargetId == checker.Id.ToString()));
    }

    [Fact]
    public async Task ReassignChecker_MovesWaitingHouse_AndWritesAuditLog()
    {
        using var db = CreateDb();
        var adminId = Guid.NewGuid();
        var owner = new User { Id = Guid.NewGuid(), FullName = "Owner", Email = "o@t.local", IsOwner = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        var oldChecker = new User { Id = Guid.NewGuid(), FullName = "Inactive", Email = "old@t.local", IsChecker = true, IsActive = false, CreatedAtUtc = DateTime.UtcNow };
        var newChecker = new User { Id = Guid.NewGuid(), FullName = "Active", Email = "new@t.local", IsChecker = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = owner.Id,
            Title = "Waiting House",
            NeighborhoodId = 1,
            PropertyTypeId = 1,
            AssignedCheckerId = oldChecker.Id,
            InspectionStatus = InspectionStatus.Assigned,
            IsPaid = true,
            Status = ListingStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        db.Users.AddRange(owner, oldChecker, newChecker);
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var controller = CreateController(db, adminId);
        var res = await controller.ReassignChecker(listing.Id, new AssignCheckerRequest { CheckerId = newChecker.Id }, default);

        Assert.IsType<OkObjectResult>(res);
        Assert.Equal(newChecker.Id, (await db.Listings.FindAsync(listing.Id))!.AssignedCheckerId);
        Assert.True(await db.AuditLogs.AnyAsync(a => a.Action == "ReassignChecker" && a.TargetId == listing.Id.ToString()));
    }

    [Fact]
    public async Task GetCheckerAssignments_ReturnsExactCounts()
    {
        using var db = CreateDb();
        var bole = new Neighborhood { Id = 1, SubCity = "Bole", NameEn = "Bole", NameAm = "ቦሌ", IsActive = true };
        var checker = new User { Id = Guid.NewGuid(), FullName = "C1", Email = "c1@t.local", IsChecker = true, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        var listing = new Listing { Id = Guid.NewGuid(), Title = "House 1", NeighborhoodId = 1, Neighborhood = bole, PropertyTypeId = 1, Status = ListingStatus.Pending, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
        db.Neighborhoods.Add(bole);
        db.Users.Add(checker);
        db.Listings.Add(listing);
        db.ListingInspections.Add(new ListingInspection { Id = Guid.NewGuid(), ListingId = listing.Id, Listing = listing, CheckerId = checker.Id, VisitDate = DateOnly.FromDateTime(DateTime.UtcNow), Status = InspectionStatus.Assigned, CreatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var controller = CreateController(db, Guid.NewGuid());
        var res = Assert.IsType<OkObjectResult>(await controller.GetCheckerAssignments(checker.Id, default));
        using var doc = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(res.Value));
        Assert.Equal(1, doc.RootElement.GetProperty("openCount").GetInt32());
        Assert.Equal(0, doc.RootElement.GetProperty("completedCount").GetInt32());
        Assert.Equal(0, doc.RootElement.GetProperty("rejectedCount").GetInt32());
    }
}
