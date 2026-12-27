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
    private readonly IAiQuizService _aiQuiz;
    private readonly IRequestAuthenticator _authenticator;
    private readonly ILogger<EducationalController> _logger;

    public EducationalController(
        EducationalService service,
        IAiQuizService aiQuiz,
        IRequestAuthenticator authenticator,
        ILogger<EducationalController> logger)
    {
        _service = service;
        _aiQuiz = aiQuiz;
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

    public sealed record DocumentQuizRequest(string? Subject, string? DocumentText, string? PdfBase64, int Count = 12);

    private static string NormalizeStudySubject(string? raw) => (raw ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "it" or "cntt" => "it",
        "english" or "en" => "english",
        _ => "health"
    };

    [HttpPost("quiz/from-document")]
    [ProducesResponseType(typeof(QuizSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GenerateQuizFromDocument([FromBody] DocumentQuizRequest request, CancellationToken ct)
    {
        string? uid = await _authenticator.AuthenticateAsync(Request);
        if (string.IsNullOrWhiteSpace(uid))
            return Unauthorized(new { error = "Sign in required to save personal study quizzes." });

        bool hasText = !string.IsNullOrWhiteSpace(request.DocumentText);
        bool hasPdf = !string.IsNullOrWhiteSpace(request.PdfBase64);
        if (!hasText && !hasPdf)
            return BadRequest(new { error = "Please provide document text or a PDF file." });

        if (hasPdf && request.PdfBase64!.Length > 7_000_000) // ~5 MB binary
            return BadRequest(new { error = "PDF file is too large (max 5 MB)." });

        string subject = NormalizeStudySubject(request.Subject);
        int count = Math.Clamp(request.Count, 5, 20);
        var (questions, rejectionReason) = await _aiQuiz.GenerateFromDocumentAsync(request.DocumentText, request.PdfBase64, subject, count, ct);

        if (!string.IsNullOrEmpty(rejectionReason))
        {
            string msg = rejectionReason == "OFF_TOPIC"
                ? "Document does not match the selected subject (IT / English / Health)."
                : "Document contains inappropriate or unsafe content.";
            return BadRequest(new { error = msg, code = rejectionReason });
        }

        if (questions is null or { Length: 0 })
            return StatusCode(StatusCodes.Status502BadGateway, new { error = "AI could not generate questions from this document." });

        await _service.SaveUserStudyQuestionsAsync(uid, subject, questions, ct);

        string sessionId = $"doc_{subject}_{Guid.NewGuid():N}";
        return Ok(new QuizSessionDto(sessionId, questions, AiGenerated: true));
    }

    [HttpGet("quiz/my-study")]
    [ProducesResponseType(typeof(QuizSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMyStudyQuiz([FromQuery] string? subject = "health", [FromQuery] int count = 20, CancellationToken ct = default)
    {
        string? uid = await _authenticator.AuthenticateAsync(Request);
        if (string.IsNullOrWhiteSpace(uid))
            return Unauthorized(new { error = "Sign in required to load personal study quizzes." });

        string normalized = NormalizeStudySubject(subject);
        var session = await _service.GetUserStudySessionAsync(uid, normalized, Math.Clamp(count, 1, 30), ct);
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
