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
    private const int MatchRequestTimeoutSeconds = 15;

    public async Task<SubmitMatchResponseData> PostMatchHistoryAsync(SubmitMatchRequestData payload)
    {
        if (payload == null) return null;

        string url = $"{GetBaseUrl()}/api/matches";
        byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));

        using var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
        req.uploadHandler = new UploadHandlerRaw(body);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        string text = await SendMatchRequestAsync(req);
        if (text == null) return null;

        var response = JsonUtility.FromJson<SubmitMatchResponseData>(text);
        if (response != null && response.success)
            Debug.Log($"[ApiManager] Match history submitted successfully (matchId={response.matchId}, alreadySaved={response.alreadySaved}).");
        return response;
    }

    public async Task<PlayerMatchHistoryResponse> GetMyMatchHistoryAsync(int limit = 20)
    {
        string url = $"{GetBaseUrl()}/api/matches/me?limit={Mathf.Clamp(limit, 1, 50)}";

        using var req = UnityWebRequest.Get(url);

        string text = await SendMatchRequestAsync(req);
        return text == null ? null : JsonUtility.FromJson<PlayerMatchHistoryResponse>(text);
    }

    private static async Task<string> SendMatchRequestAsync(UnityWebRequest req)
    {
        ApplyMatchAuthHeaders(req);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        req.certificateHandler = new AcceptAllCertificates();
#endif
        req.timeout = MatchRequestTimeoutSeconds;

        try
        {
            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (req.result == UnityWebRequest.Result.Success)
                return req.downloadHandler.text;

            Debug.LogWarning($"[ApiManager] {req.method} {req.url} failed ({req.responseCode}): {req.error}");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[ApiManager] {req.method} {req.url} exception: {ex.Message}");
        }

        return null;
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
