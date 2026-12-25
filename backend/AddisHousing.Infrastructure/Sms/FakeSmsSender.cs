using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using AddisHousing.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace AddisHousing.Infrastructure.Sms;

/// <summary>
/// Development-only simulated SMS sender. Must only be registered when the
/// hosting environment is Development and "Sms:UseFake" is explicitly true.
/// Never calls AfroMessage and never exposes OTPs through public API responses.
/// </summary>
public sealed class FakeSmsSender : ISmsSender
{
    private static readonly Regex OtpPattern = new(@"\b\d{6}\b", RegexOptions.Compiled);

    private readonly ILogger<FakeSmsSender> _logger;
    private readonly ConcurrentDictionary<string, string> _lastMessages = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _lastOtps = new(StringComparer.Ordinal);

    public FakeSmsSender(ILogger<FakeSmsSender> logger)
    {
        _logger = logger;
    }

    public string? GetLastMessage(string phone) =>
        _lastMessages.TryGetValue(phone, out var msg) ? msg : null;

    public string? GetLastOtp(string phone) =>
        _lastOtps.TryGetValue(phone, out var otp) ? otp : null;

    public Task<bool> SendSmsAsync(string toPhone, string message, CancellationToken cancellationToken = default)
    {
        _lastMessages[toPhone] = message;

        var match = OtpPattern.Match(message);
        if (match.Success)
        {
            _lastOtps[toPhone] = match.Value;
            _logger.LogWarning(
                "[DEVELOPMENT ONLY - FAKE SMS] Simulated SMS to {Phone}. OTP: {Otp}. Message: {Message}",
                toPhone,
                match.Value,
                message);
        }
        else
        {
            _logger.LogWarning(
                "[DEVELOPMENT ONLY - FAKE SMS] Simulated SMS to {Phone}. Message: {Message}",
                toPhone,
                message);
        }

        return Task.FromResult(true);
    }
}
