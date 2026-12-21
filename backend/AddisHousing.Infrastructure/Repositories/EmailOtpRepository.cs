using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Infrastructure.Repositories;

public class EmailOtpRepository : IEmailOtpRepository
{
    private readonly AppDbContext _dbContext;

    public EmailOtpRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(EmailOtp otp, CancellationToken cancellationToken = default) =>
        await _dbContext.EmailOtps.AddAsync(otp, cancellationToken);

    public Task<EmailOtp?> GetLatestActiveAsync(Guid userId, string purpose, CancellationToken cancellationToken = default) =>
        _dbContext.EmailOtps
            .Where(x => x.UserId == userId && x.Purpose == purpose && !x.IsUsed)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<int> CountSentSinceAsync(Guid userId, string purpose, DateTime sinceUtc, CancellationToken cancellationToken = default) =>
        _dbContext.EmailOtps
            .CountAsync(x => x.UserId == userId && x.Purpose == purpose && x.CreatedAtUtc >= sinceUtc, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
