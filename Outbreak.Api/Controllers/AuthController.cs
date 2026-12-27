using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using FirebaseAdmin.Auth;
using Outbreak.Api.DTOs.Auth;
using Outbreak.Api.Services;

namespace Outbreak.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger      = logger;
    }

    [HttpPost("register/send-otp")]
    [EnableRateLimiting("auth-otp")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterSendOtp([FromBody] RegisterSendOtpRequest request)
    {
        var (success, message) = await _authService.SendRegisterOtpAsync(request);
        if (!success)
            return BadRequest(new { error = message });

        return Ok(new { message });
    }

    [HttpPost("register/confirm")]
    [EnableRateLimiting("auth-general")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterConfirm([FromBody] RegisterConfirmRequest request)
    {
        var (success, message, data) = await _authService.ConfirmRegisterAsync(request);
        if (!success || data == null)
            return BadRequest(new { error = message });

        return Ok(data);
    }

    [HttpPost("forgot-password/send-otp")]
    [EnableRateLimiting("auth-otp")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ForgotPasswordSendOtp([FromBody] ForgotPasswordSendOtpRequest request)
    {
        var (success, message) = await _authService.SendForgotPasswordOtpAsync(request);
        if (!success)
        {
            if (string.Equals(message, AccountBannedException.DefaultMessage, StringComparison.Ordinal))
                return StatusCode(StatusCodes.Status403Forbidden, new { error = message });

            return BadRequest(new { error = message });
        }

        return Ok(new { message });
    }

    [HttpPost("forgot-password/confirm")]
    [EnableRateLimiting("auth-general")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ForgotPasswordConfirm([FromBody] ForgotPasswordConfirmRequest request)
    {
        var (success, message) = await _authService.ConfirmForgotPasswordAsync(request);
        if (!success)
        {
            if (string.Equals(message, AccountBannedException.DefaultMessage, StringComparison.Ordinal))
                return StatusCode(StatusCodes.Status403Forbidden, new { error = message });

            return BadRequest(new { error = message });
        }

        return Ok(new { message });
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth-general")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var (success, message, data) = await _authService.LoginWithEmailPasswordAsync(request);

        if (!success || data == null)
        {
            if (string.Equals(message, AccountBannedException.DefaultMessage, StringComparison.Ordinal))
                return StatusCode(StatusCodes.Status403Forbidden, new { error = message });

            return BadRequest(new { error = message });
        }

        return Ok(data);
    }

    [HttpPost("verify")]
    [EnableRateLimiting("auth-general")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Verify([FromBody] AuthVerifyRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdToken))
            return BadRequest(new { error = "idToken is required." });

        try
        {
            UserProfileDto profile = await _authService.VerifyAndUpsertAsync(request.IdToken);
            return Ok(profile);
        }
        catch (AccountBannedException ex)
        {
            _logger.LogWarning("Verify rejected for banned account: {Message}", ex.Message);
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
        catch (FirebaseAuthException ex)
        {
            _logger.LogWarning("Token verification failed: {Message}", ex.Message);
            return Unauthorized(new { error = $"Token verification failed: {ex.AuthErrorCode}" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during auth verify.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "An unexpected error occurred." });
        }
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMe([FromServices] IRequestAuthenticator authenticator)
    {
        string? uid = await authenticator.AuthenticateAsync(Request);
        if (string.IsNullOrEmpty(uid))
            return Unauthorized(new { error = "Invalid or expired session/token." });

        UserProfileDto? profile = await _authService.GetProfileAsync(uid);
        if (profile == null)
            return NotFound(new { error = "User profile not found." });

        if (profile.IsBanned)
            return StatusCode(StatusCodes.Status403Forbidden, new { error = AccountBannedException.DefaultMessage });

        return Ok(profile);
    }

    public record UpdateProfileRequest(string Username);

    [HttpPut("profile")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateProfile(
        [FromBody] UpdateProfileRequest request,
        [FromServices] IRequestAuthenticator authenticator)
    {
        string? uid = await authenticator.AuthenticateAsync(Request);
        if (string.IsNullOrEmpty(uid))
            return Unauthorized(new { error = "Invalid or expired session/token." });

        var (ok, statusCode, message, username) = await _authService.UpdateUsernameAsync(uid, request?.Username);
        if (!ok)
            return StatusCode(statusCode, new { error = message });

        return Ok(new { success = true, username, message });
    }

    [HttpPost("google")]
    [EnableRateLimiting("auth-general")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdToken))
            return BadRequest(new { error = "idToken is required." });

        try
        {
            UserProfileDto profile = await _authService.LoginWithGoogleAsync(request.IdToken);
            return Ok(profile);
        }
        catch (AccountBannedException ex)
        {
            _logger.LogWarning("Google login rejected for banned account: {Message}", ex.Message);
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during Google login: {Message}", ex.Message);
            return BadRequest(new { error = "Xác thực Google thất bại. Vui lòng thử lại." });
        }
    }
}
