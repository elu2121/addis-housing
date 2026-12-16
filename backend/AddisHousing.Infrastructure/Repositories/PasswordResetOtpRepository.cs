using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Infrastructure.Repositories;

public class PasswordResetOtpRepository : IPasswordResetOtpRepository
{
    private readonly AppDbContext _dbContext;

    public PasswordResetOtpRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(PasswordResetOtp otp, CancellationToken cancellationToken = default) =>
        await _dbContext.PasswordResetOtps.AddAsync(otp, cancellationToken);

    public Task<PasswordResetOtp?> GetLatestActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _dbContext.PasswordResetOtps
            .Where(x => x.UserId == userId && !x.IsUsed)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
