using AddisHousing.Application.DTOs.Auth;

namespace AddisHousing.Application.Interfaces;

public class ServiceResult<T>
{
    public bool Succeeded { get; init; }
    public T? Data { get; init; }
    public int StatusCode { get; init; }
    public string? ErrorTitle { get; init; }
    public string? ErrorDetail { get; init; }

    public static ServiceResult<T> Ok(T data, int statusCode = 200) => new()
    {
        Succeeded = true,
        Data = data,
        StatusCode = statusCode
    };

    public static ServiceResult<T> Fail(int statusCode, string title, string detail) => new()
    {
        Succeeded = false,
        StatusCode = statusCode,
        ErrorTitle = title,
        ErrorDetail = detail
    };
}

public interface IAuthService
{
    Task<ServiceResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<UserProfileResponse>> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<ServiceResult<UserProfileResponse>> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<AuthResponse>> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> ResendVerificationOtpAsync(ResendVerificationRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<AuthResponse>> VerifyPhoneAsync(VerifyPhoneRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> ResendPhoneVerificationOtpAsync(ResendPhoneVerificationRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
}
