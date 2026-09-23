using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;


public class ApiManager : MonoBehaviour
{
    // ── Inspector Fields ───────────────────────────────────────────────────
    [Header("Backend Configuration")]
    [Tooltip("Base URL of the Outbreak.Api backend. No trailing slash.\nLocal:  http://localhost:5126\nDeploy: https://your-production-url")]
    [SerializeField] private string apiBaseUrl = "http://localhost:5126";

    // ── Singleton ──────────────────────────────────────────────────────────
    private static ApiManager _instance;
    public static ApiManager Instance
    {
        get
        {
            if (_instance == null)
            {
#if UNITY_2023_1_OR_NEWER
                _instance = FindFirstObjectByType<ApiManager>(FindObjectsInactive.Include);
#else
                _instance = FindObjectOfType<ApiManager>(true);
#endif
                if (_instance == null)
                {
                    var go = new GameObject("ApiManager (AutoCreated)");
                    _instance = go.AddComponent<ApiManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
        private set => _instance = value;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this);
            return;
        }
        _instance = this;
        transform.SetParent(null); // must be root before DontDestroyOnLoad
        DontDestroyOnLoad(gameObject);
    }

    private string GetBaseUrl()
        => (string.IsNullOrWhiteSpace(apiBaseUrl) ? "http://localhost:5126" : apiBaseUrl).Trim().TrimEnd('/');

    // ══════════════════════════════════════════════════════════════════════
    // 0. DIRECT EMAIL/PASSWORD LOGIN
    // ══════════════════════════════════════════════════════════════════════


    public async Task<(bool success, string message, UserProfileData profile)> PostLoginAsync(string email, string password)
    {
        string url  = $"{GetBaseUrl()}/api/auth/login";
        string body = $"{{\"email\":\"{EscapeJson(email)}\",\"password\":\"{EscapeJson(password)}\"}}";

        Debug.Log($"[ApiManager] POST {url}");

        using UnityWebRequest req = new UnityWebRequest(url, "POST");
        req.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.certificateHandler = new AcceptAllCertificates();

        var op = req.SendWebRequest();
        while (!op.isDone) await Task.Yield();

        string responseText = req.downloadHandler.text;

        if (req.result != UnityWebRequest.Result.Success)
        {
            string err = ExtractErrorMessage(responseText, req.error);
            Debug.LogError($"[ApiManager] Login failed: {err}");
            return (false, err, null);
        }

        try
        {
            // Response format: { "idToken": "...", "profile": { "uid": "...", "username": "..." } }
            // Let's parse profile
            int profileIdx = responseText.IndexOf("\"profile\":", StringComparison.OrdinalIgnoreCase);
            string profileJson = profileIdx >= 0 ? responseText.Substring(profileIdx + 10).TrimEnd('}') : responseText;

            UserProfileData profile = JsonUtility.FromJson<UserProfileData>(profileJson);
            GameSession.CurrentUser = profile;

            // Extract idToken if present
            int tokenIdx = responseText.IndexOf("\"idToken\":", StringComparison.OrdinalIgnoreCase);
            if (tokenIdx >= 0)
            {
                int start = responseText.IndexOf("\"", tokenIdx + 10);
                if (start >= 0)
                {
                    int end = responseText.IndexOf("\"", start + 1);
                    if (end > start)
                        GameSession.FirebaseIdToken = responseText.Substring(start + 1, end - start - 1);
                }
            }

            Debug.Log($"[ApiManager] Login success: uid={profile.uid}, username={profile.username}");
            return (true, "Đăng nhập thành công!", profile);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi parse profile: {ex.Message}", null);
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    // 1. GENERAL AUTH VERIFY
    // ══════════════════════════════════════════════════════════════════════

    public async Task<UserProfileData> PostAuthVerifyAsync(string idToken)
    {
        string url  = $"{GetBaseUrl()}/api/auth/verify";
        string body = $"{{\"idToken\":\"{EscapeJson(idToken)}\"}}";

        return await SendAuthRequestAsync(url, body, idToken);
    }

    // ══════════════════════════════════════════════════════════════════════
    // 2. GOOGLE LOGIN
    // ══════════════════════════════════════════════════════════════════════

    public async Task<UserProfileData> PostGoogleAuthAsync(string idToken)
    {
        string url  = $"{GetBaseUrl()}/api/auth/google";
        string body = $"{{\"idToken\":\"{EscapeJson(idToken)}\"}}";

        return await SendAuthRequestAsync(url, body, idToken);
    }

    // ══════════════════════════════════════════════════════════════════════
    // 3. EMAIL OTP REGISTRATION
    // ══════════════════════════════════════════════════════════════════════

    public async Task<(bool success, string message)> PostRegisterSendOtpAsync(string email, string username)
    {
        string url  = $"{GetBaseUrl()}/api/auth/register-send-otp";
        string body = $"{{\"email\":\"{EscapeJson(email)}\",\"username\":\"{EscapeJson(username)}\"}}";

        Debug.Log($"[ApiManager] POST {url}");

        using UnityWebRequest req = new UnityWebRequest(url, "POST");
        req.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.certificateHandler = new AcceptAllCertificates();

        var op = req.SendWebRequest();
        while (!op.isDone) await Task.Yield();

        string responseText = req.downloadHandler.text;

        if (req.result != UnityWebRequest.Result.Success)
        {
            string err = ExtractErrorMessage(responseText, req.error);
            Debug.LogError($"[ApiManager] SendOtp failed: {err}");
            return (false, err);
        }

        Debug.Log($"[ApiManager] SendOtp success: {responseText}");
        return (true, "Mã xác thực OTP đã được gửi đến email của bạn.");
    }

    /// <summary>
    /// Step 2: POST /api/auth/register-confirm
    /// Verifies OTP code, creates Firebase Auth account, and returns UserProfileData.
    /// </summary>
    public async Task<(bool success, string message, UserProfileData profile)> PostRegisterConfirmAsync(
        string email, string password, string username, string otp)
    {
        string url  = $"{GetBaseUrl()}/api/auth/register-confirm";
        string body = $"{{\"email\":\"{EscapeJson(email)}\",\"password\":\"{EscapeJson(password)}\",\"username\":\"{EscapeJson(username)}\",\"otp\":\"{EscapeJson(otp)}\"}}";

        Debug.Log($"[ApiManager] POST {url}");

        using UnityWebRequest req = new UnityWebRequest(url, "POST");
        req.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.certificateHandler = new AcceptAllCertificates();

        var op = req.SendWebRequest();
        while (!op.isDone) await Task.Yield();

        string responseText = req.downloadHandler.text;

        if (req.result != UnityWebRequest.Result.Success)
        {
            string err = ExtractErrorMessage(responseText, req.error);
            Debug.LogError($"[ApiManager] RegisterConfirm failed: {err}");
            return (false, err, null);
        }

        try
        {
            UserProfileData profile = JsonUtility.FromJson<UserProfileData>(responseText);
            GameSession.CurrentUser = profile;
            Debug.Log($"[ApiManager] RegisterConfirm success: uid={profile.uid}, username={profile.username}");
            return (true, "Đăng ký tài khoản thành công!", profile);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi parse dữ liệu người dùng: {ex.Message}", null);
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    // 4. VALIDATE SESSION (Heartbeat / Multi-device Check)
    // ══════════════════════════════════════════════════════════════════════

   
    public async Task<(bool isValid, string message)> PostValidateSessionAsync(string uid, string sessionId)
    {
        if (string.IsNullOrEmpty(uid) || string.IsNullOrEmpty(sessionId))
        {
            Debug.LogWarning($"[ApiManager] ValidateSession skipped: uid='{uid}', sessionId='{sessionId}'");
            return (false, "UID hoặc SessionId rỗng.");
        }

        string url  = $"{GetBaseUrl()}/api/auth/validate-session";
        string body = $"{{\"uid\":\"{EscapeJson(uid)}\",\"sessionId\":\"{EscapeJson(sessionId)}\"}}";

        Debug.Log($"[ApiManager] ValidateSession POST uid={uid}, sessionId={sessionId}");

        using UnityWebRequest req = new UnityWebRequest(url, "POST");
        req.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.certificateHandler = new AcceptAllCertificates();

        var op = req.SendWebRequest();
        while (!op.isDone) await Task.Yield();

        string responseText = req.downloadHandler.text;
        Debug.Log($"[ApiManager] ValidateSession response: {responseText}");

        if (req.result != UnityWebRequest.Result.Success)
        {
            string err = ExtractErrorMessage(responseText, req.error);
            Debug.LogError($"[ApiManager] ValidateSession request failed: {err}");
            // Treat network errors as valid (don't kick on connectivity issues)
            return (true, "Network error - assuming valid.");
        }

        try
        {
            // Response format: { "isValid": bool, "message": string }
            // Use case-insensitive search to be safe
            bool isValid = responseText.IndexOf("\"isValid\":true", StringComparison.OrdinalIgnoreCase) >= 0
                        || responseText.IndexOf("\"isValid\": true", StringComparison.OrdinalIgnoreCase) >= 0;
            Debug.Log($"[ApiManager] ValidateSession isValid={isValid}");
            return (isValid, isValid ? "OK" : "Session không hợp lệ.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[ApiManager] ValidateSession parse error: {ex.Message}");
            return (true, "Parse error - assuming valid.");
        }
    }

    // ── Internal Helpers ───────────────────────────────────────────────────

    private async Task<UserProfileData> SendAuthRequestAsync(string url, string body, string idToken)
    {
        Debug.Log($"[ApiManager] POST {url}");

        using UnityWebRequest req = new UnityWebRequest(url, "POST");
        req.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.certificateHandler = new AcceptAllCertificates();

        var op = req.SendWebRequest();
        while (!op.isDone) await Task.Yield();

        if (req.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[ApiManager] POST {url} failed: {req.error}\n{req.downloadHandler.text}");
            return null;
        }

        Debug.Log($"[ApiManager] POST {url} → {req.responseCode}");
        UserProfileData profile = JsonUtility.FromJson<UserProfileData>(req.downloadHandler.text);

        GameSession.CurrentUser     = profile;
        GameSession.FirebaseIdToken = idToken;
        return profile;
    }

    private static string EscapeJson(string text)
        => string.IsNullOrEmpty(text) ? "" : text.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static string ExtractErrorMessage(string json, string defaultError)
    {
        if (string.IsNullOrEmpty(json)) return defaultError;
        try
        {
            // Simple extraction of "error": "message" without heavy dependencies
            int idx = json.IndexOf("\"error\":", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                int start = json.IndexOf("\"", idx + 8);
                if (start >= 0)
                {
                    int end = json.IndexOf("\"", start + 1);
                    if (end > start)
                        return json.Substring(start + 1, end - start - 1);
                }
            }
        }
        catch { /* fallback */ }
        return defaultError;
    }

    // ══════════════════════════════════════════════════════════════════════════
    // EDUCATIONAL QUIZ
    // ══════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// GET /api/educational/quiz/session?count=10&amp;useAi=true
    /// Trả về bộ 10 câu hỏi Quiz. Nếu API lỗi/mất mạng → trả về offline fallback.
    /// </summary>
    public async Task<QuizSessionData> GetQuizSessionAsync(string category = "", bool useAi = true)
    {
        var url = $"{GetBaseUrl()}/api/educational/quiz/session?count=10&useAi={useAi.ToString().ToLower()}";
        if (!string.IsNullOrWhiteSpace(category))
            url += $"&category={UnityWebRequest.EscapeURL(category)}";

        Debug.Log($"[ApiManager] GET {url}");

        using var req = UnityWebRequest.Get(url);
        req.certificateHandler = new AcceptAllCertificates();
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
        req.certificateHandler = new AcceptAllCertificates();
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
    private static QuizSessionData GetOfflineQuizSession()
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

    private static QuizSubmitResponse GradeOffline(QuizQuestionData[] questions, int[] selected)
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

internal class AcceptAllCertificates : CertificateHandler
{
    protected override bool ValidateCertificate(byte[] certificateData) => true;
}
