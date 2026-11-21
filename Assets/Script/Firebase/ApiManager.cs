using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;


public partial class ApiManager : MonoBehaviour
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

    public string GetBaseUrl()
        => (string.IsNullOrWhiteSpace(apiBaseUrl) ? "http://localhost:5126" : apiBaseUrl).Trim().TrimEnd('/');

    /// <summary>
    /// Sends a lightweight GET ping to wake up the Render.com container if sleeping.
    /// </summary>
    public async Task<bool> WarmUpBackendAsync()
    {
        string url = GetBaseUrl();
        try
        {
            Debug.Log($"[ApiManager] Warming up backend at {url}...");
            using UnityWebRequest req = UnityWebRequest.Get(url);
            req.timeout = 25;
            req.certificateHandler = new AcceptAllCertificates();
            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            bool ready = req.result == UnityWebRequest.Result.Success || req.responseCode > 0;
            Debug.Log($"[ApiManager] Backend warmup finished. Ready={ready}, Code={req.responseCode}");
            return ready;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[ApiManager] Backend warmup exception: {ex.Message}");
            return false;
        }
    }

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
            LoginResponseData loginData = JsonUtility.FromJson<LoginResponseData>(responseText);
            if (loginData == null || loginData.profile == null)
            {
                UserProfileData directProfile = JsonUtility.FromJson<UserProfileData>(responseText);
                if (directProfile != null && !string.IsNullOrEmpty(directProfile.uid))
                {
                    GameSession.CurrentUser = directProfile;
                    return (true, "Đăng nhập thành công!", directProfile);
                }
                return (false, "Phản hồi dữ liệu từ máy chủ không hợp lệ.", null);
            }

            UserProfileData profile = loginData.profile;
            GameSession.CurrentUser = profile;
            GameSession.FirebaseIdToken = loginData.idToken;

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

    // ── Shop Endpoints ─────────────────────────────────────────────────────

    public async Task<PurchaseMapResponseData> PurchaseMapAsync(int mapId)
    {
        string url = $"{apiBaseUrl}/api/shop/purchase-map";
        string idToken = GameSession.FirebaseIdToken;
        if (string.IsNullOrEmpty(idToken))
        {
            return new PurchaseMapResponseData { success = false, error = "Chưa đăng nhập hoặc thiếu token xác thực." };
        }

        string body = JsonUtility.ToJson(new PurchaseMapRequestData { mapId = mapId });
        using UnityWebRequest req = new UnityWebRequest(url, "POST");
        req.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("Authorization", $"Bearer {idToken}");
        if (GameSession.CurrentUser != null)
        {
            if (!string.IsNullOrEmpty(GameSession.CurrentUser.uid))
                req.SetRequestHeader("X-User-Uid", GameSession.CurrentUser.uid);
            if (!string.IsNullOrEmpty(GameSession.CurrentUser.sessionId))
                req.SetRequestHeader("X-Session-Id", GameSession.CurrentUser.sessionId);
        }
        req.certificateHandler = new AcceptAllCertificates();

        var op = req.SendWebRequest();
        while (!op.isDone) await Task.Yield();

        string responseText = req.downloadHandler?.text ?? "";
        if (req.result != UnityWebRequest.Result.Success)
        {
            string errMsg = ExtractErrorMessage(responseText, req.error);
            Debug.LogWarning($"[ApiManager] PurchaseMapAsync({mapId}) failed: {errMsg}");
            return new PurchaseMapResponseData { success = false, error = errMsg };
        }

        var data = JsonUtility.FromJson<PurchaseMapResponseData>(responseText);
        if (data != null && data.success && GameSession.CurrentUser != null)
        {
            GameSession.CurrentUser.coins = data.coins;
            if (data.unlockedMaps != null)
                GameSession.CurrentUser.unlockedMaps = data.unlockedMaps;
        }
        return data;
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