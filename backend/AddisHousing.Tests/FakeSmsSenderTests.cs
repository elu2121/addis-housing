using AddisHousing.Infrastructure.Sms;
using Microsoft.Extensions.Logging.Abstractions;

namespace AddisHousing.Tests;

public class FakeSmsSenderTests
{
    [Fact]
    public async Task SendSmsAsync_CapturesOtpAndMessage_ReturnsTrue()
    {
        var sender = new FakeSmsSender(NullLogger<FakeSmsSender>.Instance);

        var ok = await sender.SendSmsAsync("+251911223344", "Your Addis Housing code is 482910. Valid for 10 minutes.");

        Assert.True(ok);
        Assert.Equal("482910", sender.GetLastOtp("+251911223344"));
        Assert.Equal("Your Addis Housing code is 482910. Valid for 10 minutes.", sender.GetLastMessage("+251911223344"));
    }

    [Fact]
    public async Task SendSmsAsync_ResendReplacesPreviousOtp()
    {
        var sender = new FakeSmsSender(NullLogger<FakeSmsSender>.Instance);

        await sender.SendSmsAsync("+251911223344", "Your Addis Housing code is 111222.");
        await sender.SendSmsAsync("+251911223344", "Your Addis Housing code is 999888.");

        Assert.Equal("999888", sender.GetLastOtp("+251911223344"));
    }

    [Fact]
    public async Task SendSmsAsync_WithoutOtpCode_StoresMessageAndReturnsTrue()
    {
        var sender = new FakeSmsSender(NullLogger<FakeSmsSender>.Instance);

        var ok = await sender.SendSmsAsync("+251911223344", "Welcome to Addis Housing.");

        Assert.True(ok);
        Assert.Null(sender.GetLastOtp("+251911223344"));
        Assert.Equal("Welcome to Addis Housing.", sender.GetLastMessage("+251911223344"));
    }
}
