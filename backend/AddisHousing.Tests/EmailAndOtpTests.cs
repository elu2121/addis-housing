using System.Security.Cryptography;
using System.Text;
using AddisHousing.Application.DTOs.Auth;
using AddisHousing.Application.Interfaces;
using AddisHousing.Application.Services;
using AddisHousing.Domain.Entities;

namespace AddisHousing.Tests;

public class EmailAndOtpTests
{
    private sealed class FakeUserRepository : IUserRepository
    {
        public List<User> Users { get; } = [];
        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(Users.FirstOrDefault(u => u.Id == id));
        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) => Task.FromResult(Users.FirstOrDefault(u => string.Equals(u.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase)));
        public Task<User?> GetByPhoneAsync(string phone, CancellationToken cancellationToken = default) => Task.FromResult(Users.FirstOrDefault(u => u.Phone == phone));
        public Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) => Task.FromResult(Users.Any(u => string.Equals(u.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase)));
        public Task<bool> ExistsByPhoneAsync(string phone, CancellationToken cancellationToken = default) => Task.FromResult(Users.Any(u => u.Phone == phone));
        public Task AddAsync(User user, CancellationToken cancellationToken = default) { Users.Add(user); return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeOtpRepository : IPasswordResetOtpRepository
    {
        public List<PasswordResetOtp> Otps { get; } = [];
        public Task AddAsync(PasswordResetOtp otp, CancellationToken cancellationToken = default) { Otps.Add(otp); return Task.CompletedTask; }
        public Task<PasswordResetOtp?> GetLatestActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Otps.Where(x => x.UserId == userId && !x.IsUsed).OrderByDescending(x => x.CreatedAtUtc).FirstOrDefault());
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeEmailService : IEmailService
    {
        public List<(string To, string Subject, string Body)> Sent { get; } = [];
        public Task SendEmailAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
        {
            Sent.Add((toEmail, subject, body));
            return Task.CompletedTask;
        }
    }

    private sealed class FakePasswordHasher : IPasswordHasherService
    {
        public string HashPassword(User user, string password) => $"HASH:{password}";
        public bool VerifyPassword(User user, string hashedPassword, string providedPassword) => hashedPassword == $"HASH:{providedPassword}";
    }

    private sealed class FakeJwtTokenGenerator : IJwtTokenGenerator
    {
        public (string Token, DateTime ExpiresAtUtc) GenerateToken(User user) => ("fake-jwt", DateTime.UtcNow.AddHours(8));
    }

    private static (AuthService Service, FakeUserRepository Users, FakeOtpRepository Otps, FakeEmailService Emails) CreateSut()
    {
        var users = new FakeUserRepository();
        var otps = new FakeOtpRepository();
        var emails = new FakeEmailService();
        var service = new AuthService(users, new FakePasswordHasher(), new FakeJwtTokenGenerator(), emails, otps);
        return (service, users, otps, emails);
    }

    [Fact]
    public async Task RegisterAsync_WithEmail_SendsBilingualWelcomeEmail()
    {
        var (service, _, _, emails) = CreateSut();

        var result = await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Abebe",
            Email = "abebe@example.com",
            Password = "Password1",
            PreferredLanguage = "am",
            IsSeeker = true
        });

        Assert.True(result.Succeeded);
        Assert.Single(emails.Sent);
        Assert.Equal("abebe@example.com", emails.Sent[0].To);
        Assert.Contains("Welcome to Addis Housing", emails.Sent[0].Subject);
    }

    [Fact]
    public async Task ResetPasswordAsync_ValidOtp_UpdatesPasswordAndMarksUsed()
    {
        var (service, users, otps, emails) = CreateSut();
        users.Users.Add(new User { Id = Guid.NewGuid(), Email = "abebe@example.com", PasswordHash = "HASH:OldPass1", IsActive = true });

        await service.ForgotPasswordAsync(new ForgotPasswordRequest { Email = "abebe@example.com" });
        Assert.Single(emails.Sent);
        Assert.Single(otps.Otps);

        var otpCode = emails.Sent[0].Body.Split("OTP is: ")[1].Substring(0, 6);
        var reset = await service.ResetPasswordAsync(new ResetPasswordRequest
        {
            Email = "abebe@example.com",
            Otp = otpCode,
            NewPassword = "NewPassword1"
        });

        Assert.True(reset.Succeeded);
        Assert.True(otps.Otps[0].IsUsed);
        Assert.Equal("HASH:NewPassword1", users.Users[0].PasswordHash);
    }

    [Fact]
    public async Task ResetPasswordAsync_ExpiredOtp_ReturnsBadRequest()
    {
        var (service, users, otps, _) = CreateSut();
        var userId = Guid.NewGuid();
        users.Users.Add(new User { Id = userId, Email = "abebe@example.com", PasswordHash = "HASH:OldPass1", IsActive = true });
        otps.Otps.Add(new PasswordResetOtp
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            OtpHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("123456"))),
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1),
            IsUsed = false,
            CreatedAtUtc = DateTime.UtcNow.AddMinutes(-11)
        });

        var reset = await service.ResetPasswordAsync(new ResetPasswordRequest
        {
            Email = "abebe@example.com",
            Otp = "123456",
            NewPassword = "NewPassword1"
        });

        Assert.False(reset.Succeeded);
        Assert.Equal(400, reset.StatusCode);
    }

    [Fact]
    public async Task ResetPasswordAsync_WrongOtpAndMaxAttempts_EnforcesLimit()
    {
        var (service, users, otps, _) = CreateSut();
        var userId = Guid.NewGuid();
        users.Users.Add(new User { Id = userId, Email = "abebe@example.com", PasswordHash = "HASH:OldPass1", IsActive = true });
        otps.Otps.Add(new PasswordResetOtp
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            OtpHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("123456"))),
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10),
            IsUsed = false,
            FailedAttempts = 4,
            CreatedAtUtc = DateTime.UtcNow
        });

        var wrong = await service.ResetPasswordAsync(new ResetPasswordRequest
        {
            Email = "abebe@example.com",
            Otp = "000000",
            NewPassword = "NewPassword1"
        });
        Assert.False(wrong.Succeeded);
        Assert.Equal(5, otps.Otps[0].FailedAttempts);

        var locked = await service.ResetPasswordAsync(new ResetPasswordRequest
        {
            Email = "abebe@example.com",
            Otp = "123456",
            NewPassword = "NewPassword1"
        });
        Assert.False(locked.Succeeded);
        Assert.Equal("Maximum OTP attempts exceeded.", locked.ErrorDetail);
    }
}
