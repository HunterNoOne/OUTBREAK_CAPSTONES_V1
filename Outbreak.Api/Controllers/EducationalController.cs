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

        var resolvedUid = await ResolveUidAsync(request.Uid);
        _logger.LogInformation("[Educational] SubmitQuiz uid={Uid} answerCount={Count}",
            resolvedUid, request.Answers.Length);

        var result = await _service.SubmitAsync(request, resolvedUid);
        return Ok(result);
    }

    [HttpGet("stats")]
    [ProducesResponseType(typeof(UserQuizStatsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetUserStats([FromQuery] string? uid = null)
    {
        var resolvedUid = await ResolveUidAsync(uid);
        if (string.IsNullOrWhiteSpace(resolvedUid))
            return BadRequest(new { error = "User uid or valid authentication is required." });

        var stats = await _service.GetUserStatsAsync(resolvedUid);
        return Ok(stats);
    }

    [HttpGet("quiz/review")]
    [ProducesResponseType(typeof(QuizSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetReviewSession(
        [FromQuery] string? uid = null,
        [FromQuery] int count = 10)
    {
        var resolvedUid = await ResolveUidAsync(uid);
        if (string.IsNullOrWhiteSpace(resolvedUid))
            return BadRequest(new { error = "User uid or valid authentication is required." });

        var session = await _service.GetReviewSessionAsync(resolvedUid, count);
        return Ok(session);
    }

    private async Task<string?> ResolveUidAsync(string? fallbackUid)
    {
        var authenticatedUid = await _authenticator.AuthenticateAsync(Request);
        return !string.IsNullOrWhiteSpace(authenticatedUid) ? authenticatedUid : fallbackUid;
    }
}
