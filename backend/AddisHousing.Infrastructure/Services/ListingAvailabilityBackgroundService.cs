using System.Text.Json;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AddisHousing.Infrastructure.Services;

/// <summary>
/// Periodically sends 5-day expiry reminders, hides expired listings,
/// sends 14-day (rent) / 30-day (sale) availability confirmation prompts
/// via in-app notification + email (no SMS), and hides listings left
/// unconfirmed past the grace period.
/// </summary>
public class ListingAvailabilityBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ListingAvailabilityBackgroundService> _logger;
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    public ListingAvailabilityBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<ListingAvailabilityBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(DateTime.UtcNow, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error while running listing availability and expiry checks.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    public async Task RunOnceAsync(DateTime now, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var emailService = scope.ServiceProvider.GetService<IEmailService>();

        var rentCheckDays = config.GetValue("Availability:RentCheckDays", 14);
        var saleCheckDays = config.GetValue("Availability:SaleCheckDays", 30);
        var graceDays = config.GetValue("Availability:GraceDays", 7);
        var expiryReminderDays = config.GetValue("Availability:ExpiryReminderDays", 5);

        var approvedListings = await db.Listings
            .Include(x => x.Owner)
            .Where(x => x.Status == ListingStatus.Approved)
            .ToListAsync(cancellationToken);

        foreach (var listing in approvedListings)
        {
            // 1. 5-day expiry reminder
            if (listing.ExpiresAtUtc.HasValue
                && listing.ExpiryReminderSentAtUtc is null
                && listing.ExpiresAtUtc.Value > now
                && listing.ExpiresAtUtc.Value <= now.AddDays(expiryReminderDays))
            {
                listing.ExpiryReminderSentAtUtc = now;
                db.Notifications.Add(new Notification
                {
                    Id = Guid.NewGuid(),
                    UserId = listing.OwnerId,
                    Type = "ListingExpiringSoon",
                    ParametersJson = JsonSerializer.Serialize(new
                    {
                        listingId = listing.Id,
                        listingTitle = listing.Title,
                        expiresAtUtc = listing.ExpiresAtUtc.Value
                    }),
                    LinkUrl = $"/owner/listings/{listing.Id}/edit",
                    IsRead = false,
                    CreatedAtUtc = now
                });

                await TrySendEmailAsync(emailService, listing.Owner, listing.Title,
                    "Your listing is expiring soon",
                    $"Your listing \"{listing.Title}\" will expire on {listing.ExpiresAtUtc.Value:yyyy-MM-dd}. Please renew it to keep it visible.",
                    cancellationToken);
            }

            // 2. Availability confirmation prompt (14d rent / 30d sale)
            var checkDays = listing.Purpose == ListingPurpose.ForRent ? rentCheckDays : saleCheckDays;
            var lastConfirmed = listing.AvailabilityConfirmedAtUtc ?? listing.ApprovedAtUtc ?? listing.CreatedAtUtc;

            if (listing.AvailabilityReminderSentAtUtc is null
                && now >= lastConfirmed.AddDays(checkDays))
            {
                listing.AvailabilityReminderSentAtUtc = now;
                db.Notifications.Add(new Notification
                {
                    Id = Guid.NewGuid(),
                    UserId = listing.OwnerId,
                    Type = "ConfirmAvailability",
                    ParametersJson = JsonSerializer.Serialize(new
                    {
                        listingId = listing.Id,
                        listingTitle = listing.Title,
                        purpose = listing.Purpose.ToString(),
                        graceDays
                    }),
                    LinkUrl = $"/owner/listings/{listing.Id}/edit",
                    IsRead = false,
                    CreatedAtUtc = now
                });

                await TrySendEmailAsync(emailService, listing.Owner, listing.Title,
                    "Please confirm your listing is still available",
                    $"Is \"{listing.Title}\" still available? Confirm within {graceDays} days to keep it visible on Addis Housing.",
                    cancellationToken);
            }

            // 3. Hide after grace period if unconfirmed
            if (listing.AvailabilityReminderSentAtUtc.HasValue
                && !listing.IsHiddenForUnconfirmedAvailability
                && now >= listing.AvailabilityReminderSentAtUtc.Value.AddDays(graceDays))
            {
                listing.IsHiddenForUnconfirmedAvailability = true;
                listing.UpdatedAtUtc = now;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task TrySendEmailAsync(
        IEmailService? emailService,
        User owner,
        string listingTitle,
        string subject,
        string bodyText,
        CancellationToken cancellationToken)
    {
        if (emailService is null || string.IsNullOrWhiteSpace(owner.Email)
            || owner.Email.EndsWith("@demo.example", StringComparison.OrdinalIgnoreCase))
            return;

        try
        {
            await emailService.SendEmailAsync(owner.Email, subject, bodyText, cancellationToken);
        }
        catch
        {
            // Do not fail background job or log PII on email failure.
        }
    }
}
