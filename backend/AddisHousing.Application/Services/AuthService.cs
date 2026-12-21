using System.Security.Cryptography;
using System.Text;
using AddisHousing.Application.DTOs.Auth;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;

namespace AddisHousing.Application.Services;

public class AuthService : IAuthService
{
    private const string InvalidCredentialsMessage = "Invalid credentials.";
    private const string EmailVerificationPurpose = "EmailVerification";
    private const string PhoneVerificationPurpose = "PhoneVerification";
    private const string PasswordResetPurpose = "PasswordReset";

    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IEmailService? _emailService;
    private readonly IEmailOtpRepository? _emailOtpRepository;
    private readonly IPasswordResetOtpRepository? _legacyOtpRepository;
    private readonly ISmsSender? _smsSender;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasherService passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IEmailService? emailService = null,
        IPasswordResetOtpRepository? legacyOtpRepository = null,
        IEmailOtpRepository? emailOtpRepository = null,
        ISmsSender? smsSender = null)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _emailService = emailService;
        _legacyOtpRepository = legacyOtpRepository;
        _emailOtpRepository = emailOtpRepository;
        _smsSender = smsSender;
    }

    public async Task<ServiceResult<AuthResponse>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant();
        var phone = string.IsNullOrWhiteSpace(request.Phone) ? null : NormalizePhone(request.Phone);

        if (email is null && phone is null)
            return ServiceResult<AuthResponse>.Fail(400, "Validation Error", "At least one of Email or Phone is required.");

        if (!request.IsSeeker && !request.IsOwner)
            return ServiceResult<AuthResponse>.Fail(400, "Validation Error", "At least one capability (Seeker or Owner) must be selected.");

        if (!IsValidPassword(request.Password))
            return ServiceResult<AuthResponse>.Fail(400, "Validation Error", "Password must be at least 8 characters and contain at least one letter and one number.");

        if (email is not null && await _userRepository.ExistsByEmailAsync(email, cancellationToken))
            return ServiceResult<AuthResponse>.Fail(409, "Conflict", "Email is already in use.");

        if (phone is not null && await _userRepository.ExistsByPhoneAsync(phone, cancellationToken))
            return ServiceResult<AuthResponse>.Fail(409, "Conflict", "Phone number is already in use.");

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
            IsEmailVerified = email is null,
            IsPhoneVerified = email is not null,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        if (email is not null)
        {
            await IssueAndSendOtpAsync(user, EmailVerificationPurpose, cancellationToken);
            return ServiceResult<AuthResponse>.Ok(new AuthResponse
            {
                AccessToken = string.Empty,
                ExpiresAtUtc = DateTime.UtcNow,
                User = MapToProfile(user)
            }, 201);
        }

        // Phone-only user: require SMS OTP verification before issuing a JWT.
        await IssueAndSendPhoneOtpAsync(user, cancellationToken);
        return ServiceResult<AuthResponse>.Ok(new AuthResponse
        {
            AccessToken = string.Empty,
            ExpiresAtUtc = DateTime.UtcNow,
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
            : await _userRepository.GetByPhoneAsync(NormalizePhone(identifier), cancellationToken);

        if (user is null || !user.IsActive)
            return ServiceResult<AuthResponse>.Fail(401, "Unauthorized", InvalidCredentialsMessage);

        if (!_passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
            return ServiceResult<AuthResponse>.Fail(401, "Unauthorized", InvalidCredentialsMessage);

        if (user.Email is not null && !user.IsEmailVerified)
            return ServiceResult<AuthResponse>.Fail(403, "Email Not Verified", "Please verify your email address before logging in.");

        if (user.Email is null && user.Phone is not null && !user.IsPhoneVerified)
            return ServiceResult<AuthResponse>.Fail(403, "Phone Not Verified", "Please verify your phone number before logging in.");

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
            return ServiceResult<bool>.Fail(401, "Unauthorized", "User not found or inactive.");

        if (!_passwordHasher.VerifyPassword(user, user.PasswordHash, request.CurrentPassword))
            return ServiceResult<bool>.Fail(400, "Validation Error", "Current password is incorrect.");

        if (!IsValidPassword(request.NewPassword))
            return ServiceResult<bool>.Fail(400, "Validation Error", "New password must be at least 8 characters and contain at least one letter and one number.");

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
            return ServiceResult<UserProfileResponse>.Fail(404, "Not Found", "User not found.");

        return ServiceResult<UserProfileResponse>.Ok(MapToProfile(user));
    }

    public async Task<ServiceResult<UserProfileResponse>> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!request.IsSeeker && !request.IsOwner)
            return ServiceResult<UserProfileResponse>.Fail(400, "Validation Error", "At least one capability (Seeker or Owner) must remain active.");

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null || !user.IsActive)
            return ServiceResult<UserProfileResponse>.Fail(404, "Not Found", "User not found.");

        user.FullName = request.FullName.Trim();
        user.PreferredLanguage = request.PreferredLanguage;
        user.IsSeeker = request.IsSeeker;
        user.IsOwner = request.IsOwner;

        await _userRepository.SaveChangesAsync(cancellationToken);
        return ServiceResult<UserProfileResponse>.Ok(MapToProfile(user));
    }

    public async Task<ServiceResult<AuthResponse>> VerifyEmailAsync(
        VerifyEmailRequest request,
        CancellationToken cancellationToken = default)
    {
        if (_emailOtpRepository is null)
            return ServiceResult<AuthResponse>.Fail(500, "Configuration Error", "OTP repository is not configured.");

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null || !user.IsActive)
            return ServiceResult<AuthResponse>.Fail(400, "Validation Error", "Invalid or expired OTP.");

        var otpRecord = await _emailOtpRepository.GetLatestActiveAsync(user.Id, EmailVerificationPurpose, cancellationToken);
        if (otpRecord is null || otpRecord.IsUsed || otpRecord.ExpiresAtUtc < DateTime.UtcNow)
            return ServiceResult<AuthResponse>.Fail(400, "Validation Error", "Invalid or expired OTP.");

        if (otpRecord.FailedAttempts >= 5)
            return ServiceResult<AuthResponse>.Fail(400, "Validation Error", "Maximum OTP attempts exceeded.");

        if (!string.Equals(otpRecord.OtpHash, HashOtp(request.Otp.Trim()), StringComparison.Ordinal))
        {
            otpRecord.FailedAttempts++;
            await _emailOtpRepository.SaveChangesAsync(cancellationToken);
            return ServiceResult<AuthResponse>.Fail(400, "Validation Error", "Invalid or expired OTP.");
        }

        var wasAlreadyVerified = user.IsEmailVerified;
        otpRecord.IsUsed = true;
        user.IsEmailVerified = true;
        await _emailOtpRepository.SaveChangesAsync(cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        if (!wasAlreadyVerified && _emailService is not null)
        {
            var isAm = string.Equals(user.PreferredLanguage, "am", StringComparison.OrdinalIgnoreCase);
            var subject = isAm ? "እንኳን ወደ አዲስ ሀውሲንግ በደህና መጡ!" : "Welcome to Addis Housing!";
            var body = isAm
                ? $"ሰላም {user.FullName}፣\n\nእንኳን ደስ አለዎት! ኢሜይልዎ በተሳካ ሁኔታ ተረጋግጧል።\nአዲስ ሀውሲንግ በአዲስ አበባ ቤቶችን እና አፓርታማዎችን በቀላሉ የሚያገኙበት መድረክ ነው።\n\nወደ መድረኩ ይግቡ: http://localhost:4200"
                : $"Hello {user.FullName},\n\nCongratulations! Your email is verified and your Addis Housing account is ready.\nAddis Housing helps you discover houses, apartments, and rental spaces across Addis Ababa.\n\nOpen Addis Housing: http://localhost:4200";
            await TrySendEmailAsync(email, subject, body, cancellationToken);
        }

        var (token, expiresAtUtc) = _jwtTokenGenerator.GenerateToken(user);
        return ServiceResult<AuthResponse>.Ok(new AuthResponse
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            User = MapToProfile(user)
        });
    }

    public async Task<ServiceResult<bool>> ResendVerificationOtpAsync(
        ResendVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);

        if (user is not null && user.IsActive && !user.IsEmailVerified)
        {
            await IssueAndSendOtpAsync(user, EmailVerificationPurpose, cancellationToken);
        }

        return ServiceResult<bool>.Ok(true);
    }

    public async Task<ServiceResult<bool>> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);

        if (user is not null && user.IsActive)
        {
            if (_emailOtpRepository is not null)
            {
                await IssueAndSendOtpAsync(user, PasswordResetPurpose, cancellationToken);
            }
            else if (_legacyOtpRepository is not null)
            {
                var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
                await _legacyOtpRepository.AddAsync(new PasswordResetOtp
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    OtpHash = HashOtp(otp),
                    ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10),
                    IsUsed = false,
                    FailedAttempts = 0,
                    CreatedAtUtc = DateTime.UtcNow
                }, cancellationToken);
                await _legacyOtpRepository.SaveChangesAsync(cancellationToken);
                await SendOtpEmailAsync(user, PasswordResetPurpose, otp, cancellationToken);
            }
        }

        return ServiceResult<bool>.Ok(true);
    }

    public async Task<ServiceResult<bool>> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidPassword(request.NewPassword))
            return ServiceResult<bool>.Fail(400, "Validation Error", "New password must be at least 8 characters and contain at least one letter and one number.");

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null || !user.IsActive)
            return ServiceResult<bool>.Fail(400, "Validation Error", "Invalid or expired OTP.");

        if (_emailOtpRepository is not null)
        {
            var otpRecord = await _emailOtpRepository.GetLatestActiveAsync(user.Id, PasswordResetPurpose, cancellationToken);
            if (otpRecord is null || otpRecord.IsUsed || otpRecord.ExpiresAtUtc < DateTime.UtcNow)
                return ServiceResult<bool>.Fail(400, "Validation Error", "Invalid or expired OTP.");
            if (otpRecord.FailedAttempts >= 5)
                return ServiceResult<bool>.Fail(400, "Validation Error", "Maximum OTP attempts exceeded.");
            if (!string.Equals(otpRecord.OtpHash, HashOtp(request.Otp.Trim()), StringComparison.Ordinal))
            {
                otpRecord.FailedAttempts++;
                await _emailOtpRepository.SaveChangesAsync(cancellationToken);
                return ServiceResult<bool>.Fail(400, "Validation Error", "Invalid or expired OTP.");
            }
            otpRecord.IsUsed = true;
            user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
            await _emailOtpRepository.SaveChangesAsync(cancellationToken);
            await _userRepository.SaveChangesAsync(cancellationToken);
            await SendPasswordChangedEmailAsync(user, cancellationToken);
            return ServiceResult<bool>.Ok(true);
        }

        if (_legacyOtpRepository is null)
            return ServiceResult<bool>.Fail(500, "Configuration Error", "OTP repository is not configured.");

        var legacy = await _legacyOtpRepository.GetLatestActiveByUserIdAsync(user.Id, cancellationToken);
        if (legacy is null || legacy.IsUsed || legacy.ExpiresAtUtc < DateTime.UtcNow)
            return ServiceResult<bool>.Fail(400, "Validation Error", "Invalid or expired OTP.");
        if (legacy.FailedAttempts >= 5)
            return ServiceResult<bool>.Fail(400, "Validation Error", "Maximum OTP attempts exceeded.");
        if (!string.Equals(legacy.OtpHash, HashOtp(request.Otp.Trim()), StringComparison.Ordinal))
        {
            legacy.FailedAttempts++;
            await _legacyOtpRepository.SaveChangesAsync(cancellationToken);
            return ServiceResult<bool>.Fail(400, "Validation Error", "Invalid or expired OTP.");
        }
        legacy.IsUsed = true;
        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        await _legacyOtpRepository.SaveChangesAsync(cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Ok(true);
    }

    private async Task IssueAndSendOtpAsync(User user, string purpose, CancellationToken cancellationToken)
    {
        if (_emailOtpRepository is null || user.Email is null)
            return;

        var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        await _emailOtpRepository.AddAsync(new EmailOtp
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Purpose = purpose,
            OtpHash = HashOtp(otp),
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10),
            IsUsed = false,
            FailedAttempts = 0,
            CreatedAtUtc = DateTime.UtcNow
        }, cancellationToken);
        await _emailOtpRepository.SaveChangesAsync(cancellationToken);

        await SendOtpEmailAsync(user, purpose, otp, cancellationToken);
    }

    private async Task SendOtpEmailAsync(User user, string purpose, string otp, CancellationToken cancellationToken)
    {
        if (_emailService is null || user.Email is null)
            return;

        var isAm = string.Equals(user.PreferredLanguage, "am", StringComparison.OrdinalIgnoreCase);
        var isReset = purpose == PasswordResetPurpose;
        var subject = isReset
            ? (isAm ? "የይለፍ ቃል ዳግም ማስጀመሪያ ኮድ" : "Addis Housing Password Reset Code")
            : (isAm ? "የኢሜይል ማረጋገጫ ኮድ" : "Addis Housing Email Verification Code");
        var body = isAm
            ? $"የማረጋገጫ ኮድዎ፡ {otp}\nይህ ኮድ በ10 ደቂቃ ውስጥ ያልቃል።"
            : $"Your verification code is: {otp}\nThis code expires in 10 minutes.";
        await TrySendEmailAsync(user.Email, subject, body, cancellationToken);
    }

    private async Task SendPasswordChangedEmailAsync(User user, CancellationToken cancellationToken)
    {
        if (user.Email is null) return;
        var isAm = string.Equals(user.PreferredLanguage, "am", StringComparison.OrdinalIgnoreCase);
        var subject = isAm ? "የይለፍ ቃልዎ ተቀይሯል — አዲስ ሀውሲንግ" : "Your Password Was Changed — Addis Housing";
        var body = isAm
            ? $"ሰላም {user.FullName}፣\n\nየአዲስ ሀውሲንግ መለያዎ የይለፍ ቃል በተሳካ ሁኔታ ተቀይሯል።"
            : $"Hello {user.FullName},\n\nYour Addis Housing account password has been changed successfully.";
        await TrySendEmailAsync(user.Email, subject, body, cancellationToken);
    }

    private async Task TrySendEmailAsync(string toEmail, string subject, string body, CancellationToken cancellationToken)
    {
        if (_emailService is null) return;
        try
        {
            await _emailService.SendEmailAsync(toEmail, subject, body, cancellationToken);
        }
        catch
        {
            // Swallow SMTP failures so auth flows remain resilient without leaking details.
        }
    }

    public async Task<ServiceResult<AuthResponse>> VerifyPhoneAsync(
        VerifyPhoneRequest request,
        CancellationToken cancellationToken = default)
    {
        if (_emailOtpRepository is null)
            return ServiceResult<AuthResponse>.Fail(500, "Configuration Error", "OTP repository is not configured.");

        var phone = NormalizePhone(request.Phone);
        var user = await _userRepository.GetByPhoneAsync(phone, cancellationToken);
        if (user is null || !user.IsActive)
            return ServiceResult<AuthResponse>.Fail(400, "Validation Error", "Invalid or expired OTP.");

        var otpRecord = await _emailOtpRepository.GetLatestActiveAsync(user.Id, PhoneVerificationPurpose, cancellationToken);
        if (otpRecord is null || otpRecord.IsUsed || otpRecord.ExpiresAtUtc < DateTime.UtcNow)
            return ServiceResult<AuthResponse>.Fail(400, "Validation Error", "Invalid or expired OTP.");

        if (otpRecord.FailedAttempts >= 5)
            return ServiceResult<AuthResponse>.Fail(400, "Validation Error", "Maximum OTP attempts exceeded.");

        if (!string.Equals(otpRecord.OtpHash, HashOtp(request.Otp.Trim()), StringComparison.Ordinal))
        {
            otpRecord.FailedAttempts++;
            await _emailOtpRepository.SaveChangesAsync(cancellationToken);
            return ServiceResult<AuthResponse>.Fail(400, "Validation Error", "Invalid or expired OTP.");
        }

        otpRecord.IsUsed = true;
        user.IsPhoneVerified = true;
        await _emailOtpRepository.SaveChangesAsync(cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        var (token, expiresAtUtc) = _jwtTokenGenerator.GenerateToken(user);
        return ServiceResult<AuthResponse>.Ok(new AuthResponse
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            User = MapToProfile(user)
        });
    }

    public async Task<ServiceResult<bool>> ResendPhoneVerificationOtpAsync(
        ResendPhoneVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var phone = NormalizePhone(request.Phone);
        var user = await _userRepository.GetByPhoneAsync(phone, cancellationToken);

        if (user is not null && user.IsActive && !user.IsPhoneVerified && _emailOtpRepository is not null)
        {
            var latest = await _emailOtpRepository.GetLatestActiveAsync(user.Id, PhoneVerificationPurpose, cancellationToken);
            if (latest is not null && latest.CreatedAtUtc > DateTime.UtcNow.AddSeconds(-60))
            {
                return ServiceResult<bool>.Fail(429, "Too Many Requests", "Please wait 60 seconds before requesting another code.");
            }

            var sentToday = await _emailOtpRepository.CountSentSinceAsync(user.Id, PhoneVerificationPurpose, DateTime.UtcNow.AddDays(-1), cancellationToken);
            if (sentToday >= 5)
            {
                return ServiceResult<bool>.Fail(429, "Too Many Requests", "Maximum daily verification codes reached for this phone number.");
            }

            await IssueAndSendPhoneOtpAsync(user, cancellationToken);
        }

        return ServiceResult<bool>.Ok(true);
    }

    private async Task IssueAndSendPhoneOtpAsync(User user, CancellationToken cancellationToken)
    {
        if (_emailOtpRepository is null || user.Phone is null)
            return;

        var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        await _emailOtpRepository.AddAsync(new EmailOtp
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Purpose = PhoneVerificationPurpose,
            OtpHash = HashOtp(otp),
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10),
            IsUsed = false,
            FailedAttempts = 0,
            CreatedAtUtc = DateTime.UtcNow
        }, cancellationToken);
        await _emailOtpRepository.SaveChangesAsync(cancellationToken);

        if (_smsSender is null)
            return;

        var isAm = string.Equals(user.PreferredLanguage, "am", StringComparison.OrdinalIgnoreCase);
        var message = isAm
            ? $"የአዲስ ሀውሲንግ ማረጋገጫ ኮድዎ፡ {otp} (በ10 ደቂቃ ውስጥ ያልቃል)"
            : $"Your Addis Housing verification code is: {otp} (expires in 10 minutes)";

        try
        {
            await _smsSender.SendSmsAsync(user.Phone, message, cancellationToken);
        }
        catch
        {
            // Keep the account and OTP record so the user can retry via resend.
        }
    }

    public static string NormalizePhone(string phone)
    {
        var cleaned = phone.Trim().Replace(" ", "").Replace("-", "");
        if (cleaned.StartsWith("09") || cleaned.StartsWith("07"))
        {
            return "+251" + cleaned[1..];
        }
        if (cleaned.StartsWith("251") && !cleaned.StartsWith("+"))
        {
            return "+" + cleaned;
        }
        return cleaned;
    }

    private static string HashOtp(string otp)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(otp));
        return Convert.ToHexString(bytes);
    }

    private static bool IsValidPassword(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8)
            return false;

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
