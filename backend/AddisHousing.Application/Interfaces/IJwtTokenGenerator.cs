using AddisHousing.Domain.Entities;

namespace AddisHousing.Application.Interfaces;

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(User user);
}
