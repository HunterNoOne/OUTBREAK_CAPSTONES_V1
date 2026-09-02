namespace Outbreak.Api.DTOs.Educational;

/// <summary>
/// Một câu hỏi trắc nghiệm y tế trong bộ câu hỏi Quiz.
/// </summary>
public record QuizQuestionDto(
    string ContentId,
    string Question,
    string[] Options,       // Luôn có 4 lựa chọn: index 0 = A, 1 = B, 2 = C, 3 = D
    int    CorrectIndex,    // Index của đáp án đúng (0–3)
    string Explanation,     // Lời giải thích y tế ngắn sau khi trả lời
    string Category         // "prevention" | "vaccination" | "quarantine" | "contact_tracing" | "epidemiology"
);

/// <summary>
/// Bộ câu hỏi quiz trả về cho client (1 session = 10 câu).
/// </summary>
public record QuizSessionDto(
    string              SessionId,   // UUID duy nhất để định danh session
    QuizQuestionDto[]   Questions,   // Luôn đúng 10 câu
    bool                AiGenerated  // true nếu được sinh bởi AI, false nếu từ kho Firestore
);

/// <summary>
/// Câu trả lời cho 1 câu hỏi trong session.
/// </summary>
public record QuizAnswerDto(
    string ContentId,
    int    SelectedIndex  // -1 nếu hết giờ (timeout), 0-3 nếu có chọn
);

/// <summary>
/// Request gửi lên khi người chơi nộp bài hoàn chỉnh 10 câu.
/// </summary>
public record QuizSubmitRequest(
    string          SessionId,
    string          Uid,         // Firebase UID của người chơi (để log, không bắt buộc)
    QuizAnswerDto[] Answers      // Danh sách 10 câu trả lời theo thứ tự
);

/// <summary>
/// Chi tiết kết quả từng câu (dùng hiển thị màn hình Tổng Kết).
/// </summary>
public record QuizAnswerResultDto(
    string ContentId,
    bool   IsCorrect,
    int    CorrectIndex,
    int    SelectedIndex,
    string Explanation
);

/// <summary>
/// Kết quả tổng hợp sau khi nộp bài.
/// </summary>
public record QuizSubmitResponse(
    int                     CorrectCount,   // Số câu đúng (0–10)
    int                     TotalCount,     // Luôn là 10
    bool                    Passed,         // true nếu CorrectCount >= 8
    bool                    SkillPointAwarded, // true khi Passed
    QuizAnswerResultDto[]   Details         // Kết quả chi tiết từng câu
);
