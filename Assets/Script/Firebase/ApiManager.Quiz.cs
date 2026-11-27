using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public partial class ApiManager
{
    // ══════════════════════════════════════════════════════════════════════════
    // EDUCATIONAL QUIZ
    // ══════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// GET /api/educational/quiz/session?count={count}&amp;useAi=true
    /// Trả về bộ câu hỏi Quiz (mặc định 10 câu). Nếu API lỗi/mất mạng → trả về offline fallback.
    /// </summary>
    public async Task<QuizSessionData> GetQuizSessionAsync(string category = "", bool useAi = true, int count = 10)
    {
        int safeCount = Mathf.Max(1, count);
        var url = $"{GetBaseUrl()}/api/educational/quiz/session?count={safeCount}&useAi={useAi.ToString().ToLower()}";
        if (!string.IsNullOrWhiteSpace(category))
            url += $"&category={UnityWebRequest.EscapeURL(category)}";

        Debug.Log($"[ApiManager] GET {url}");

        using var req = UnityWebRequest.Get(url);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        req.certificateHandler = new AcceptAllCertificates();
#endif
        req.timeout = 10;

        try
        {
            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (req.result == UnityWebRequest.Result.Success)
            {
                var session = JsonUtility.FromJson<QuizSessionData>(req.downloadHandler.text);
                if (session?.questions != null && session.questions.Length > 0)
                {
                    Debug.Log($"[ApiManager] Quiz session fetched: {session.questions.Length} questions (AI={session.aiGenerated}).");
                    return session;
                }
            }

            Debug.LogWarning($"[ApiManager] Quiz API failed ({req.responseCode}) – using offline fallback.");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[ApiManager] Quiz API exception: {ex.Message} – using offline fallback.");
        }

        return GetOfflineQuizSession();
    }

    /// <summary>
    /// POST /api/educational/quiz/submit
    /// Gửi bài nộp và nhận kết quả chấm điểm từ server.
    /// Nếu lỗi mạng → tự chấm offline dựa vào correctIndex trong câu hỏi.
    /// </summary>
    public async Task<QuizSubmitResponse> SubmitQuizAsync(
        string sessionId,
        QuizQuestionData[] questions,
        int[] selectedIndexes)
    {
        var answers = new QuizAnswerData[questions.Length];
        for (int i = 0; i < questions.Length; i++)
            answers[i] = new QuizAnswerData { contentId = questions[i].contentId, selectedIndex = selectedIndexes[i] };

        var payload = new QuizSubmitRequest
        {
            sessionId = sessionId,
            uid       = GameSession.CurrentUser != null ? GameSession.CurrentUser.uid : string.Empty,
            answers   = answers
        };

        string body = JsonUtility.ToJson(payload);
        string url  = $"{GetBaseUrl()}/api/educational/quiz/submit";

        Debug.Log($"[ApiManager] POST {url}");

        using var req = new UnityWebRequest(url, "POST");
        req.uploadHandler   = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(body));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        req.certificateHandler = new AcceptAllCertificates();
#endif
        req.timeout = 10;

        try
        {
            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (req.result == UnityWebRequest.Result.Success)
            {
                var result = JsonUtility.FromJson<QuizSubmitResponse>(req.downloadHandler.text);
                if (result != null)
                {
                    Debug.Log($"[ApiManager] Quiz submit: {result.correctCount}/{result.totalCount} Passed={result.passed}");
                    return result;
                }
            }

            Debug.LogWarning($"[ApiManager] Quiz submit API failed – using offline grading.");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[ApiManager] Quiz submit exception: {ex.Message} – using offline grading.");
        }

        // Offline grading fallback
        return GradeOffline(questions, selectedIndexes);
    }

    // ── Offline fallback: 10 câu hardcoded tiếng Việt ──────────────────────
    public static QuizSessionData GetOfflineQuizSession()
    {
        return new QuizSessionData
        {
            sessionId   = "offline_" + System.DateTime.UtcNow.Ticks,
            aiGenerated = false,
            questions   = new[]
            {
                Q("off_001",
                  "Hành động nào giúp ngăn ngừa lây lan virus qua đường hô hấp hiệu quả nhất?",
                  new[]{"A. Đeo khẩu trang đúng cách","B. Tập thể dục nhiều hơn","C. Uống nước đá","D. Ở nơi đông người"},
                  0, "Đeo khẩu trang đúng cách ngăn giọt bắn mang mầm bệnh phát tán.", "prevention"),
                Q("off_002",
                  "Truy vết tiếp xúc (Contact Tracing) là gì?",
                  new[]{"A. Tìm người bị nhiễm","B. Theo dõi người đã tiếp xúc với ca nhiễm","C. Xây bệnh viện dã chiến","D. Phân phát vắc-xin"},
                  1, "Truy vết tiếp xúc xác định và cách ly sớm người có nguy cơ.", "contact_tracing"),
                Q("off_003",
                  "Nên rửa tay trong bao lâu để loại bỏ virus hiệu quả?",
                  new[]{"A. 5 giây","B. 10 giây","C. 20 giây","D. 60 giây"},
                  2, "Rửa tay ít nhất 20 giây loại bỏ phần lớn mầm bệnh.", "prevention"),
                Q("off_004",
                  "Vắc-xin bảo vệ cơ thể bằng cách nào?",
                  new[]{"A. Tiêu diệt virus trực tiếp","B. Huấn luyện hệ miễn dịch","C. Ngăn virus xâm nhập","D. Tăng cường vitamin"},
                  1, "Vắc-xin kích thích hệ miễn dịch tạo kháng thể.", "vaccination"),
                Q("off_005",
                  "Chỉ số R0 trong dịch tễ học có nghĩa là gì?",
                  new[]{"A. Tỉ lệ tử vong","B. Số người trung bình bị lây từ 1 ca","C. Thời gian hồi phục","D. Nồng độ virus"},
                  1, "R0 > 1 nghĩa là dịch bệnh đang bùng phát.", "epidemiology"),
                Q("off_006",
                  "Khác biệt giữa Cách ly (Quarantine) và Phong tỏa (Isolation) là gì?",
                  new[]{"A. Không khác","B. Cách ly cho người tiếp xúc, phong tỏa cho người đã nhiễm","C. Ngược lại B","D. Cách ly ngắn hơn"},
                  1, "Cách ly: tiếp xúc nguy cơ. Phong tỏa: đã xác nhận nhiễm.", "quarantine"),
                Q("off_007",
                  "Miễn dịch cộng đồng đạt được khi nào?",
                  new[]{"A. 10% dân số tiêm phòng","B. Toàn bộ dân số nhiễm","C. 60–90% dân số có miễn dịch","D. Không còn bệnh nhân"},
                  2, "Miễn dịch cộng đồng bảo vệ cả người chưa tiêm.", "vaccination"),
                Q("off_008",
                  "Giai đoạn nào quan trọng nhất để hạn chế quy mô bùng phát?",
                  new[]{"A. Hồi phục","B. Giảm nhẹ","C. Phát hiện & khoanh vùng sớm","D. Tái thiết"},
                  2, "Phát hiện sớm và khoanh vùng nhanh hiệu quả nhất.", "epidemic_response"),
                Q("off_009",
                  "Virus KHÔNG có khả năng nào sau đây?",
                  new[]{"A. Lây truyền người sang người","B. Tự sinh sản ngoài vật chủ","C. Gây đột biến gen","D. Kích hoạt viêm"},
                  1, "Virus cần tế bào sống của vật chủ để nhân lên.", "epidemiology"),
                Q("off_010",
                  "Can thiệp y tế sớm có thể giảm tỉ lệ tử vong xuống khoảng bao nhiêu?",
                  new[]{"A. 5%","B. 10%","C. 25%","D. 50%"},
                  3, "Ứng phó y tế nhanh có thể giảm tỉ lệ tử vong đến 50%.", "epidemic_response"),
            }
        };
    }

    private static QuizQuestionData Q(string id, string q, string[] opts, int ci, string exp, string cat)
        => new QuizQuestionData { contentId = id, question = q, options = opts, correctIndex = ci, explanation = exp, category = cat };

    public static QuizSubmitResponse GradeOffline(QuizQuestionData[] questions, int[] selected)
    {
        int correct = 0;
        var details = new System.Collections.Generic.List<QuizAnswerResultData>();
        for (int i = 0; i < questions.Length; i++)
        {
            bool ok = selected[i] == questions[i].correctIndex;
            if (ok) correct++;
            details.Add(new QuizAnswerResultData
            {
                contentId    = questions[i].contentId,
                isCorrect    = ok,
                correctIndex = questions[i].correctIndex,
                selectedIndex= selected[i],
                explanation  = questions[i].explanation
            });
        }
        bool passed = correct >= 8;
        return new QuizSubmitResponse
        {
            correctCount      = correct,
            totalCount        = questions.Length,
            passed            = passed,
            skillPointAwarded = passed,
            details           = details.ToArray()
        };
    }
}



// ── Helpers ────────────────────────────────────────────────────────────────

#if UNITY_EDITOR || DEVELOPMENT_BUILD
internal class AcceptAllCertificates : CertificateHandler
{
    protected override bool ValidateCertificate(byte[] certificateData) => true;
}
#endif
