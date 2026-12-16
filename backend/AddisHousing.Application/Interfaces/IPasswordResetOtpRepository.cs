using AddisHousing.Domain.Entities;

namespace AddisHousing.Application.Interfaces;

public interface IPasswordResetOtpRepository
{
    Task AddAsync(PasswordResetOtp otp, CancellationToken cancellationToken = default);
    Task<PasswordResetOtp?> GetLatestActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
