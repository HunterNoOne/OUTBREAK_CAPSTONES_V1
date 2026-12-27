using Google.Cloud.Firestore;
using Outbreak.Api.DTOs.Educational;

namespace Outbreak.Api.Services;


public sealed class EducationalService
{
    private const int SessionSize  = 10;   // Số câu mỗi session
    private const int PassThreshold = 8;   // Số câu đúng tối thiểu để nhận Skill Point

    private readonly FirestoreDb          _db;
    private readonly IAiQuizService       _ai;
    private readonly ILogger<EducationalService> _logger;

    public EducationalService(
        FirestoreDb db,
        IAiQuizService ai,
        ILogger<EducationalService> logger)
    {
        _db     = db;
        _ai     = ai;
        _logger = logger;
    }

    public async Task<QuizSessionDto> GetSessionAsync(
        string?           category   = null,
        bool              useAi      = true,
        CancellationToken ct         = default)
    {
        var sessionId    = Guid.NewGuid().ToString("N")[..12];
        bool aiGenerated = false;
        var rng          = new Random();

        // 1. Đọc cấu hình động từ Firestore system_config/ai_settings
        bool dynamicAiEnabled = true;
        int  dynamicAiChance  = 10;
        try
        {
            var configSnap = await _db.Collection("system_config").Document("ai_settings").GetSnapshotAsync(ct);
            if (configSnap.Exists)
            {
                if (configSnap.TryGetValue<bool>("aiEnabled", out var ae)) dynamicAiEnabled = ae;
                if (configSnap.TryGetValue<int>("aiChancePercent", out var ac)) dynamicAiChance = ac;
            }
        }
        catch { /* fallback mặc định */ }

        // 2. Kiểm tra kho Firestore trước
        var pool = await FetchFromFirestoreAsync(50, category, ct);
        QuizQuestionDto[]? questions = null;

        // Quyết định có cần gọi AI không dựa trên cài đặt từ Dashboard:
        bool shouldTriggerAi = useAi && dynamicAiEnabled && (pool.Length < SessionSize || rng.Next(100) < dynamicAiChance);

        if (shouldTriggerAi)
        {
            _logger.LogInformation("[Educational] Triggering Gemini AI (Reason: {Reason}, Chance: {Chance}%)",
                pool.Length < SessionSize ? "Pool under threshold" : "Dashboard Chance", dynamicAiChance);

            questions   = await _ai.GenerateQuestionsAsync(SessionSize, category, ct);
            aiGenerated = questions is { Length: > 0 };

            if (aiGenerated)
            {
                // Lưu câu hỏi mới vào Firestore để làm giàu kho cho các lần chơi sau
                _ = Task.Run(() => PersistAiQuestionsAsync(questions!, category), CancellationToken.None);
            }
        }

        // 2. Nếu không gọi AI hoặc AI lỗi -> Dùng kho Firestore đã fetch (không trộn câu hỏi hardcoded fallback)
        if (questions is null or { Length: 0 } && pool.Length > 0)
        {
            _logger.LogInformation("[Educational] Using Firestore pool ({Count} questions available).", pool.Length);
            questions = pool.OrderBy(_ => rng.Next()).Take(SessionSize).ToArray();
        }

        if (questions is null or { Length: 0 })
        {
            _logger.LogWarning("[Educational] No quiz questions available in AI or Firestore pool.");
            return new QuizSessionDto(sessionId, Array.Empty<QuizQuestionDto>(), aiGenerated);
        }

        var shuffled = questions.OrderBy(_ => rng.Next()).Take(SessionSize).ToArray();
        return new QuizSessionDto(sessionId, shuffled, aiGenerated);
    }


