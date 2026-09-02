using Microsoft.AspNetCore.Mvc;
using Outbreak.Api.DTOs.Educational;
using Outbreak.Api.Services;

namespace Outbreak.Api.Controllers;

/// <summary>
/// REST API phục vụ Module Học Tập (Educational Quiz) trong OUTBREAK.
/// Base route: /api/educational
/// </summary>
[ApiController]
[Route("api/educational")]
[Produces("application/json")]
public class EducationalController : ControllerBase
{
    private readonly EducationalService          _service;
    private readonly ILogger<EducationalController> _logger;

    public EducationalController(EducationalService service, ILogger<EducationalController> logger)
    {
        _service = service;
        _logger  = logger;
    }

    // ══════════════════════════════════════════════════════════════════════════
    // GET /api/educational/quiz/session
    // ══════════════════════════════════════════════════════════════════════════

    /// <param name="category">Lọc theo chủ đề (tuỳ chọn): prevention | vaccination | quarantine | contact_tracing | epidemiology</param>
    /// <param name="count">Số câu hỏi (mặc định 10, tối đa 20)</param>
    /// <param name="useAi">Có dùng AI để sinh câu hỏi mới hay không (mặc định true)</param>
    /// <response code="200">Trả về QuizSessionDto chứa danh sách câu hỏi.</response>
    [HttpGet("quiz/session")]
    [ProducesResponseType(typeof(QuizSessionDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQuizSession(
        [FromQuery] string? category = null,
        [FromQuery] int     count    = 10,
        [FromQuery] bool    useAi   = true)
    {
        count = Math.Clamp(count, 1, 20);

        _logger.LogInformation("[Educational] GetQuizSession category={Cat} count={Count} useAi={UseAi}",
            category, count, useAi);

        var session = await _service.GetSessionAsync(category, useAi);
        return Ok(session);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // POST /api/educational/quiz/submit
    // ══════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Nộp bài Quiz: Server chấm điểm và trả về kết quả chi tiết.
    /// Nếu đúng >= 8/10 câu: trường <c>Passed = true</c> và <c>SkillPointAwarded = true</c>
    /// — Unity Client chịu trách nhiệm cộng SkillPoint cho nhân vật trong trận.
    /// </summary>
    /// <response code="200">Kết quả chấm điểm chi tiết.</response>
    /// <response code="400">Danh sách câu trả lời không hợp lệ (thiếu câu, null...).</response>
    [HttpPost("quiz/submit")]
    [ProducesResponseType(typeof(QuizSubmitResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubmitQuiz([FromBody] QuizSubmitRequest request)
    {
        if (request.Answers is null or { Length: 0 })
            return BadRequest(new { error = "Answers list cannot be empty." });

        _logger.LogInformation("[Educational] SubmitQuiz uid={Uid} answerCount={Count}",
            request.Uid, request.Answers.Length);

        var result = await _service.SubmitAsync(request);
        return Ok(result);
    }
}
