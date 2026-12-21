using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AddisHousing.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AddisHousing.Infrastructure.Sms;

public class AfroMessageSmsSender : ISmsSender
{
    private const string SendUrl = "https://api.afromessage.com/api/send";

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AfroMessageSmsSender> _logger;

    public AfroMessageSmsSender(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<AfroMessageSmsSender> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<bool> SendSmsAsync(string toPhone, string message, CancellationToken cancellationToken = default)
    {
        var token = _configuration["AfroMessage:Token"];
        if (string.IsNullOrWhiteSpace(token))
        {
            _logger.LogWarning("AfroMessage:Token is not configured. SMS delivery skipped.");
            return false;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, SendUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new { to = toPhone, message });

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("AfroMessage SMS request failed with HTTP {StatusCode}.", (int)response.StatusCode);
                return false;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(json))
            {
                return true;
            }

            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("acknowledge", out var ack) &&
                string.Equals(ack.GetString(), "error", StringComparison.OrdinalIgnoreCase))
            {
                // AfroMessage can return HTTP 200 with acknowledge = "error".
                _logger.LogWarning("AfroMessage SMS returned acknowledge=error.");
                return false;
            }

            return true;
        }
        catch (Exception)
        {
            // Never log tokens, phone numbers, OTPs, or exception details containing request data.
            _logger.LogWarning("AfroMessage SMS request encountered a transport error.");
            return false;
        }
    }
}
