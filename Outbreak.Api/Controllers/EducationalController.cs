using Microsoft.AspNetCore.Mvc;
using Outbreak.Api.DTOs.Educational;
using Outbreak.Api.Services;

namespace Outbreak.Api.Controllers;

[ApiController]
[Route("api/educational")]
[Produces("application/json")]
public class EducationalController : ControllerBase
{
    private readonly EducationalService _service;
    private readonly IRequestAuthenticator _authenticator;
    private readonly ILogger<EducationalController> _logger;

    public EducationalController(
        EducationalService service,
        IRequestAuthenticator authenticator,
        ILogger<EducationalController> logger)
    {
        _service = service;
        _authenticator = authenticator;
        _logger = logger;
    }

    [HttpGet("quiz/session")]
    [ProducesResponseType(typeof(QuizSessionDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQuizSession(
        [FromQuery] string? category = null,
        [FromQuery] int count = 10,
        [FromQuery] bool useAi = true)
    {
        count = Math.Clamp(count, 1, 20);
        _logger.LogInformation("[Educational] GetQuizSession category={Cat} count={Count} useAi={UseAi}",
            category, count, useAi);

        var session = await _service.GetSessionAsync(category, useAi);
        return Ok(session);
    }

    [HttpPost("quiz/submit")]
    [ProducesResponseType(typeof(QuizSubmitResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubmitQuiz([FromBody] QuizSubmitRequest request)
    {
        if (request.Answers is null or { Length: 0 })
            return BadRequest(new { error = "Answers list cannot be empty." });

        // Never trust request.Uid; unauthenticated callers still get graded without persisting stats.
        string? authenticatedUid = await _authenticator.AuthenticateAsync(Request);
        _logger.LogInformation("[Educational] SubmitQuiz uid={Uid} answerCount={Count}",
            authenticatedUid, request.Answers.Length);

        var result = await _service.SubmitAsync(request, authenticatedUid);
        return Ok(result);
    }

    [HttpGet("stats")]
    [ProducesResponseType(typeof(UserQuizStatsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetUserStats()
    {
        string? uid = await _authenticator.AuthenticateAsync(Request);
        if (string.IsNullOrWhiteSpace(uid))
            return Unauthorized(new { error = "Invalid or expired session/token." });

        var stats = await _service.GetUserStatsAsync(uid);
        return Ok(stats);
    }

    [HttpGet("quiz/review")]
    [ProducesResponseType(typeof(QuizSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetReviewSession([FromQuery] int count = 10)
    {
        string? uid = await _authenticator.AuthenticateAsync(Request);
        if (string.IsNullOrWhiteSpace(uid))
            return Unauthorized(new { error = "Invalid or expired session/token." });

        var session = await _service.GetReviewSessionAsync(uid, count);
        return Ok(session);
    }
}