    public async Task<QuizSubmitResponse> SubmitAsync(
        QuizSubmitRequest request,
        string? resolvedUid = null,
        CancellationToken ct = default)
    {
        var uid = !string.IsNullOrWhiteSpace(resolvedUid) ? resolvedUid : request.Uid;
        var answerMap = await BuildAnswerMapAsync(
            request.Answers.Select(a => a.ContentId).ToList(), ct);

        var details = new List<QuizAnswerResultDto>();
        var gradedItems = new List<(QuizQuestionDto Question, bool IsCorrect)>();
        int correct = 0;

        foreach (var answer in request.Answers)
        {
            if (!answerMap.TryGetValue(answer.ContentId, out var stored))
            {
                details.Add(new QuizAnswerResultDto(
                    answer.ContentId, false, -1, answer.SelectedIndex, "Không tìm thấy câu hỏi."));
                continue;
            }

            bool isCorrect = answer.SelectedIndex == stored.CorrectIndex;
            if (isCorrect) correct++;

            gradedItems.Add((stored, isCorrect));
            details.Add(new QuizAnswerResultDto(
                answer.ContentId,
                isCorrect,
                stored.CorrectIndex,
                answer.SelectedIndex,
                stored.Explanation));
        }

        if (gradedItems.Count > 0)
        {
            bool isReviewSession = !string.IsNullOrWhiteSpace(request.SessionId) &&
                                   request.SessionId.StartsWith("rev_", StringComparison.OrdinalIgnoreCase);

            if (isReviewSession)
            {
                if (!string.IsNullOrWhiteSpace(uid))
                {
                    await UpdateWrongBankOnlyAsync(uid, gradedItems, ct);
                }
            }
            else
            {
                await UpdateQuestionAnalyticsAsync(gradedItems, ct);

                if (!string.IsNullOrWhiteSpace(uid))
                {
                    await UpdateUserStatsAndWrongBankAsync(uid, gradedItems, ct);
                }
            }
        }

        bool passed = correct >= PassThreshold;
        bool skillPointAwarded = passed;

        _logger.LogInformation(
            "[Educational] Uid={Uid} Score={Score}/{Total} Passed={Passed}",
            uid, correct, request.Answers.Length, passed);

        return new QuizSubmitResponse(correct, request.Answers.Length, passed, skillPointAwarded, details.ToArray());
    }

    public async Task<UserQuizStatsDto> GetUserStatsAsync(string uid, CancellationToken ct = default)
    {
        var userRef = _db.Collection("users").Document(uid);
        var userSnap = await userRef.GetSnapshotAsync(ct);
        var wrongSnap = await userRef.Collection("wrong_questions").GetSnapshotAsync(ct);

        int totalAnswered = userSnap.Exists ? ReadInt(userSnap, "quizTotalAnswered") : 0;
        int totalCorrect = userSnap.Exists ? ReadInt(userSnap, "quizTotalCorrect") : 0;
        var categoryStats = userSnap.Exists
            ? ReadCategoryStats(userSnap)
            : new Dictionary<string, (int Answered, int Correct)>(StringComparer.OrdinalIgnoreCase);

        return new UserQuizStatsDto(
            uid,
            totalAnswered,
            totalCorrect,
            QuizAnalyticsCalculator.CalculateRate(totalCorrect, totalAnswered),
            wrongSnap.Count,
            QuizAnalyticsCalculator.ToCategoryStatDtos(categoryStats));
    }

    public async Task<QuizSessionDto> GetReviewSessionAsync(
        string uid,
        int count = SessionSize,
        CancellationToken ct = default)
    {
        int clampedCount = Math.Clamp(count, 1, 20);
        var sessionId = $"rev_{Guid.NewGuid():N}"[..16];

        var wrongSnap = await _db.Collection("users")
            .Document(uid)
            .Collection("wrong_questions")
            .GetSnapshotAsync(ct);

        if (wrongSnap.Count == 0)
        {
            return new QuizSessionDto(sessionId, Array.Empty<QuizQuestionDto>(), false);
        }

        var orderedIds = wrongSnap.Documents
            .Select(doc => new
            {
                doc.Id,
                WrongCount = ReadInt(doc, "wrongCount", 1),
                LastWrongAt = doc.TryGetValue<Timestamp>("lastWrongAt", out var ts)
                    ? ts.ToDateTime()
                    : DateTime.MinValue
            })
            .OrderByDescending(x => x.WrongCount)
            .ThenByDescending(x => x.LastWrongAt)
            .Take(clampedCount)
            .Select(x => x.Id)
            .ToList();

        var answerMap = await BuildAnswerMapAsync(orderedIds, ct);
        var questions = orderedIds
            .Where(answerMap.ContainsKey)
            .Select(id => answerMap[id])
            .ToArray();

        return new QuizSessionDto(sessionId, questions, false);
    }

