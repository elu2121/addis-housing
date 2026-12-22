using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AddisHousing.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AddisHousing.Infrastructure.Payments;

public class ChapaPaymentService : IChapaPaymentService
{
    private const string InitUrl = "https://api.chapa.co/v1/transaction/initialize";
    private const string VerifyBaseUrl = "https://api.chapa.co/v1/transaction/verify/";

    private static readonly ConcurrentDictionary<string, (bool IsPaid, decimal Amount, string Currency)> FakeTransactions = new();

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _env;
    private readonly ILogger<ChapaPaymentService> _logger;

    public ChapaPaymentService(
        HttpClient httpClient,
        IConfiguration configuration,
        IHostEnvironment env,
        ILogger<ChapaPaymentService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _env = env;
        _logger = logger;
    }

    private bool ShouldUseFake()
    {
        var configured = _configuration.GetValue<bool>("Chapa:UseFake");
        if (!configured) return false;
        if (_env.IsDevelopment()) return true;

        _logger.LogError("Chapa:UseFake is set to true outside Development environment ({Environment}). Ignoring and using real Chapa service.", _env.EnvironmentName);
        return false;
    }

    public static void SetFakeResult(string txRef, bool success)
    {
        FakeTransactions.AddOrUpdate(
            txRef,
            _ => (success, 0m, "ETB"),
            (_, existing) => (success, existing.Amount, existing.Currency));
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
        if (ShouldUseFake())
        {
            FakeTransactions[txRef] = (false, amountEtb, currency);
            var origin = "http://localhost:4200";
            if (!string.IsNullOrWhiteSpace(returnUrl) && Uri.TryCreate(returnUrl, UriKind.Absolute, out var parsed))
            {
                origin = parsed.GetLeftPart(UriPartial.Authority);
            }
            var fakeUrl = $"{origin}/payments/fake?tx_ref={Uri.EscapeDataString(txRef)}&amount={amountEtb:0.00}&currency={Uri.EscapeDataString(currency)}";
            return new ChapaInitResult(true, fakeUrl, null);
        }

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
        if (ShouldUseFake())
        {
            if (FakeTransactions.TryGetValue(txRef, out var entry))
            {
                return new ChapaVerifyResult(true, entry.IsPaid, txRef, entry.Amount, entry.Currency, entry.IsPaid ? null : "Simulated payment failure.");
            }
            return new ChapaVerifyResult(false, false, txRef, 0m, "ETB", "Fake transaction not found.");
        }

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
