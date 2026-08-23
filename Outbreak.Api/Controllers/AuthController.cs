using Microsoft.AspNetCore.Mvc;
using FirebaseAdmin.Auth;
using Outbreak.Api.DTOs.Auth;
using Outbreak.Api.Services;

namespace Outbreak.Api.Controllers;

/// <summary>
/// Handles Firebase Authentication for OUTBREAK players.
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
    /// Verify a Firebase ID Token and return (or create) the player's profile.
    /// </summary>
    /// <remarks>
    /// The Unity client obtains a Firebase ID Token via Firebase Authentication
    /// (Email/Password sign-in), then sends it here. The backend verifies the token
    /// with Firebase Admin SDK and upserts the player's record in Firestore.
    ///
    /// **Firestore Upsert logic:**
    /// - First login  → creates `users/{uid}` with `eloRating = 1000`, `isNewUser = true`
    /// - Return visit → updates `lastLoginAt` + `avatarUrl`, returns `isNewUser = false`
    /// </remarks>
    /// <param name="request">Request body containing the Firebase ID Token.</param>
    /// <returns>User profile DTO on success.</returns>
    /// <response code="200">Token verified. Returns user profile.</response>
    /// <response code="400">Missing or empty idToken field.</response>
    /// <response code="401">Token is invalid, expired, or revoked.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpPost("verify")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Verify([FromBody] AuthVerifyRequest request)
    {
        // ── Basic validation ───────────────────────────────────────────────────
        if (string.IsNullOrWhiteSpace(request.IdToken))
        {
            return BadRequest(new { error = "idToken is required." });
        }

        try
        {
            UserProfileDto profile = await _authService.VerifyAndUpsertAsync(request.IdToken);
            return Ok(profile);
        }
        catch (FirebaseAuthException ex)
        {
            _logger.LogWarning("Token verification failed: {Message}", ex.Message);
            return Unauthorized(new { error = $"Token verification failed: {ex.AuthErrorCode}" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during auth verify.");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An unexpected error occurred. Please try again." });
        }
    }
}
