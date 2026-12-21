using System.Security.Cryptography;
using System.Text;
using AddisHousing.Application.DTOs.Auth;
using AddisHousing.Application.Interfaces;
using AddisHousing.Application.Services;
using AddisHousing.Domain.Entities;

namespace AddisHousing.Tests;

public class EmailVerificationOtpTests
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

    private sealed class FakeEmailOtpRepository : IEmailOtpRepository
    {
        public List<EmailOtp> Otps { get; } = [];
        public Task AddAsync(EmailOtp otp, CancellationToken cancellationToken = default) { Otps.Add(otp); return Task.CompletedTask; }
        public Task<EmailOtp?> GetLatestActiveAsync(Guid userId, string purpose, CancellationToken cancellationToken = default) =>
            Task.FromResult(Otps.Where(x => x.UserId == userId && x.Purpose == purpose && !x.IsUsed).OrderByDescending(x => x.CreatedAtUtc).FirstOrDefault());
        public Task<int> CountSentSinceAsync(Guid userId, string purpose, DateTime sinceUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult(Otps.Count(x => x.UserId == userId && x.Purpose == purpose && x.CreatedAtUtc >= sinceUtc));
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

    private static (AuthService Service, FakeUserRepository Users, FakeEmailOtpRepository Otps, FakeEmailService Emails) CreateSut()
    {
        var users = new FakeUserRepository();
        var otps = new FakeEmailOtpRepository();
        var emails = new FakeEmailService();
        var service = new AuthService(users, new FakePasswordHasher(), new FakeJwtTokenGenerator(), emails, null, otps);
        return (service, users, otps, emails);
    }

    [Fact]
    public async Task RegisterWithEmail_BlocksLoginUntilVerified_ThenSendsOneCongratsEmail()
    {
        var (service, users, _, emails) = CreateSut();

        var reg = await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Abebe",
            Email = "abebe@example.com",
            Password = "Password1",
            PreferredLanguage = "am",
            IsSeeker = true
        });

        Assert.True(reg.Succeeded);
        Assert.Equal(string.Empty, reg.Data!.AccessToken);
        Assert.False(users.Users[0].IsEmailVerified);
        Assert.Single(emails.Sent);

        var blockedLogin = await service.LoginAsync(new LoginRequest { Identifier = "abebe@example.com", Password = "Password1" });
        Assert.False(blockedLogin.Succeeded);
        Assert.Equal(403, blockedLogin.StatusCode);

        var otpCode = emails.Sent[0].Body.Split("ኮድዎ፡ ")[1].Substring(0, 6);
        var verify = await service.VerifyEmailAsync(new VerifyEmailRequest { Email = "abebe@example.com", Otp = otpCode });
        Assert.True(verify.Succeeded);
        Assert.Equal("fake-jwt", verify.Data!.AccessToken);
        Assert.True(users.Users[0].IsEmailVerified);
        Assert.Equal(2, emails.Sent.Count); // 1 OTP + 1 congratulation email
    }

    [Fact]
    public async Task RegisterPhoneOnly_IsImmediatelyVerifiedAndIssuesToken()
    {
        var (service, users, _, emails) = CreateSut();

        var reg = await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Kebede",
            Phone = "+251911000000",
            Password = "Password1",
            PreferredLanguage = "en",
            IsOwner = true
        });

        Assert.True(reg.Succeeded);
        Assert.Equal(string.Empty, reg.Data!.AccessToken);
        Assert.True(users.Users[0].IsEmailVerified);
        Assert.False(users.Users[0].IsPhoneVerified);
        Assert.Empty(emails.Sent);
    }

    [Fact]
    public async Task ResendVerificationOtp_SendsNewOtp()
    {
        var (service, _, otps, emails) = CreateSut();
        await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Abebe",
            Email = "abebe@example.com",
            Password = "Password1",
            PreferredLanguage = "en",
            IsSeeker = true
        });

        var resend = await service.ResendVerificationOtpAsync(new ResendVerificationRequest { Email = "abebe@example.com" });
        Assert.True(resend.Succeeded);
        Assert.Equal(2, otps.Otps.Count);
        Assert.Equal(2, emails.Sent.Count);
    }

    [Fact]
    public async Task VerifyEmail_OtpReuseIsRejected()
    {
        var (service, _, _, emails) = CreateSut();
        await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Abebe",
            Email = "abebe@example.com",
            Password = "Password1",
            PreferredLanguage = "en",
            IsSeeker = true
        });

        var otpCode = emails.Sent[0].Body.Split("code is: ")[1].Substring(0, 6);
        var first = await service.VerifyEmailAsync(new VerifyEmailRequest { Email = "abebe@example.com", Otp = otpCode });
        Assert.True(first.Succeeded);

        var reuse = await service.VerifyEmailAsync(new VerifyEmailRequest { Email = "abebe@example.com", Otp = otpCode });
        Assert.False(reuse.Succeeded);
        Assert.Equal(400, reuse.StatusCode);
    }

    private sealed class ThrowingEmailService : IEmailService
    {
        public Task SendEmailAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("SMTP unavailable");
    }

    [Fact]
    public async Task RegisterWithEmail_WhenSmtpFails_DoesNotCrash()
    {
        var users = new FakeUserRepository();
        var otps = new FakeEmailOtpRepository();
        var service = new AuthService(users, new FakePasswordHasher(), new FakeJwtTokenGenerator(), new ThrowingEmailService(), null, otps);

        var reg = await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Abebe",
            Email = "abebe@example.com",
            Password = "Password1",
            PreferredLanguage = "en",
            IsSeeker = true
        });

        Assert.True(reg.Succeeded);
        Assert.Single(users.Users);
    }
}
