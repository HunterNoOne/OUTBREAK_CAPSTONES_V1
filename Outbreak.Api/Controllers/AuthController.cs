using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using FirebaseAdmin.Auth;
using Outbreak.Api.DTOs.Auth;
using Outbreak.Api.Services;

namespace Outbreak.Api.Controllers;

/// <summary>
/// Handles player authentication, email/password login, email OTP registration,
/// duplicate email checking, Google Sign-In, and Firestore profile synchronization.
/// </summary>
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

    /// <summary>
    /// Authenticate directly with Email and Password.
    /// Returns Firebase ID Token and user profile.
    /// </summary>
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

    /// <summary>
    /// Verify a standard Firebase ID Token and retrieve or upsert player profile.
    /// </summary>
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

    /// <summary>
    /// Authenticate via Google Sign-In (ID Token) with automatic account linking if the email already exists.
    /// </summary>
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

    /// <summary>
    /// Step 1 of Email Registration: Check for duplicate email, generate 6-digit OTP code, and email it to the user.
    /// </summary>
    [HttpPost("register-send-otp")]
    [EnableRateLimiting("auth-otp")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterSendOtp([FromBody] RegisterSendOtpRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { error = "Email không được để trống." });

        var (success, message) = await _authService.SendRegistrationOtpAsync(request.Email, request.Username);

        if (!success)
            return BadRequest(new { error = message });

        return Ok(new { success = true, message });
    }

    /// <summary>
    /// Step 2 of Email Registration: Verify OTP code, create Firebase Auth account, and create Firestore user profile.
    /// </summary>
    [HttpPost("register-confirm")]
    [EnableRateLimiting("auth-otp")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterConfirm([FromBody] RegisterConfirmRequest request)
    {
        var (success, message, profile) = await _authService.ConfirmRegistrationAsync(request);

        if (!success || profile == null)
            return BadRequest(new { error = message });

        return Ok(profile);
    }

    /// <summary>
    /// Check whether the client's session ID is still the active session on Firestore.
    /// If another device logged in, this returns isValid: false.
    /// </summary>
    [HttpPost("validate-session")]
    [ProducesResponseType(typeof(ValidateSessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ValidateSession([FromBody] ValidateSessionRequest request)
    {
        var response = await _authService.ValidateSessionAsync(request);
        return Ok(response);
    }
}
