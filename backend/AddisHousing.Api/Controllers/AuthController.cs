using System.Security.Claims;
using AddisHousing.Application.DTOs.Auth;
using AddisHousing.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthRateLimit")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(
                title: result.ErrorTitle,
                detail: result.ErrorDetail,
                statusCode: result.StatusCode);
        }

        return StatusCode(result.StatusCode, result.Data);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthRateLimit")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(
                title: result.ErrorTitle,
                detail: result.ErrorDetail,
                statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpPost("logout")]
    [Authorize]
    public IActionResult Logout()
    {
        // Stateless JWT: no server-side session or refresh token exists in Phase 1.
        // The client must discard the access token upon receiving 204 No Content.
        return NoContent();
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var sub = User.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var userId))
        {
            return Problem(title: "Unauthorized", detail: "Invalid token subject.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await _authService.ChangePasswordAsync(userId, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(
                title: result.ErrorTitle,
                detail: result.ErrorDetail,
                statusCode: result.StatusCode);
        }

        return NoContent();
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthRateLimit")]
    public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.VerifyEmailAsync(request, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return Ok(result.Data);
    }

    [HttpPost("resend-verification")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthRateLimit")]
    public async Task<IActionResult> ResendVerification([FromBody] ResendVerificationRequest request, CancellationToken cancellationToken)
    {
        await _authService.ResendVerificationOtpAsync(request, cancellationToken);
        return Ok(new { message = "If an unverified account with that email exists, a verification code has been sent." });
    }

    [HttpPost("verify-phone")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthRateLimit")]
    public async Task<IActionResult> VerifyPhone([FromBody] VerifyPhoneRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.VerifyPhoneAsync(request, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return Ok(result.Data);
    }

    [HttpPost("resend-phone-verification")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthRateLimit")]
    public async Task<IActionResult> ResendPhoneVerification([FromBody] ResendPhoneVerificationRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.ResendPhoneVerificationOtpAsync(request, cancellationToken);
        if (!result.Succeeded)
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);

        return Ok(new { message = "If an unverified account with that phone exists, a verification code has been sent." });
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthRateLimit")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await _authService.ForgotPasswordAsync(request, cancellationToken);
        return Ok(new { message = "If an account with that email exists, a password reset OTP has been sent." });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthRateLimit")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.ResetPasswordAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(title: result.ErrorTitle, detail: result.ErrorDetail, statusCode: result.StatusCode);
        }

        return Ok(new { message = "Password has been reset successfully." });
    }
}
