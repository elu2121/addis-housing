using System.Net;
using System.Text;
using AddisHousing.Application.DTOs.Auth;
using AddisHousing.Application.Interfaces;
using AddisHousing.Application.Services;
using AddisHousing.Domain.Entities;
using AddisHousing.Infrastructure.Sms;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace AddisHousing.Tests;

public class PhoneVerificationOtpTests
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

    private sealed class FakeOtpRepository : IEmailOtpRepository
    {
        public List<EmailOtp> Otps { get; } = [];
        public Task AddAsync(EmailOtp otp, CancellationToken cancellationToken = default) { Otps.Add(otp); return Task.CompletedTask; }
        public Task<EmailOtp?> GetLatestActiveAsync(Guid userId, string purpose, CancellationToken cancellationToken = default) =>
            Task.FromResult(Otps.Where(x => x.UserId == userId && x.Purpose == purpose && !x.IsUsed).OrderByDescending(x => x.CreatedAtUtc).FirstOrDefault());
        public Task<int> CountSentSinceAsync(Guid userId, string purpose, DateTime sinceUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult(Otps.Count(x => x.UserId == userId && x.Purpose == purpose && x.CreatedAtUtc >= sinceUtc));
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeSmsSender : ISmsSender
    {
        public List<(string To, string Message)> Sent { get; } = [];
        public bool ShouldThrow { get; set; }

        public Task<bool> SendSmsAsync(string toPhone, string message, CancellationToken cancellationToken = default)
        {
            if (ShouldThrow) throw new HttpRequestException("SMS provider down");
            Sent.Add((toPhone, message));
            return Task.FromResult(true);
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

    private sealed class StubHttpMessageHandler(string responseBody, HttpStatusCode statusCode = HttpStatusCode.OK) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
            });
    }

    private static (AuthService Service, FakeUserRepository Users, FakeOtpRepository Otps, FakeSmsSender Sms) CreateSut()
    {
        var users = new FakeUserRepository();
        var otps = new FakeOtpRepository();
        var sms = new FakeSmsSender();
        var service = new AuthService(users, new FakePasswordHasher(), new FakeJwtTokenGenerator(), null, null, otps, sms);
        return (service, users, otps, sms);
    }

    [Fact]
    public void NormalizePhone_Treats09And07And251AsSameFormat()
    {
        Assert.Equal("+251911223344", AuthService.NormalizePhone("0911223344"));
        Assert.Equal("+251911223344", AuthService.NormalizePhone("+251911223344"));
        Assert.Equal("+251711223344", AuthService.NormalizePhone("0711223344"));
        Assert.Equal("+251711223344", AuthService.NormalizePhone("+251711223344"));
    }

    [Fact]
    public async Task RegisterPhoneOnly_SavesUnverified_BlocksLogin_VerifiesWithOtp_RejectsReuse()
    {
        var (service, users, _, sms) = CreateSut();

        var reg = await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Tigist",
            Phone = "0911223344",
            Password = "Password1",
            PreferredLanguage = "en",
            IsSeeker = true
        });

        Assert.True(reg.Succeeded);
        Assert.Equal(string.Empty, reg.Data!.AccessToken);
        Assert.Equal("+251911223344", users.Users[0].Phone);
        Assert.False(users.Users[0].IsPhoneVerified);
        Assert.Single(sms.Sent);

        var blocked = await service.LoginAsync(new LoginRequest { Identifier = "+251911223344", Password = "Password1" });
        Assert.False(blocked.Succeeded);
        Assert.Equal(403, blocked.StatusCode);

        var otp = sms.Sent[0].Message.Split("code is: ")[1][..6];
        var verify = await service.VerifyPhoneAsync(new VerifyPhoneRequest { Phone = "0911223344", Otp = otp });
        Assert.True(verify.Succeeded);
        Assert.Equal("fake-jwt", verify.Data!.AccessToken);
        Assert.True(users.Users[0].IsPhoneVerified);

        var reuse = await service.VerifyPhoneAsync(new VerifyPhoneRequest { Phone = "+251911223344", Otp = otp });
        Assert.False(reuse.Succeeded);
        Assert.Equal(400, reuse.StatusCode);
    }

    [Fact]
    public async Task ResendPhoneVerification_Enforces60sCooldownAndDailyLimitOf5()
    {
        var (service, users, otps, sms) = CreateSut();
        await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Dawit",
            Phone = "0711223344",
            Password = "Password1",
            IsOwner = true
        });

        // Immediate resend within 60s -> 429
        var tooSoon = await service.ResendPhoneVerificationOtpAsync(new ResendPhoneVerificationRequest { Phone = "0711223344" });
        Assert.False(tooSoon.Succeeded);
        Assert.Equal(429, tooSoon.StatusCode);

        // Simulate 5 codes already sent today with latest older than 60s -> 429
        otps.Otps[0].CreatedAtUtc = DateTime.UtcNow.AddMinutes(-5);
        for (var i = 0; i < 4; i++)
        {
            otps.Otps.Add(new EmailOtp
            {
                Id = Guid.NewGuid(),
                UserId = users.Users[0].Id,
                Purpose = "PhoneVerification",
                OtpHash = "HASH",
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10),
                CreatedAtUtc = DateTime.UtcNow.AddMinutes(-10 - i)
            });
        }

        var dailyCap = await service.ResendPhoneVerificationOtpAsync(new ResendPhoneVerificationRequest { Phone = "+251711223344" });
        Assert.False(dailyCap.Succeeded);
        Assert.Equal(429, dailyCap.StatusCode);
        Assert.Single(sms.Sent);
    }

    [Fact]
    public async Task RegisterPhoneOnly_WhenSmsFails_KeepsAccountAndAllowsResend()
    {
        var (service, users, otps, sms) = CreateSut();
        sms.ShouldThrow = true;

        var reg = await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Hanna",
            Phone = "0922334455",
            Password = "Password1",
            IsSeeker = true
        });

        Assert.True(reg.Succeeded);
        Assert.Single(users.Users);
        Assert.False(users.Users[0].IsPhoneVerified);
        Assert.Empty(sms.Sent);

        otps.Otps[0].CreatedAtUtc = DateTime.UtcNow.AddMinutes(-2);
        sms.ShouldThrow = false;

        var resend = await service.ResendPhoneVerificationOtpAsync(new ResendPhoneVerificationRequest { Phone = "+251922334455" });
        Assert.True(resend.Succeeded);
        Assert.Single(sms.Sent);
    }

    [Fact]
    public async Task AfroMessageSmsSender_Http200WithAcknowledgeError_ReturnsFalse()
    {
        var handler = new StubHttpMessageHandler("""{"acknowledge":"error","response":{"errors":["invalid number"]}}""");
        var httpClient = new HttpClient(handler);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["AfroMessage:Token"] = "test-token" })
            .Build();

        var sender = new AfroMessageSmsSender(httpClient, config, NullLogger<AfroMessageSmsSender>.Instance);
        var ok = await sender.SendSmsAsync("+251911223344", "Test message");

        Assert.False(ok);
    }
}
