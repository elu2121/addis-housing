using AddisHousing.Application.DTOs.Auth;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;

namespace AddisHousing.Application.Services;

public class AuthService : IAuthService
{
    private const string InvalidCredentialsMessage = "Invalid credentials.";

    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasherService passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<ServiceResult<AuthResponse>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant();
        var phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();

        if (email is null && phone is null)
        {
            return ServiceResult<AuthResponse>.Fail(400, "Validation Error", "At least one of Email or Phone is required.");
        }

        if (!request.IsSeeker && !request.IsOwner)
        {
            return ServiceResult<AuthResponse>.Fail(400, "Validation Error", "At least one capability (Seeker or Owner) must be selected.");
        }

        if (!IsValidPassword(request.Password))
        {
            return ServiceResult<AuthResponse>.Fail(400, "Validation Error", "Password must be at least 8 characters and contain at least one letter and one number.");
        }

        if (email is not null && await _userRepository.ExistsByEmailAsync(email, cancellationToken))
        {
            return ServiceResult<AuthResponse>.Fail(409, "Conflict", "Email is already in use.");
        }

        if (phone is not null && await _userRepository.ExistsByPhoneAsync(phone, cancellationToken))
        {
            return ServiceResult<AuthResponse>.Fail(409, "Conflict", "Phone number is already in use.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = phone,
            IsSeeker = request.IsSeeker,
            IsOwner = request.IsOwner,
            IsAdmin = false,
            VerificationStatus = VerificationStatus.None,
            PreferredLanguage = request.PreferredLanguage,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        var (token, expiresAtUtc) = _jwtTokenGenerator.GenerateToken(user);
        return ServiceResult<AuthResponse>.Ok(new AuthResponse
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            User = MapToProfile(user)
        }, 201);
    }

    public async Task<ServiceResult<AuthResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var identifier = request.Identifier.Trim();
        User? user = identifier.Contains('@')
            ? await _userRepository.GetByEmailAsync(identifier.ToLowerInvariant(), cancellationToken)
            : await _userRepository.GetByPhoneAsync(identifier, cancellationToken);

        // Return the same generic error for unknown user, deactivated user, or wrong password.
        if (user is null || !user.IsActive)
        {
            return ServiceResult<AuthResponse>.Fail(401, "Unauthorized", InvalidCredentialsMessage);
        }

        if (!_passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            return ServiceResult<AuthResponse>.Fail(401, "Unauthorized", InvalidCredentialsMessage);
        }

        var (token, expiresAtUtc) = _jwtTokenGenerator.GenerateToken(user);
        return ServiceResult<AuthResponse>.Ok(new AuthResponse
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            User = MapToProfile(user)
        });
    }

    public async Task<ServiceResult<bool>> ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return ServiceResult<bool>.Fail(401, "Unauthorized", "User not found or inactive.");
        }

        if (!_passwordHasher.VerifyPassword(user, user.PasswordHash, request.CurrentPassword))
        {
            return ServiceResult<bool>.Fail(400, "Validation Error", "Current password is incorrect.");
        }

        if (!IsValidPassword(request.NewPassword))
        {
            return ServiceResult<bool>.Fail(400, "Validation Error", "New password must be at least 8 characters and contain at least one letter and one number.");
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Ok(true);
    }

    public async Task<ServiceResult<UserProfileResponse>> GetProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return ServiceResult<UserProfileResponse>.Fail(404, "Not Found", "User not found.");
        }

        return ServiceResult<UserProfileResponse>.Ok(MapToProfile(user));
    }

    public async Task<ServiceResult<UserProfileResponse>> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!request.IsSeeker && !request.IsOwner)
        {
            return ServiceResult<UserProfileResponse>.Fail(400, "Validation Error", "At least one capability (Seeker or Owner) must remain active.");
        }

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return ServiceResult<UserProfileResponse>.Fail(404, "Not Found", "User not found.");
        }

        user.FullName = request.FullName.Trim();
        user.PreferredLanguage = request.PreferredLanguage;
        user.IsSeeker = request.IsSeeker;
        user.IsOwner = request.IsOwner;

        await _userRepository.SaveChangesAsync(cancellationToken);
        return ServiceResult<UserProfileResponse>.Ok(MapToProfile(user));
    }

    private static bool IsValidPassword(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8)
        {
            return false;
        }

        return password.Any(char.IsLetter) && password.Any(char.IsDigit);
    }

    private static UserProfileResponse MapToProfile(User user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        Phone = user.Phone,
        IsSeeker = user.IsSeeker,
        IsOwner = user.IsOwner,
        IsAdmin = user.IsAdmin,
        VerificationStatus = user.VerificationStatus.ToString(),
        PreferredLanguage = user.PreferredLanguage,
        IsActive = user.IsActive,
        CreatedAtUtc = user.CreatedAtUtc
    };
}
