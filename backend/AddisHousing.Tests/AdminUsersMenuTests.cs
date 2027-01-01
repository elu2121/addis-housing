using System.Security.Claims;
using System.Text.Json;
using AddisHousing.Api.Controllers;
using AddisHousing.Application.DTOs.Auth;
using AddisHousing.Application.Interfaces;
using AddisHousing.Application.Services;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AddisHousing.Tests;

public class AdminUsersMenuTests
{
    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"AddisHousing_AdminUsers_{Guid.NewGuid()}")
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
    public void UserEndpoints_RequireAdminOnlyPolicy_AndAllowNoAnonymous()
    {
        var classAttr = typeof(AdminController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .FirstOrDefault();

        Assert.NotNull(classAttr);
        Assert.Equal("AdminOnly", classAttr!.Policy);

        string[] methodNames = [nameof(AdminController.GetUsers), nameof(AdminController.GetUserDetail), nameof(AdminController.ToggleUserActive)];
        foreach (var name in methodNames)
        {
            var method = typeof(AdminController).GetMethod(name);
            Assert.NotNull(method);
            Assert.Empty(method!.GetCustomAttributes(typeof(AllowAnonymousAttribute), inherit: true));
        }
    }

    [Fact]
    public async Task GetUsers_And_GetUserDetail_NeverReturnPasswords()
    {
        using var db = CreateDb();
        var adminId = Guid.NewGuid();
        var bole = new Neighborhood { Id = 1, SubCity = "Bole", NameEn = "Bole", NameAm = "ቦሌ", IsActive = true };
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Test User",
            Email = "user@test.local",
            Phone = "0911223344",
            PasswordHash = "SUPER_SECRET_HASH_VALUE",
            IsActive = true,
            IsOwner = true,
            IsSeeker = true,
            VerificationStatus = VerificationStatus.Verified,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.Neighborhoods.Add(bole);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var controller = CreateController(db, adminId);

        var listResult = Assert.IsType<OkObjectResult>(await controller.GetUsers(default));
        var listJson = JsonSerializer.Serialize(listResult.Value);
        Assert.DoesNotContain("password", listJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SUPER_SECRET_HASH_VALUE", listJson);

        var detailResult = Assert.IsType<OkObjectResult>(await controller.GetUserDetail(user.Id, default));
        var detailJson = JsonSerializer.Serialize(detailResult.Value);
        Assert.DoesNotContain("password", detailJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SUPER_SECRET_HASH_VALUE", detailJson);
    }

    [Fact]
    public async Task ToggleUserActive_AdminCannotDeactivateSelf()
    {
        using var db = CreateDb();
        var admin = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Admin User",
            Email = "admin@test.local",
            IsAdmin = true,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        var controller = CreateController(db, admin.Id);
        var res = await controller.ToggleUserActive(admin.Id, default);

        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status400BadRequest, obj.StatusCode);
        Assert.True((await db.Users.FindAsync(admin.Id))!.IsActive);
        Assert.Empty(db.AuditLogs);
    }

    [Fact]
    public async Task ToggleUserActive_DeactivateAndActivate_RecordedInSystemLog()
    {
        using var db = CreateDb();
        var adminId = Guid.NewGuid();
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Regular User",
            Email = "regular@test.local",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var controller = CreateController(db, adminId);

        // Deactivate
        var deactivateRes = Assert.IsType<OkObjectResult>(await controller.ToggleUserActive(user.Id, default));
        Assert.False((await db.Users.FindAsync(user.Id))!.IsActive);

        // Activate
        var activateRes = Assert.IsType<OkObjectResult>(await controller.ToggleUserActive(user.Id, default));
        Assert.True((await db.Users.FindAsync(user.Id))!.IsActive);

        var logs = await db.AuditLogs
            .Where(a => a.Action == "UpdateUserStatus" && a.TargetId == user.Id.ToString() && a.ActorUserId == adminId)
            .OrderBy(a => a.CreatedAtUtc)
            .ToListAsync();

        Assert.Equal(2, logs.Count);
        Assert.Equal("Deactivated user account", logs[0].Reason);
        Assert.Equal("Activated user account", logs[1].Reason);
    }

    [Fact]
    public async Task LoginAsync_RejectsDeactivatedUser()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Inactive User",
            Email = "inactive@test.local",
            PasswordHash = "hash:Valid123",
            IsActive = false,
            IsEmailVerified = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var authService = new AuthService(
            new SingleUserRepository(user),
            new StubPasswordHasher(),
            new StubJwtTokenGenerator());

        var result = await authService.LoginAsync(new LoginRequest
        {
            Identifier = "inactive@test.local",
            Password = "Valid123"
        });

        Assert.False(result.Succeeded);
        Assert.Equal(401, result.StatusCode);
    }

    private sealed class SingleUserRepository(User user) : IUserRepository
    {
        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(user.Id == id ? user : null);
        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
            Task.FromResult(string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase) ? user : null);
        public Task<User?> GetByPhoneAsync(string phone, CancellationToken cancellationToken = default) =>
            Task.FromResult(user.Phone == phone ? user : null);
        public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
        public Task<bool> ExistsByPhoneAsync(string phone, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
        public Task AddAsync(User u, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubPasswordHasher : IPasswordHasherService
    {
        public string HashPassword(User user, string password) => $"hash:{password}";
        public bool VerifyPassword(User user, string passwordHash, string providedPassword) =>
            passwordHash == $"hash:{providedPassword}";
    }

    private sealed class StubJwtTokenGenerator : IJwtTokenGenerator
    {
        public (string Token, DateTime ExpiresAtUtc) GenerateToken(User user) =>
            ("test-token", DateTime.UtcNow.AddHours(1));
    }
}
