using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Handles all REST API communication with the OUTBREAK backend.
/// Attach to the "GameManagers" GameObject in the LoginScene.
/// Set ApiBaseUrl in the Inspector (e.g. https://localhost:7xxx for local dev).
/// </summary>
public class ApiManager : MonoBehaviour
{
    // ── Inspector Fields ───────────────────────────────────────────────────
    [Header("Backend Configuration")]
    [Tooltip("Base URL of the Outbreak.Api backend. No trailing slash.\nLocal:  http://localhost:5126\nDeploy: https://your-production-url")]
    [SerializeField] private string apiBaseUrl = "http://localhost:5126";

    // ── Singleton ──────────────────────────────────────────────────────────
    public static ApiManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ── Public API ─────────────────────────────────────────────────────────

    /// <summary>
    /// POST /api/auth/verify — sends the Firebase ID Token to the backend,
    /// receives back the player's UserProfileData, and stores it in GameSession.
    /// </summary>
    /// <param name="idToken">Firebase ID Token from FirebaseAuthManager.</param>
    /// <returns>Populated UserProfileData, or null on failure.</returns>
    public async Task<UserProfileData> PostAuthVerifyAsync(string idToken)
    {
        string baseUrl = (string.IsNullOrWhiteSpace(apiBaseUrl) ? "http://localhost:5126" : apiBaseUrl).Trim().TrimEnd('/');
        string url     = $"{baseUrl}/api/auth/verify";
        string body    = $"{{\"idToken\":\"{idToken}\"}}";

        Debug.Log($"[ApiManager] POST {url}");

        using UnityWebRequest req = new UnityWebRequest(url, "POST");
        req.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        // Accept self-signed certificates in development
        req.certificateHandler = new AcceptAllCertificates();

        var operation = req.SendWebRequest();

        // Await the request without blocking the main thread
        while (!operation.isDone)
            await Task.Yield();

        if (req.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[ApiManager] POST {url} failed: {req.error}\n{req.downloadHandler.text}");
            return null;
        }

        Debug.Log($"[ApiManager] POST {url} → {req.responseCode}");

        UserProfileData profile = JsonUtility.FromJson<UserProfileData>(req.downloadHandler.text);

        // ── Cache in GameSession ───────────────────────────────────────────
        GameSession.CurrentUser    = profile;
        GameSession.FirebaseIdToken = idToken;

        Debug.Log($"[ApiManager] Session established: uid={profile.uid}, username={profile.username}, isNewUser={profile.isNewUser}");
        return profile;
    }
}

// ── Helpers ────────────────────────────────────────────────────────────────

/// <summary>
/// Bypass SSL certificate validation for local development (localhost HTTPS).
/// REMOVE or restrict this in production builds.
/// </summary>
internal class AcceptAllCertificates : CertificateHandler
{
    protected override bool ValidateCertificate(byte[] certificateData) => true;
}
