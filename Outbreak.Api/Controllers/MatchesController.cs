using Microsoft.AspNetCore.Mvc;
using Outbreak.Api.DTOs.Matches;
using Outbreak.Api.Services;

namespace Outbreak.Api.Controllers;

[ApiController]
[Route("api/matches")]
[Produces("application/json")]
public class MatchesController : ControllerBase
{
    private readonly IMatchHistoryService _matches;
    private readonly IRequestAuthenticator _authenticator;
    private readonly ILogger<MatchesController> _logger;

    public MatchesController(
        IMatchHistoryService matches,
        IRequestAuthenticator authenticator,
        ILogger<MatchesController> logger)
    {
        _matches = matches;
        _authenticator = authenticator;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> SubmitMatch([FromBody] SubmitMatchRequest request)
    {
        string? uid = await _authenticator.AuthenticateAsync(Request);
        if (string.IsNullOrEmpty(uid)) return Unauthorized(new { error = "Invalid or expired session/token." });

        try
        {
            return Ok(await _matches.SubmitMatchAsync(uid, request));
        }
        catch (MatchValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Matches] Failed to save match {MatchId}", request?.MatchId);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Failed to save match history." });
        }
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMyMatches([FromQuery] int limit = 20)
    {
        string? uid = await _authenticator.AuthenticateAsync(Request);
        if (string.IsNullOrEmpty(uid)) return Unauthorized(new { error = "Invalid or expired session/token." });

        try
        {
            return Ok(await _matches.GetPlayerMatchesAsync(uid, limit));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Matches] Failed to load history for {Uid}", uid);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Failed to load match history." });
        }
    }
}
