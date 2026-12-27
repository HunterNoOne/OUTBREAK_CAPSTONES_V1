using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public partial class ApiManager
{
    private const int QuizRequestTimeoutSeconds = 20;
    private QuizSessionData _preloadedQuizSession;
    private Task<QuizSessionData> _preloadQuizTask;

    public void ReleasePreloadedQuizCache()
    {
        _preloadedQuizSession = null;
        _preloadQuizTask = null;
    }

    /// <summary>
    /// Preloads Firestore quiz questions (useAi=false, 0 AI tokens) into RAM on game launch.
    /// Released automatically in OnApplicationQuit / OnDestroy.
    /// </summary>
    public Task<QuizSessionData> PreloadQuizSessionAsync(int count = 30)
    {
        if (_preloadedQuizSession?.questions != null && _preloadedQuizSession.questions.Length > 0)
            return Task.FromResult(_preloadedQuizSession);

        if (_preloadQuizTask != null && !_preloadQuizTask.IsCompleted)
            return _preloadQuizTask;

        _preloadQuizTask = FetchAndCacheQuizAsync(count);
        return _preloadQuizTask;
    }

    private async Task<QuizSessionData> FetchAndCacheQuizAsync(int count)
    {
        var session = await FetchQuizSessionCoreAsync(string.Empty, useAi: false, count: count);
        if (session?.questions != null && session.questions.Length > 0)
            _preloadedQuizSession = session;
        return session;
    }

    [Serializable]
    private class DocumentQuizRequestPayload
    {
        public string subject;
        public string documentText;
        public string pdfBase64;
        public int count;
    }

    [Serializable]
    private class DocumentQuizErrorResponse
    {
        public string error;
    }

    public async Task<(QuizSessionData session, string error)> PostGenerateQuizFromDocumentAsync(
        string subject, string documentText, string pdfBase64, int count = 12)
    {
        await EnsureFreshIdTokenAsync();
        var url = $"{GetBaseUrl()}/api/educational/quiz/from-document";
        var payload = new DocumentQuizRequestPayload
        {
            subject = string.IsNullOrWhiteSpace(subject) ? "health" : subject,
            documentText = documentText ?? string.Empty,
            pdfBase64 = pdfBase64 ?? string.Empty,
            count = Mathf.Clamp(count, 5, 20)
        };

        string json = JsonUtility.ToJson(payload);
        using var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
        req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        ApplyAuthAndCertConfig(req, 90, includeAuth: true);

        var op = req.SendWebRequest();
        while (!op.isDone) await Task.Yield();

        if (req.result == UnityWebRequest.Result.Success)
        {
            var session = JsonUtility.FromJson<QuizSessionData>(req.downloadHandler.text);
            if (session?.questions != null && session.questions.Length > 0)
                return (session, null);
            return (null, "AI returned no questions.");
        }

        Debug.LogWarning($"[ApiManager] PostGenerateQuizFromDocumentAsync failed ({req.responseCode}): {req.downloadHandler?.text}");
        if (req.responseCode == 401)
            return (null, "Sign in required to save study quizzes.");
        if (req.responseCode == 400 && !string.IsNullOrWhiteSpace(req.downloadHandler?.text))
        {
            var errObj = JsonUtility.FromJson<DocumentQuizErrorResponse>(req.downloadHandler.text);
            if (!string.IsNullOrWhiteSpace(errObj?.error))
                return (null, errObj.error);
        }
        return (null, $"Server error ({req.responseCode}): {req.error}");
    }

    public async Task<(QuizSessionData session, string error)> GetMyStudyQuizAsync(string subject, int count = 20)
    {
        await EnsureFreshIdTokenAsync();
        string safeSub = string.IsNullOrWhiteSpace(subject) ? "health" : subject;
        var url = $"{GetBaseUrl()}/api/educational/quiz/my-study?subject={UnityWebRequest.EscapeURL(safeSub)}&count={Mathf.Clamp(count, 1, 30)}";
        using var req = UnityWebRequest.Get(url);
        ApplyAuthAndCertConfig(req, QuizRequestTimeoutSeconds, includeAuth: true);

        var op = req.SendWebRequest();
        while (!op.isDone) await Task.Yield();

        if (req.result == UnityWebRequest.Result.Success)
        {
            var session = JsonUtility.FromJson<QuizSessionData>(req.downloadHandler.text);
            if (session?.questions != null && session.questions.Length > 0)
                return (session, null);
            return (null, "No saved questions in this subject yet. Upload a document first!");
        }

        return (null, req.responseCode == 401 ? "Sign in required." : $"Server error ({req.responseCode})");
    }

    public async Task<QuizSessionData> GetQuizSessionAsync(string category = "", bool useAi = true, int count = 10)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            if (_preloadedQuizSession?.questions != null && _preloadedQuizSession.questions.Length > 0)
                return _preloadedQuizSession;

            if (_preloadQuizTask != null && !_preloadQuizTask.IsCompleted)
            {
                var preloaded = await _preloadQuizTask;
                if (preloaded?.questions != null && preloaded.questions.Length > 0)
                    return preloaded;
            }
        }

        return await FetchQuizSessionCoreAsync(category, useAi, count);
    }

    private async Task<QuizSessionData> FetchQuizSessionCoreAsync(string category, bool useAi, int count)
    {
        int safeCount = Mathf.Max(1, count);
        var url = $"{GetBaseUrl()}/api/educational/quiz/session?count={safeCount}&useAi={useAi.ToString().ToLower()}";
        if (!string.IsNullOrWhiteSpace(category))
            url += $"&category={UnityWebRequest.EscapeURL(category)}";

        for (int attempt = 0; attempt < 2; attempt++)
        {
            using var req = UnityWebRequest.Get(url);
            ApplyAuthAndCertConfig(req, QuizRequestTimeoutSeconds, includeAuth: false);

            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (req.result == UnityWebRequest.Result.Success)
            {
                var session = JsonUtility.FromJson<QuizSessionData>(req.downloadHandler.text);
                if (session?.questions != null && session.questions.Length > 0)
                    return session;
                return null;
            }

            long code = req.responseCode;
            bool transient = code == 0 || code == 429 || (code >= 502 && code <= 504);
            Debug.LogWarning($"[ApiManager] Quiz API failed ({code}) attempt {attempt + 1}/2: {req.error}");
            if (!transient || attempt == 1) break;
            await DelayUnscaledAsync(2000);
        }

        return null;
    }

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

        for (int attempt = 0; attempt < 2; attempt++)
        {
            using var req = new UnityWebRequest(url, "POST");
            req.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            ApplyAuthAndCertConfig(req, QuizRequestTimeoutSeconds, includeAuth: HasValidServerSession);

            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (req.result == UnityWebRequest.Result.Success)
            {
                var result = JsonUtility.FromJson<QuizSubmitResponse>(req.downloadHandler.text);
                if (result != null) return result;
                return null;
            }

            long code = req.responseCode;
            bool transient = code == 0 || code == 429 || (code >= 502 && code <= 504);
            Debug.LogWarning($"[ApiManager] Quiz submit API failed ({code}) attempt {attempt + 1}/2: {req.error}");
            if (!transient || attempt == 1) break;
            await DelayUnscaledAsync(2000);
        }

        return null;
    }

    public async Task<UserQuizStatsData> GetUserQuizStatsAsync()
    {
        if (!HasValidServerSession)
            return null;

        string url = $"{GetBaseUrl()}/api/educational/stats";
        using var req = UnityWebRequest.Get(url);
        ApplyAuthAndCertConfig(req, 10, includeAuth: true);

        try
        {
            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (req.result == UnityWebRequest.Result.Success)
                return JsonUtility.FromJson<UserQuizStatsData>(req.downloadHandler.text);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[ApiManager] GetUserQuizStatsAsync exception: {ex.Message}");
        }

        return null;
    }

    public async Task<QuizSessionData> GetReviewQuizSessionAsync(int count = 10)
    {
        if (!HasValidServerSession)
            return new QuizSessionData { sessionId = string.Empty, questions = Array.Empty<QuizQuestionData>(), aiGenerated = false };

        int safeCount = Mathf.Clamp(count, 1, 20);
        string url = $"{GetBaseUrl()}/api/educational/quiz/review?count={safeCount}";
        using var req = UnityWebRequest.Get(url);
        ApplyAuthAndCertConfig(req, 10, includeAuth: true);

        try
        {
            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (req.result == UnityWebRequest.Result.Success)
            {
                var session = JsonUtility.FromJson<QuizSessionData>(req.downloadHandler.text);
                if (session != null)
                {
                    session.questions ??= Array.Empty<QuizQuestionData>();
                    return session;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[ApiManager] GetReviewQuizSessionAsync exception: {ex.Message}");
        }

        return new QuizSessionData { sessionId = string.Empty, questions = Array.Empty<QuizQuestionData>(), aiGenerated = false };
    }
}

#if UNITY_EDITOR || DEVELOPMENT_BUILD
internal class AcceptAllCertificates : CertificateHandler
{
    protected override bool ValidateCertificate(byte[] certificateData) => true;
}
#endif
