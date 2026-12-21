using AddisHousing.Domain.Entities;

namespace AddisHousing.Application.Interfaces;

public interface IEmailOtpRepository
{
    Task AddAsync(EmailOtp otp, CancellationToken cancellationToken = default);
    Task<EmailOtp?> GetLatestActiveAsync(Guid userId, string purpose, CancellationToken cancellationToken = default);
    Task<int> CountSentSinceAsync(Guid userId, string purpose, DateTime sinceUtc, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
