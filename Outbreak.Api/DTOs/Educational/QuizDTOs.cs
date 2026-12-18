namespace Outbreak.Api.DTOs.Educational;

public record QuizQuestionDto(
    string ContentId,
    string Question,
    string[] Options,
    int CorrectIndex,
    string Explanation,
    string Category
);

public record QuizSessionDto(
    string SessionId,
    QuizQuestionDto[] Questions,
    bool AiGenerated
);

public record QuizAnswerDto(
    string ContentId,
    int SelectedIndex
);

public record QuizSubmitRequest(
    string SessionId,
    string Uid,
    QuizAnswerDto[] Answers
);

public record QuizAnswerResultDto(
    string ContentId,
    bool IsCorrect,
    int CorrectIndex,
    int SelectedIndex,
    string Explanation
);

public record QuizSubmitResponse(
    int CorrectCount,
    int TotalCount,
    bool Passed,
    bool SkillPointAwarded,
    QuizAnswerResultDto[] Details
);

public record UserCategoryStatDto(
    string Category,
    int Answered,
    int Correct,
    double AccuracyRate
);

public record UserQuizStatsDto(
    string Uid,
    int TotalAnswered,
    int TotalCorrect,
    double AccuracyRate,
    int PendingWrongCount,
    UserCategoryStatDto[] CategoryStats
);

public record QuestionAnalyticsDto(
    string ContentId,
    string Question,
    string Category,
    int TotalAttempts,
    int CorrectCount,
    int WrongCount,
    double WrongRate
);

public record QuizAnalyticsSummaryDto(
    int TotalQuestions,
    int TotalAttempts,
    double OverallAccuracyRate,
    QuestionAnalyticsDto[] MostMissed,
    QuestionAnalyticsDto[] MostAccurate
);
