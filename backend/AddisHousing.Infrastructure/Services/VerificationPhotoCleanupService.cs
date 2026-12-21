using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AddisHousing.Infrastructure.Services;

public class VerificationPhotoCleanupService : BackgroundService
{
    private static readonly TimeSpan RetentionPeriod = TimeSpan.FromDays(30);
    private static readonly TimeSpan Interval = TimeSpan.FromHours(24);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly LocalPhotoStorage _photoStorage;
    private readonly ILogger<VerificationPhotoCleanupService> _logger;

    public VerificationPhotoCleanupService(
        IServiceScopeFactory scopeFactory,
        LocalPhotoStorage photoStorage,
        ILogger<VerificationPhotoCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _photoStorage = photoStorage;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupExpiredPhotosAsync(DateTime.UtcNow, stoppingToken);
            }
            catch (Exception)
            {
                _logger.LogWarning("Verification photo cleanup cycle encountered an error.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    public async Task<int> CleanupExpiredPhotosAsync(DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await CleanupAsync(dbContext, _photoStorage, nowUtc, cancellationToken);
    }

    public static async Task<int> CleanupAsync(
        AppDbContext dbContext,
        LocalPhotoStorage photoStorage,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var cutoff = nowUtc.Subtract(RetentionPeriod);

        var expired = await dbContext.VerificationSubmissions
            .Where(x =>
                x.Status != VerificationStatus.Pending &&
                x.ReviewedAtUtc != null &&
                x.ReviewedAtUtc <= cutoff &&
                x.PhotosDeletedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var submission in expired)
        {
            if (!string.IsNullOrWhiteSpace(submission.FrontPhotoPath))
            {
                photoStorage.DeleteVerificationPhoto(submission.FrontPhotoPath);
            }
            if (!string.IsNullOrWhiteSpace(submission.BackPhotoPath))
            {
                photoStorage.DeleteVerificationPhoto(submission.BackPhotoPath);
            }
            submission.PhotosDeletedAtUtc = nowUtc;
        }

        if (expired.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return expired.Count;
    }
}
