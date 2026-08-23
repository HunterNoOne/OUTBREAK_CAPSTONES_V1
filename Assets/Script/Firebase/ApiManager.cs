using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Handles all REST API communication with the OUTBREAK backend.
/// Attach to the "GameManagers" GameObject in the LoginScene.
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

    private string GetBaseUrl()
        => (string.IsNullOrWhiteSpace(apiBaseUrl) ? "http://localhost:5126" : apiBaseUrl).Trim().TrimEnd('/');

    // ══════════════════════════════════════════════════════════════════════
    // 0. DIRECT EMAIL/PASSWORD LOGIN
    // ══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// POST /api/auth/login — authenticates with Email + Password directly via backend.
    /// </summary>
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

    /// <summary>
    /// POST /api/auth/verify — verifies Firebase ID Token with backend.
    /// </summary>
    public async Task<UserProfileData> PostAuthVerifyAsync(string idToken)
    {
        string url  = $"{GetBaseUrl()}/api/auth/verify";
        string body = $"{{\"idToken\":\"{EscapeJson(idToken)}\"}}";

        return await SendAuthRequestAsync(url, body, idToken);
    }

    // ══════════════════════════════════════════════════════════════════════
    // 2. GOOGLE LOGIN
    // ══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// POST /api/auth/google — verifies Google ID Token and handles account linking.
    /// </summary>
    public async Task<UserProfileData> PostGoogleAuthAsync(string idToken)
    {
        string url  = $"{GetBaseUrl()}/api/auth/google";
        string body = $"{{\"idToken\":\"{EscapeJson(idToken)}\"}}";

        return await SendAuthRequestAsync(url, body, idToken);
    }

    // ══════════════════════════════════════════════════════════════════════
    // 3. EMAIL OTP REGISTRATION
    // ══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Step 1: POST /api/auth/register-send-otp
    /// Checks for duplicate email and triggers an OTP code to be sent.
    /// </summary>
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
}

// ── Helpers ────────────────────────────────────────────────────────────────

internal class AcceptAllCertificates : CertificateHandler
{
    protected override bool ValidateCertificate(byte[] certificateData) => true;
}