    public async Task<QuizAnalyticsSummaryDto> GetQuestionAnalyticsAsync(
        int topN = 10,
        CancellationToken ct = default)
    {
        var snap = await _db.Collection("educational_content")
            .WhereEqualTo("type", "quiz")
            .GetSnapshotAsync(ct);

        var items = snap.Documents.Select(doc =>
        {
            int attempts = ReadInt(doc, "totalAttempts");
            int correct = ReadInt(doc, "correctCount");
            int wrong = ReadInt(doc, "wrongCount");
            string contentId = doc.TryGetValue<string>("contentId", out var cid) ? cid : doc.Id;
            string question = doc.TryGetValue<string>("question", out var q) ? q : string.Empty;
            string category = doc.TryGetValue<string>("category", out var cat) ? cat : "general";

            return new QuestionAnalyticsDto(
                contentId,
                question,
                category,
                attempts,
                correct,
                wrong,
                QuizAnalyticsCalculator.CalculateRate(wrong, attempts));
        });

        return QuizAnalyticsCalculator.BuildSummary(items, topN);
    }

    private async Task UpdateQuestionAnalyticsAsync(
        List<(QuizQuestionDto Question, bool IsCorrect)> gradedItems,
        CancellationToken ct)
    {
        try
        {
            var batch = _db.StartBatch();
            foreach (var (question, isCorrect) in gradedItems)
            {
                var docRef = _db.Collection("educational_content").Document(question.ContentId);
                batch.Set(docRef, new Dictionary<string, object>
                {
                    ["totalAttempts"] = FieldValue.Increment(1),
                    ["correctCount"] = FieldValue.Increment(isCorrect ? 1 : 0),
                    ["wrongCount"] = FieldValue.Increment(isCorrect ? 0 : 1)
                }, SetOptions.MergeAll);
            }
            await batch.CommitAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Educational] Failed to update question analytics.");
        }
    }

    private async Task UpdateWrongBankOnlyAsync(
        string uid,
        List<(QuizQuestionDto Question, bool IsCorrect)> gradedItems,
        CancellationToken ct)
    {
        try
        {
            var wrongCollection = _db.Collection("users").Document(uid).Collection("wrong_questions");
            var batch = _db.StartBatch();
            var now = Timestamp.GetCurrentTimestamp();

            foreach (var (question, isCorrect) in gradedItems)
            {
                var wrongDocRef = wrongCollection.Document(question.ContentId);
                if (isCorrect)
                {
                    batch.Delete(wrongDocRef);
                }
                else
                {
                    batch.Set(wrongDocRef, new Dictionary<string, object>
                    {
                        ["contentId"] = question.ContentId,
                        ["category"] = question.Category,
                        ["wrongCount"] = FieldValue.Increment(1),
                        ["lastWrongAt"] = now
                    }, SetOptions.MergeAll);
                }
            }

            await batch.CommitAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Educational] Failed to update wrong bank during review for {Uid}.", uid);
        }
    }

    private async Task UpdateUserStatsAndWrongBankAsync(
        string uid,
        List<(QuizQuestionDto Question, bool IsCorrect)> gradedItems,
        CancellationToken ct)
    {
        try
        {
            var userRef = _db.Collection("users").Document(uid);
            var userSnap = await userRef.GetSnapshotAsync(ct);

            int prevAnswered = userSnap.Exists ? ReadInt(userSnap, "quizTotalAnswered") : 0;
            int prevCorrect = userSnap.Exists ? ReadInt(userSnap, "quizTotalCorrect") : 0;
            var existingCategories = userSnap.Exists
                ? ReadCategoryStats(userSnap)
                : new Dictionary<string, (int Answered, int Correct)>(StringComparer.OrdinalIgnoreCase);

            int addedAnswered = gradedItems.Count;
            int addedCorrect = gradedItems.Count(x => x.IsCorrect);
            int nextAnswered = prevAnswered + addedAnswered;
            int nextCorrect = prevCorrect + addedCorrect;

            var mergedCategories = QuizAnalyticsCalculator.MergeCategoryStats(
                existingCategories,
                gradedItems.Select(x => (x.Question.Category, x.IsCorrect)));

            var serializedCategories = mergedCategories.ToDictionary(
                kv => kv.Key,
                kv => (object)new Dictionary<string, object>
                {
                    ["answered"] = kv.Value.Answered,
                    ["correct"] = kv.Value.Correct
                });

            var batch = _db.StartBatch();
            batch.Set(userRef, new Dictionary<string, object>
            {
                ["quizTotalAnswered"] = nextAnswered,
                ["quizTotalCorrect"] = nextCorrect,
                ["quizAccuracyRate"] = QuizAnalyticsCalculator.CalculateRate(nextCorrect, nextAnswered),
                ["quizCategoryStats"] = serializedCategories
            }, SetOptions.MergeAll);

            var wrongCollection = userRef.Collection("wrong_questions");
            var now = Timestamp.GetCurrentTimestamp();

            foreach (var (question, isCorrect) in gradedItems)
            {
                var wrongDocRef = wrongCollection.Document(question.ContentId);
                if (isCorrect)
                {
                    batch.Delete(wrongDocRef);
                }
                else
                {
                    batch.Set(wrongDocRef, new Dictionary<string, object>
                    {
                        ["contentId"] = question.ContentId,
                        ["category"] = question.Category,
                        ["wrongCount"] = FieldValue.Increment(1),
                        ["lastWrongAt"] = now
                    }, SetOptions.MergeAll);
                }
            }

            await batch.CommitAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Educational] Failed to update user stats and wrong bank for {Uid}.", uid);
        }
    }

    private static int ReadInt(DocumentSnapshot doc, string field, int fallback = 0)
    {
        if (!doc.ContainsField(field)) return fallback;
        try
        {
            return Convert.ToInt32(doc.GetValue<object>(field));
        }
        catch
        {
            return fallback;
        }
    }

    private static Dictionary<string, (int Answered, int Correct)> ReadCategoryStats(DocumentSnapshot doc)
    {
        var result = new Dictionary<string, (int Answered, int Correct)>(StringComparer.OrdinalIgnoreCase);
        if (!doc.TryGetValue<Dictionary<string, object>>("quizCategoryStats", out var raw) || raw is null)
        {
            return result;
        }

        foreach (var (category, value) in raw)
        {
            if (value is Dictionary<string, object> map)
            {
                int answered = map.TryGetValue("answered", out var a) ? Convert.ToInt32(a) : 0;
                int correct = map.TryGetValue("correct", out var c) ? Convert.ToInt32(c) : 0;
                result[category] = (answered, correct);
            }
        }

        return result;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private helpers
    // ─────────────────────────────────────────────────────────────────────────

    private async Task<QuizQuestionDto[]> FetchFromFirestoreAsync(
        int count, string? category, CancellationToken ct)
    {
        try
        {
            Query query = _db.Collection("educational_content")
                             .WhereEqualTo("type", "quiz");

            if (!string.IsNullOrWhiteSpace(category))
                query = query.WhereEqualTo("category", category);

            var snap = await query.GetSnapshotAsync(ct);
            var rng  = new Random();

            return snap.Documents
                .OrderBy(_ => rng.Next())
                .Take(count)
                .Select(MapFirestoreDoc)
                .Where(q => q is not null)
                .Cast<QuizQuestionDto>()
                .ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Educational] Firestore fetch failed.");
            return Array.Empty<QuizQuestionDto>();
        }
    }

    private static QuizQuestionDto? MapFirestoreDoc(DocumentSnapshot doc)
    {
        if (!doc.Exists) return null;

        // Hỗ trợ cả 2 schema: structured (options/correctIndex) và legacy (text pipe)
        if (doc.TryGetValue<string[]>("options", out var opts) &&
            doc.TryGetValue<int>("correctIndex", out var idx))
        {
            return new QuizQuestionDto(
                doc.Id,
                doc.TryGetValue<string>("question", out var q) ? q : doc.GetValue<string>("text"),
                opts,
                idx,
                doc.TryGetValue<string>("explanation", out var ex) ? ex : string.Empty,
                doc.TryGetValue<string>("category", out var cat) ? cat : "general");
        }

        // Legacy: text dạng "Câu hỏi? (A) ... (B) ... (C) ... | Answer: A"
        // Bỏ qua, không đủ dữ liệu cấu trúc
        return null;
    }

    private async Task<Dictionary<string, QuizQuestionDto>> BuildAnswerMapAsync(
        List<string> contentIds, CancellationToken ct)
    {
        var map = new Dictionary<string, QuizQuestionDto>();
        try
        {
            var refs  = contentIds.Select(id => _db.Collection("educational_content").Document(id)).ToList();
            var snaps = await _db.GetAllSnapshotsAsync(refs, ct);
            foreach (var snap in snaps)
            {
                var dto = MapFirestoreDoc(snap);
                if (dto is not null) map[dto.ContentId] = dto;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Educational] BuildAnswerMap failed.");
        }
        return map;
    }

    private async Task PersistAiQuestionsAsync(QuizQuestionDto[] questions, string? category)
    {
        try
        {
            var batch = _db.StartBatch();
            foreach (var q in questions)
            {
                var docRef = _db.Collection("educational_content").Document($"ai_{q.ContentId}_{Guid.NewGuid():N}"[..20]);
                batch.Set(docRef, new Dictionary<string, object>
                {
                    ["contentId"]    = docRef.Id,
                    ["type"]         = "quiz",
                    ["question"]     = q.Question,
                    ["options"]      = q.Options,
                    ["correctIndex"] = q.CorrectIndex,
                    ["explanation"]  = q.Explanation,
                    ["category"]     = q.Category,
                    ["aiGenerated"]  = true,
                    ["createdAt"]    = Google.Cloud.Firestore.Timestamp.GetCurrentTimestamp()
                });
            }
            await batch.CommitAsync();
            _logger.LogInformation("[Educational] Persisted {Count} AI questions to Firestore.", questions.Length);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Educational] Failed to persist AI questions – non-critical.");
        }
    }

    private const int MaxUserStudyQuestionsPerSubject = 50;

    public async Task SaveUserStudyQuestionsAsync(
        string uid, string subject, QuizQuestionDto[] questions, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(uid) || questions.Length == 0) return;
        try
        {
            var col = _db.Collection("users").Document(uid).Collection("study_quizzes");
            var existingSnap = await col.WhereEqualTo("subject", subject).GetSnapshotAsync(ct);

            var existingDocs = existingSnap.Documents
                .OrderBy(d => d.TryGetValue("createdAt", out Timestamp ts) ? ts.ToDateTime() : DateTime.MinValue)
                .ToList();

            var toSave = questions.Take(MaxUserStudyQuestionsPerSubject).ToArray();
            int overflow = (existingDocs.Count + toSave.Length) - MaxUserStudyQuestionsPerSubject;

            var batch = _db.StartBatch();
            for (int i = 0; i < overflow && i < existingDocs.Count; i++)
                batch.Delete(existingDocs[i].Reference);

            foreach (var q in toSave)
            {
                string docId = $"study_{subject}_{Guid.NewGuid():N}"[..28];
                batch.Set(col.Document(docId), new Dictionary<string, object>
                {
                    ["contentId"]    = docId,
                    ["subject"]      = subject,
                    ["category"]     = subject,
                    ["question"]     = q.Question,
                    ["options"]      = q.Options.ToList(),
                    ["correctIndex"] = q.CorrectIndex,
                    ["explanation"]  = q.Explanation,
                    ["createdAt"]    = Timestamp.GetCurrentTimestamp()
                });
            }
            await batch.CommitAsync(ct);
            _logger.LogInformation("[Educational] Saved {Count} private study questions for uid={Uid} subject={Subject} (trimmed {Trimmed})",
                toSave.Length, uid, subject, Math.Max(0, overflow));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Educational] Failed saving private study questions for uid={Uid}", uid);
        }
    }

    public async Task<QuizSessionDto> GetUserStudySessionAsync(
        string uid, string subject, int count = 20, CancellationToken ct = default)
    {
        string sessionId = $"study_{subject}_{Guid.NewGuid():N}";
        try
        {
            var snap = await _db.Collection("users").Document(uid).Collection("study_quizzes")
                .WhereEqualTo("subject", subject)
                .Limit(50)
                .GetSnapshotAsync(ct);

            var list = new List<QuizQuestionDto>();
            foreach (var doc in snap.Documents)
            {
                if (!doc.Exists) continue;
                string qText = doc.TryGetValue("question", out string qVal) ? qVal : string.Empty;
                var opts = doc.TryGetValue("options", out List<string> oVal) ? oVal.ToArray() : Array.Empty<string>();
                int cIdx = doc.TryGetValue("correctIndex", out int ciVal) ? ciVal : 0;
                string exp = doc.TryGetValue("explanation", out string eVal) ? eVal : string.Empty;
                if (string.IsNullOrWhiteSpace(qText) || opts.Length < 2) continue;
                list.Add(new QuizQuestionDto(doc.Id, qText, opts, cIdx, exp, subject));
            }

            var shuffled = list.OrderBy(_ => Random.Shared.Next()).Take(count).ToArray();
            return new QuizSessionDto(sessionId, shuffled, AiGenerated: true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Educational] Failed loading private study questions for uid={Uid}", uid);
            return new QuizSessionDto(sessionId, Array.Empty<QuizQuestionDto>(), AiGenerated: false);
        }
    }
}
