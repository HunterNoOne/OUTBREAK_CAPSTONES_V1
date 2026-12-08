using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public partial class ApiManager
{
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

        return GradeOffline(questions, selectedIndexes);
    }

    public async Task<UserQuizStatsData> GetUserQuizStatsAsync()
    {
        string uid = GameSession.CurrentUser != null ? GameSession.CurrentUser.uid : string.Empty;
        if (string.IsNullOrWhiteSpace(uid))
            return null;

        string url = $"{GetBaseUrl()}/api/educational/stats?uid={UnityWebRequest.EscapeURL(uid)}";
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
        string uid = GameSession.CurrentUser != null ? GameSession.CurrentUser.uid : string.Empty;
        if (string.IsNullOrWhiteSpace(uid))
            return new QuizSessionData { sessionId = string.Empty, questions = Array.Empty<QuizQuestionData>(), aiGenerated = false };

        int safeCount = Mathf.Clamp(count, 1, 20);
        string url = $"{GetBaseUrl()}/api/educational/quiz/review?uid={UnityWebRequest.EscapeURL(uid)}&count={safeCount}";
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

    public static QuizSessionData GetOfflineQuizSession()
    {
        return new QuizSessionData
        {
            sessionId   = "offline_" + System.DateTime.UtcNow.Ticks,
            aiGenerated = false,
            questions   = new[]
            {
                Q("off_001",
                  "Which action most effectively prevents respiratory virus transmission?",
                  new[]{"A. Wearing a mask properly","B. Exercising more","C. Drinking iced water","D. Staying in crowded places"},
                  0, "Wearing a mask properly blocks infectious respiratory droplets.", "prevention"),
                Q("off_002",
                  "What is Contact Tracing?",
                  new[]{"A. Finding infected patients","B. Tracking people exposed to an infected case","C. Building field hospitals","D. Distributing vaccines"},
                  1, "Contact tracing identifies and quarantines at-risk contacts early.", "contact_tracing"),
                Q("off_003",
                  "How long should you wash your hands to effectively remove viruses?",
                  new[]{"A. 5 seconds","B. 10 seconds","C. 20 seconds","D. 60 seconds"},
                  2, "Washing hands for at least 20 seconds removes most pathogens.", "prevention"),
                Q("off_004",
                  "How do vaccines protect the body?",
                  new[]{"A. Killing viruses directly","B. Training the immune system","C. Blocking viral entry","D. Boosting vitamins"},
                  1, "Vaccines stimulate the immune system to produce antibodies.", "vaccination"),
                Q("off_005",
                  "What does the R0 value mean in epidemiology?",
                  new[]{"A. Mortality rate","B. Average number of people infected by 1 case","C. Recovery time","D. Viral load"},
                  1, "R0 > 1 means the outbreak is expanding.", "epidemiology"),
                Q("off_006",
                  "What is the difference between Quarantine and Isolation?",
                  new[]{"A. No difference","B. Quarantine is for exposed contacts; isolation is for confirmed cases","C. The opposite of B","D. Quarantine is shorter"},
                  1, "Quarantine: at-risk exposure. Isolation: confirmed infection.", "quarantine"),
                Q("off_007",
                  "When is herd immunity achieved?",
                  new[]{"A. 10% of population vaccinated","B. Entire population infected","C. 60–90% of population immune","D. No patients remaining"},
                  2, "Herd immunity helps protect unvaccinated individuals as well.", "vaccination"),
                Q("off_008",
                  "Which phase is most critical for limiting an outbreak's scale?",
                  new[]{"A. Recovery","B. Mitigation","C. Early detection & containment","D. Reconstruction"},
                  2, "Early detection and rapid containment are most effective.", "epidemic_response"),
                Q("off_009",
                  "Which of the following can a virus NOT do?",
                  new[]{"A. Spread person-to-person","B. Reproduce on its own outside a host","C. Cause genetic mutations","D. Trigger inflammation"},
                  1, "Viruses require living host cells to replicate.", "epidemiology"),
                Q("off_010",
                  "Roughly how much can early medical intervention reduce mortality?",
                  new[]{"A. 5%","B. 10%","C. 25%","D. 50%"},
                  3, "Rapid medical response can reduce mortality by up to 50%.", "epidemic_response"),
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

#if UNITY_EDITOR || DEVELOPMENT_BUILD
internal class AcceptAllCertificates : CertificateHandler
{
    protected override bool ValidateCertificate(byte[] certificateData) => true;
}
#endif
