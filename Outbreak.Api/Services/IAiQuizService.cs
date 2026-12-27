using Outbreak.Api.DTOs.Educational;

namespace Outbreak.Api.Services;

/// <summary>
/// Contract cho service sinh câu hỏi quiz y tế bằng AI.
/// </summary>
public interface IAiQuizService
{
    Task<QuizQuestionDto[]?> GenerateQuestionsAsync(int count = 10, string? category = null, CancellationToken ct = default);
    Task<(QuizQuestionDto[]? Questions, string? RejectionReason)> GenerateFromDocumentAsync(string? documentText, string? pdfBase64, string subject = "health", int count = 12, CancellationToken ct = default);
}
