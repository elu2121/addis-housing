using AddisHousing.Application.DTOs.Auth;
using AddisHousing.Application.Interfaces;
using AddisHousing.Application.Services;
using AddisHousing.Domain.Entities;

namespace AddisHousing.Tests;

public class AuthServiceTests
{
    private sealed class FakeUserRepository : IUserRepository
    {
        public List<User> Users { get; } = [];

        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.FirstOrDefault(u => u.Id == id));

        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.FirstOrDefault(u => string.Equals(u.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase)));

        public Task<User?> GetByPhoneAsync(string phone, CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.FirstOrDefault(u => u.Phone == phone));

        public Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.Any(u => string.Equals(u.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase)));

        public Task<bool> ExistsByPhoneAsync(string phone, CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.Any(u => u.Phone == phone));

        public Task AddAsync(User user, CancellationToken cancellationToken = default)
        {
            Users.Add(user);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakePasswordHasher : IPasswordHasherService
    {
        public string HashPassword(User user, string password) => $"HASH:{password}";
        public bool VerifyPassword(User user, string hashedPassword, string providedPassword) =>
            hashedPassword == $"HASH:{providedPassword}";
    }

    private sealed class FakeJwtTokenGenerator : IJwtTokenGenerator
    {
        public (string Token, DateTime ExpiresAtUtc) GenerateToken(User user) =>
            ("fake-jwt-token", DateTime.UtcNow.AddHours(8));
    }

    private static AuthService CreateSut(FakeUserRepository? repo = null) =>
        new(repo ?? new FakeUserRepository(), new FakePasswordHasher(), new FakeJwtTokenGenerator());

    [Fact]
    public async Task RegisterAsync_ValidRequest_ReturnsCreatedWithToken()
    {
        var repo = new FakeUserRepository();
        var sut = CreateSut(repo);

        var result = await sut.RegisterAsync(new RegisterRequest
        {
            FullName = "Abebe Bikila",
            Email = "abebe@example.com",
            Password = "Password1",
            PreferredLanguage = "am",
            IsSeeker = true,
            IsOwner = false
        });

        Assert.True(result.Succeeded);
        Assert.Equal(201, result.StatusCode);
        Assert.NotNull(result.Data);
        Assert.Equal("fake-jwt-token", result.Data!.AccessToken);
        Assert.Single(repo.Users);
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ReturnsConflict()
    {
        var repo = new FakeUserRepository();
        repo.Users.Add(new User { Id = Guid.NewGuid(), Email = "abebe@example.com", PasswordHash = "HASH:Password1" });
        var sut = CreateSut(repo);

        var result = await sut.RegisterAsync(new RegisterRequest
        {
            FullName = "Abebe",
            Email = "ABEBE@example.com",
            Password = "Password1",
            IsSeeker = true
        });

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public async Task RegisterAsync_DuplicatePhone_ReturnsConflict()
    {
        var repo = new FakeUserRepository();
        repo.Users.Add(new User { Id = Guid.NewGuid(), Phone = "+251911223344", PasswordHash = "HASH:Password1" });
        var sut = CreateSut(repo);

        var result = await sut.RegisterAsync(new RegisterRequest
        {
            FullName = "Abebe",
            Phone = "+251911223344",
            Password = "Password1",
            IsOwner = true
        });

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ReturnsGenericUnauthorized()
    {
        var repo = new FakeUserRepository();
        repo.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            Email = "abebe@example.com",
            PasswordHash = "HASH:CorrectPass1",
            IsActive = true
        });
        var sut = CreateSut(repo);

        var result = await sut.LoginAsync(new LoginRequest
        {
            Identifier = "abebe@example.com",
            Password = "WrongPass1"
        });

        Assert.False(result.Succeeded);
        Assert.Equal(401, result.StatusCode);
        Assert.Equal("Invalid credentials.", result.ErrorDetail);
    }

    [Fact]
    public async Task LoginAsync_DeactivatedUser_ReturnsGenericUnauthorized()
    {
        var repo = new FakeUserRepository();
        repo.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            Email = "abebe@example.com",
            PasswordHash = "HASH:CorrectPass1",
            IsActive = false
        });
        var sut = CreateSut(repo);

        var result = await sut.LoginAsync(new LoginRequest
        {
            Identifier = "abebe@example.com",
            Password = "CorrectPass1"
        });

        Assert.False(result.Succeeded);
        Assert.Equal(401, result.StatusCode);
        Assert.Equal("Invalid credentials.", result.ErrorDetail);
    }

    [Fact]
    public async Task ChangePasswordAsync_WrongCurrentPassword_ReturnsBadRequest()
    {
        var userId = Guid.NewGuid();
        var repo = new FakeUserRepository();
        repo.Users.Add(new User
        {
            Id = userId,
            Email = "abebe@example.com",
            PasswordHash = "HASH:CurrentPass1",
            IsActive = true
        });
        var sut = CreateSut(repo);

        var result = await sut.ChangePasswordAsync(userId, new ChangePasswordRequest
        {
            CurrentPassword = "WrongCurrent1",
            NewPassword = "NewPassword1"
        });

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task CapabilityRule_AtLeastOneMustBeTrue()
    {
        var userId = Guid.NewGuid();
        var repo = new FakeUserRepository();
        repo.Users.Add(new User
        {
            Id = userId,
            FullName = "Abebe",
            IsSeeker = true,
            IsOwner = false,
            IsActive = true
        });
        var sut = CreateSut(repo);

        var registerResult = await sut.RegisterAsync(new RegisterRequest
        {
            FullName = "Test",
            Email = "test@example.com",
            Password = "Password1",
            IsSeeker = false,
            IsOwner = false
        });
        Assert.False(registerResult.Succeeded);
        Assert.Equal(400, registerResult.StatusCode);

        var updateResult = await sut.UpdateProfileAsync(userId, new UpdateProfileRequest
        {
            FullName = "Abebe",
            PreferredLanguage = "en",
            IsSeeker = false,
            IsOwner = false
        });
        Assert.False(updateResult.Succeeded);
        Assert.Equal(400, updateResult.StatusCode);
    }
}
