using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class SubmitMatchPlayerData
{
    public string uid;
    public string username;
    public string startingRole;
    public string finalRole;
    public string outcome;
    public int tasksCompleted;
    public int rescues;
    public int downsInflicted;
    public int conversionsInflicted;
    public int quizCorrectCount;
    public int quizWrongCount;
}

[Serializable]
public class SubmitMatchRequestData
{
    public string matchId;
    public string mapId;
    public string mapName;
    public string mode;
    public string winningFaction;
    public string endReason;
    public int durationSeconds;
    public int startingSurvivorCount;
    public int survivorsConvertedCount;
    public int survivorsEscapedCount;
    public string startedAtUtc;
    public string endedAtUtc;
    public SubmitMatchPlayerData[] players;
}

[Serializable]
public class SubmitMatchResponseData
{
    public bool success;
    public bool alreadySaved;
    public string matchId;
    public int updatedPlayersCount;
    public string message;
}

[Serializable]
public class PlayerMatchHistoryItem
{
    public string matchId;
    public string mapId;
    public string mapName;
    public string winningFaction;
    public string endReason;
    public int durationSeconds;
    public string role;
    public string finalRole;
    public string outcome;
    public bool isWin;
    public int coinsAwarded;
    public string endedAtUtc;
    public int quizCorrectCount;
    public int quizWrongCount;
}

[Serializable]
public class PlayerMatchHistoryResponse
{
    public int currentCoins;
    public int totalMatches;
    public int totalWins;
    public PlayerMatchHistoryItem[] matches;
}

public partial class ApiManager
{
    private const int MatchRequestTimeoutSeconds = 45;
    private static readonly int[] MatchRetryDelaysMs = { 2500, 5000 };

    public async Task<SubmitMatchResponseData> PostMatchHistoryAsync(SubmitMatchRequestData payload)
    {
        if (payload == null) return null;

        byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
        string text = await SendMatchRequestAsync($"{GetBaseUrl()}/api/matches", UnityWebRequest.kHttpVerbPOST, body);
        if (text == null) return null;

        var response = JsonUtility.FromJson<SubmitMatchResponseData>(text);
        if (response != null && response.success)
            Debug.Log($"[ApiManager] Match history submitted successfully (matchId={response.matchId}, alreadySaved={response.alreadySaved}).");
        return response;
    }

    public async Task<PlayerMatchHistoryResponse> GetMyMatchHistoryAsync(int limit = 20)
    {
        string url = $"{GetBaseUrl()}/api/matches/me?limit={Mathf.Clamp(limit, 1, 50)}";

        string text = await SendMatchRequestAsync(url, UnityWebRequest.kHttpVerbGET, null);
        return text == null ? null : JsonUtility.FromJson<PlayerMatchHistoryResponse>(text);
    }

    private async Task<string> SendMatchRequestAsync(string url, string method, byte[] body)
    {
        if (_activeWarmUpTask != null && !_activeWarmUpTask.IsCompleted)
            await _activeWarmUpTask;

        for (int attempt = 0; ; attempt++)
        {
            using var req = new UnityWebRequest(url, method) { downloadHandler = new DownloadHandlerBuffer() };
            if (body != null)
            {
                req.uploadHandler = new UploadHandlerRaw(body);
                req.SetRequestHeader("Content-Type", "application/json");
            }
            ApplyMatchAuthHeaders(req);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            req.certificateHandler = new AcceptAllCertificates();
#endif
            req.timeout = MatchRequestTimeoutSeconds;

            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (req.result == UnityWebRequest.Result.Success)
                return req.downloadHandler.text;

            long code = req.responseCode;
            Debug.LogWarning($"[ApiManager] {method} {url} failed ({code}): {req.error}\n{req.downloadHandler.text}");

            bool transient = code == 0 || code == 429 || code >= 502 && code <= 504;
            if (!transient || attempt >= MatchRetryDelaysMs.Length)
                return null;

            await DelayUnscaledAsync(MatchRetryDelaysMs[attempt]);
        }
    }

    private static void ApplyMatchAuthHeaders(UnityWebRequest req)
    {
        UserProfileData user = GameSession.CurrentUser;
        if (user != null)
        {
            if (!string.IsNullOrEmpty(user.uid))
                req.SetRequestHeader("X-User-Uid", user.uid);
            if (!string.IsNullOrEmpty(user.sessionId))
                req.SetRequestHeader("X-Session-Id", user.sessionId);
        }

        if (!string.IsNullOrEmpty(GameSession.FirebaseIdToken))
            req.SetRequestHeader("Authorization", $"Bearer {GameSession.FirebaseIdToken}");
    }
}
