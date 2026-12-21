using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AddisHousing.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AddisHousing.Infrastructure.Payments;

public class ChapaPaymentService : IChapaPaymentService
{
    private const string InitUrl = "https://api.chapa.co/v1/transaction/initialize";
    private const string VerifyBaseUrl = "https://api.chapa.co/v1/transaction/verify/";

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ChapaPaymentService> _logger;

    public ChapaPaymentService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<ChapaPaymentService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<ChapaInitResult> InitializeAsync(
        string txRef,
        decimal amountEtb,
        string currency,
        string email,
        string firstName,
        string? returnUrl,
        CancellationToken cancellationToken = default)
    {
        var secretKey = _configuration["Chapa:SecretKey"];
        if (string.IsNullOrWhiteSpace(secretKey))
        {
            _logger.LogWarning("Chapa:SecretKey is not configured.");
            return new ChapaInitResult(false, null, "Payment provider is not configured.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, InitUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);
        request.Content = JsonContent.Create(new
        {
            amount = amountEtb.ToString("0.00"),
            currency,
            email,
            first_name = firstName,
            tx_ref = txRef,
            return_url = returnUrl
        });

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            var json = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Chapa initialize failed with HTTP {StatusCode}.", (int)response.StatusCode);
                return new ChapaInitResult(false, null, "Failed to initialize payment.");
            }

            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("data", out var data) &&
                data.TryGetProperty("checkout_url", out var urlProp))
            {
                return new ChapaInitResult(true, urlProp.GetString(), null);
            }

            return new ChapaInitResult(false, null, "Checkout URL missing from payment provider response.");
        }
        catch (Exception)
        {
            _logger.LogWarning("Chapa initialize encountered a transport error.");
            return new ChapaInitResult(false, null, "Payment provider unavailable.");
        }
    }

    public async Task<ChapaVerifyResult> VerifyAsync(string txRef, CancellationToken cancellationToken = default)
    {
        var secretKey = _configuration["Chapa:SecretKey"];
        if (string.IsNullOrWhiteSpace(secretKey))
        {
            _logger.LogWarning("Chapa:SecretKey is not configured.");
            return new ChapaVerifyResult(false, false, null, 0, null, "Payment provider is not configured.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, VerifyBaseUrl + Uri.EscapeDataString(txRef));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            var json = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Chapa verify failed with HTTP {StatusCode}.", (int)response.StatusCode);
                return new ChapaVerifyResult(false, false, null, 0, null, "Payment verification failed.");
            }

            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var data))
            {
                return new ChapaVerifyResult(false, false, null, 0, null, "Invalid verification payload.");
            }

            var status = data.TryGetProperty("status", out var s) ? s.GetString() : null;
            var verifiedTxRef = data.TryGetProperty("tx_ref", out var tr) ? tr.GetString() : null;
            var currency = data.TryGetProperty("currency", out var cur) ? cur.GetString() : null;

            decimal amount = 0;
            if (data.TryGetProperty("amount", out var amt))
            {
                if (amt.ValueKind == JsonValueKind.Number)
                    amount = amt.GetDecimal();
                else if (amt.ValueKind == JsonValueKind.String)
                    decimal.TryParse(amt.GetString(), out amount);
            }

            var isPaid = string.Equals(status, "success", StringComparison.OrdinalIgnoreCase);
            return new ChapaVerifyResult(true, isPaid, verifiedTxRef, amount, currency, null);
        }
        catch (Exception)
        {
            _logger.LogWarning("Chapa verify encountered a transport error.");
            return new ChapaVerifyResult(false, false, null, 0, null, "Payment verification unavailable.");
        }
    }
}
