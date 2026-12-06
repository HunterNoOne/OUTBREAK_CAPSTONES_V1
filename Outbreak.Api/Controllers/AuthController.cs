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

    [HttpPost("validate-session")]
    [ProducesResponseType(typeof(ValidateSessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ValidateSession([FromBody] ValidateSessionRequest request)
    {
        var response = await _authService.ValidateSessionAsync(request);
        return Ok(response);
    }
}
