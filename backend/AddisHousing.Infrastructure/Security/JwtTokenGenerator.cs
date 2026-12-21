using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace AddisHousing.Infrastructure.Security;

public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly IConfiguration _configuration;

    public JwtTokenGenerator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public (string Token, DateTime ExpiresAtUtc) GenerateToken(User user)
    {
        var key = _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key is missing from configuration.");
        var issuer = _configuration["Jwt:Issuer"] ?? "AddisHousing";
        var audience = _configuration["Jwt:Audience"] ?? "AddisHousingClient";

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var expiresAtUtc = DateTime.UtcNow.AddHours(8);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim("FullName", user.FullName),
            new Claim("is_seeker", user.IsSeeker ? "true" : "false"),
            new Claim("is_owner", user.IsOwner ? "true" : "false"),
            new Claim("is_admin", user.IsAdmin ? "true" : "false"),
            new Claim("is_checker", user.IsChecker ? "true" : "false")
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc);
    }
}
