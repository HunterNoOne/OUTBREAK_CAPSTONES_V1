using System;
using System.Text;
using System.Threading.Tasks;
using OUTBREAK.Core;
using UnityEngine;
using UnityEngine.Networking;

public partial class ApiManager : MonoBehaviour
{
    private const int AuthRequestTimeoutSeconds = 45;
    private const int WarmUpRequestTimeoutSeconds = 55;
    private const int MaxTransientRetries = 2;
    private const double ReadyCacheTtlSeconds = 300.0; // 5 minutes before Render free tier sleeps (15 min)
    private const double CloudflareCooldownSeconds = 20.0;

    public static event Action<string> OnBackendStatusHint;

    private static readonly string[] ErrorJsonKeys = { "error", "message", "detail", "title" };

    private Task<bool> _activeWarmUpTask;
    private string _warmedBaseUrl;
    private DateTime _lastBackendReadyUtc = DateTime.MinValue;
    private DateTime _cloudflareCooldownUntilUtc = DateTime.MinValue;

    [Serializable] private class LoginRequestData { public string email; public string password; }
    [Serializable] private class IdTokenRequestData { public string idToken; }
    [Serializable] private class RegisterSendOtpRequestData { public string email; public string username; }
    [Serializable] private class RegisterConfirmRequestData { public string email; public string username; public string password; public string otp; }
    [Serializable] private class ForgotPasswordSendOtpRequestData { public string email; }
    [Serializable] private class ForgotPasswordConfirmRequestData { public string email; public string otp; public string newPassword; }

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

    public long LastAuthStatusCode { get; private set; }
    public bool IsBackendWarmingUp => _activeWarmUpTask != null && !_activeWarmUpTask.IsCompleted;

    public string GetBaseUrl() => BackendConfig.ActiveBaseUrl;

    public static bool HasValidServerSession =>
        GameSession.CurrentUser != null &&
        !string.IsNullOrEmpty(GameSession.CurrentUser.uid) &&
        (!string.IsNullOrEmpty(GameSession.CurrentUser.sessionId) || !string.IsNullOrEmpty(GameSession.FirebaseIdToken));

    public static void ApplyAuthAndCertConfig(UnityWebRequest req, int timeoutSeconds = 30, bool includeAuth = true)
    {
        if (req == null) return;
        req.timeout = timeoutSeconds;
        req.SetRequestHeader("Accept", "application/json");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        req.certificateHandler = new AcceptAllCertificates();
#endif
        if (!includeAuth) return;
        var user = GameSession.CurrentUser;
        if (!string.IsNullOrEmpty(user?.uid)) req.SetRequestHeader("X-User-Uid", user.uid);
        if (!string.IsNullOrEmpty(user?.sessionId)) req.SetRequestHeader("X-Session-Id", user.sessionId);
        if (!string.IsNullOrEmpty(GameSession.FirebaseIdToken))
            req.SetRequestHeader("Authorization", $"Bearer {GameSession.FirebaseIdToken}");
    }

    public async Task<string> EnsureFreshIdTokenAsync(bool forceRefresh = false)
    {
        bool stale = string.IsNullOrEmpty(GameSession.FirebaseIdToken) ||
                     (DateTime.UtcNow - GameSession.TokenUpdatedAtUtc).TotalMinutes >= 50.0;
        var fbUser = FirebaseAuthManager.Instance?.CurrentUser;
        if ((!forceRefresh && !stale) || fbUser == null || fbUser.UserId != GameSession.CurrentUser?.uid)
            return GameSession.FirebaseIdToken;

        try
        {
            string fresh = await fbUser.TokenAsync(forceRefresh);
            if (!string.IsNullOrEmpty(fresh)) GameSession.FirebaseIdToken = fresh;
        }
        catch (Exception ex) { Debug.LogWarning($"[ApiManager] Token refresh failed: {ex.Message}"); }
        return GameSession.FirebaseIdToken;
    }

    [Serializable] private class UpdateProfileRequestData { public string username; }

    public async Task<(bool success, string error, string username)> PutUpdateUsernameAsync(string username)
    {
        if (!HasValidServerSession) return (false, "Not logged in to server.", null);
        await EnsureFreshIdTokenAsync();

        string url = $"{GetBaseUrl()}/api/auth/profile";
        byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new UpdateProfileRequestData { username = username ?? "" }));
        using var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPUT)
        {
            uploadHandler = new UploadHandlerRaw(body),
            downloadHandler = new DownloadHandlerBuffer()
        };
        req.SetRequestHeader("Content-Type", "application/json");
        ApplyAuthAndCertConfig(req, 20, includeAuth: true);

        var op = req.SendWebRequest();
        while (!op.isDone) await Task.Yield();

        string text = req.downloadHandler?.text ?? "";
        if (req.result == UnityWebRequest.Result.Success)
        {
            string saved = TryExtractJsonStringProperty(text, "username", out string u) && !string.IsNullOrWhiteSpace(u) ? u : username;
            if (GameSession.CurrentUser != null) GameSession.CurrentUser.username = saved;
            return (true, null, saved);
        }

        return (false, ExtractErrorMessage(text, FormatCleanHttpError(req.responseCode, req.error)), null);
    }

    public async Task<UserProfileData> GetMyProfileAsync()
    {
        if (!HasValidServerSession) return null;
        if (_activeWarmUpTask != null && !_activeWarmUpTask.IsCompleted) await _activeWarmUpTask;

        string url = $"{GetBaseUrl()}/api/auth/me";
        for (int attempt = 0; attempt < 2; attempt++)
        {
            await EnsureFreshIdTokenAsync(forceRefresh: attempt > 0);
            using var req = UnityWebRequest.Get(url);
            ApplyAuthAndCertConfig(req, 20, includeAuth: true);
            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (req.result == UnityWebRequest.Result.Success)
            {
                var profile = JsonUtility.FromJson<UserProfileData>(req.downloadHandler.text);
                if (profile == null || string.IsNullOrEmpty(profile.uid)) return null;
                if (string.IsNullOrEmpty(profile.sessionId) && GameSession.CurrentUser != null)
                    profile.sessionId = GameSession.CurrentUser.sessionId;
                return GameSession.CurrentUser = profile;
            }
            if (req.responseCode != 401) return null;
        }
        return null;
    }

    public bool IsBackendRecentlyReady()
    {
        string baseUrl = GetBaseUrl();
        if (IsLocalUrl(baseUrl))
            return true;

        return string.Equals(_warmedBaseUrl, baseUrl, StringComparison.OrdinalIgnoreCase) &&
               (DateTime.UtcNow - _lastBackendReadyUtc).TotalSeconds < ReadyCacheTtlSeconds;
    }

    /// <summary>
    /// Single-flight backend warm-up: concurrent callers share the exact same wake-up request
    /// instead of firing parallel bursts that trigger Render/Cloudflare 429 Too Many Requests.
    /// </summary>
    public Task<bool> WarmUpBackendAsync()
    {
        string baseUrl = GetBaseUrl();
        if (IsBackendRecentlyReady())
            return Task.FromResult(true);

        if (DateTime.UtcNow < _cloudflareCooldownUntilUtc)
        {
            double waitSec = Math.Ceiling((_cloudflareCooldownUntilUtc - DateTime.UtcNow).TotalSeconds);
            Debug.LogWarning($"[ApiManager] Skipping warm-up during Cloudflare 429 cooldown ({waitSec}s remaining).");
            return Task.FromResult(false);
        }

        if (_activeWarmUpTask != null && !_activeWarmUpTask.IsCompleted)
            return _activeWarmUpTask;

        _activeWarmUpTask = ExecuteWarmUpCoreAsync(baseUrl);
        return _activeWarmUpTask;
    }

    private async Task<bool> ExecuteWarmUpCoreAsync(string baseUrl)
    {
        // Probe lightweight /api/health first; fall back to /swagger/v1/swagger.json if older deploy lacks /api/health
        string healthUrl = $"{baseUrl}/api/health";
        int[] retryDelaysMs = { 4000, 8000 };

        for (int attempt = 0; attempt <= retryDelaysMs.Length; attempt++)
        {
            try
            {
                if (attempt == 0)
                {
                    Debug.Log($"[ApiManager] Warming up backend at {healthUrl}...");
                    OnBackendStatusHint?.Invoke("Waking up game server (first launch may take ~30-45s)...");
                }
                else
                {
                    Debug.Log($"[ApiManager] Warm-up retry {attempt}/{retryDelaysMs.Length} at {healthUrl}...");
                    OnBackendStatusHint?.Invoke($"Server is still starting up... retrying ({attempt}/{retryDelaysMs.Length})");
                }

                using UnityWebRequest req = UnityWebRequest.Get(healthUrl);
                req.timeout = WarmUpRequestTimeoutSeconds;
                req.SetRequestHeader("Accept", "application/json");
                req.SetRequestHeader("Cache-Control", "no-cache");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                req.certificateHandler = new AcceptAllCertificates();
#endif
                var op = req.SendWebRequest();
                while (!op.isDone) await Task.Yield();

                long code = req.responseCode;
                string body = req.downloadHandler?.text ?? "";

                if (IsCloudflareChallengeHtml(body, code))
                {
                    _cloudflareCooldownUntilUtc = DateTime.UtcNow.AddSeconds(CloudflareCooldownSeconds);
                    Debug.LogWarning($"[ApiManager] Cloudflare challenge/rate-limit ({code}) during warm-up. Entering {CloudflareCooldownSeconds}s cooldown without spamming retries.");
                    OnBackendStatusHint?.Invoke("Server protection throttled requests (429). Please wait ~20s before retrying.");
                    return false;
                }

                // 200 OK (/api/health exists) or 404 JSON/empty from Kestrel (older deploy without /api/health is still awake!)
                if (code == 200 || code == 204 || code == 404)
                {
                    MarkBackendReady(baseUrl);
                    Debug.Log($"[ApiManager] Backend is awake and ready (HTTP {code}).");
                    return true;
                }

                bool transient = code == 0 || code == 429 || code == 502 || code == 503 || code == 504;
                if (!transient || attempt >= retryDelaysMs.Length)
                {
                    Debug.LogWarning($"[ApiManager] Backend warm-up ended unready (Code={code}, Error={req.error}).");
                    return false;
                }

                int delayMs = ParseRetryAfterMs(req.GetResponseHeader("Retry-After"), retryDelaysMs[attempt]);
                await DelayUnscaledAsync(delayMs);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ApiManager] Backend warm-up exception: {ex.Message}");
                return false;
            }
        }

        return false;
    }

    private void MarkBackendReady(string baseUrl)
    {
        _warmedBaseUrl = baseUrl;
        _lastBackendReadyUtc = DateTime.UtcNow;
    }

    private static bool IsLocalUrl(string url)
    {
        if (string.IsNullOrEmpty(url)) return false;
        return url.IndexOf("localhost", StringComparison.OrdinalIgnoreCase) >= 0 ||
               url.IndexOf("127.0.0.1", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public async Task<(bool success, string message, UserProfileData profile)> PostLoginAsync(string email, string password)
    {
        string url = $"{GetBaseUrl()}/api/auth/login";
        string body = JsonUtility.ToJson(new LoginRequestData { email = email ?? "", password = password ?? "" });

        var (ok, code, responseText, err) = await SendJsonPostAsync(url, body);
        LastAuthStatusCode = code;
        if (!ok)
        {
            Debug.LogError($"[ApiManager] Login failed ({code}): {err}");
            return (false, err, null);
        }

        try
        {
            LoginResponseData loginData = JsonUtility.FromJson<LoginResponseData>(responseText);
            UserProfileData profile = loginData?.ResolvedProfile;
            if (profile == null || string.IsNullOrEmpty(profile.uid))
            {
                UserProfileData directProfile = JsonUtility.FromJson<UserProfileData>(responseText);
                if (directProfile != null && !string.IsNullOrEmpty(directProfile.uid))
                {
                    if (directProfile.isBanned)
                    {
                        Debug.LogWarning($"[ApiManager] Login blocked: uid={directProfile.uid} is banned.");
                        return (false, "Tài khoản này đã bị khóa.", null);
                    }
                    GameSession.CurrentUser = directProfile;
                    return (true, "Login successful!", directProfile);
                }
                return (false, "Invalid data response from server.", null);
            }

            if (profile.isBanned)
            {
                Debug.LogWarning($"[ApiManager] Login blocked: uid={profile.uid} is banned.");
                return (false, "Tài khoản này đã bị khóa.", null);
            }
            GameSession.CurrentUser = profile;
            GameSession.FirebaseIdToken = loginData.idToken;

            Debug.Log($"[ApiManager] Login success: uid={profile.uid}, username={profile.username}");
            return (true, "Login successful!", profile);
        }
        catch (Exception ex)
        {
            return (false, $"Failed to parse profile: {ex.Message}", null);
        }
    }

    public async Task<UserProfileData> PostAuthVerifyAsync(string idToken)
    {
        var (success, _, profile) = await PostAuthVerifyWithDetailsAsync(idToken);
        return success ? profile : null;
    }

    public async Task<(bool success, string message, UserProfileData profile)> PostAuthVerifyWithDetailsAsync(string idToken)
    {
        string url = $"{GetBaseUrl()}/api/auth/verify";
        string body = JsonUtility.ToJson(new IdTokenRequestData { idToken = idToken ?? "" });
        return await SendAuthRequestWithDetailsAsync(url, body, idToken);
    }

    public async Task<UserProfileData> PostGoogleAuthAsync(string idToken)
    {
        var (success, _, profile) = await PostGoogleAuthWithDetailsAsync(idToken);
        return success ? profile : null;
    }

    public async Task<(bool success, string message, UserProfileData profile)> PostGoogleAuthWithDetailsAsync(string idToken)
    {
        string url = $"{GetBaseUrl()}/api/auth/google";
        string body = JsonUtility.ToJson(new IdTokenRequestData { idToken = idToken ?? "" });
        return await SendAuthRequestWithDetailsAsync(url, body, idToken);
    }

    public async Task<(bool success, string message)> PostSendRegisterOtpAsync(string email, string username)
    {
        string url = $"{GetBaseUrl()}/api/auth/register/send-otp";
        string body = JsonUtility.ToJson(new RegisterSendOtpRequestData { email = email ?? "", username = username ?? "" });

        var (ok, _, responseText, err) = await SendJsonPostAsync(url, body);
        if (!ok)
        {
            Debug.LogError($"[ApiManager] SendRegisterOtp failed: {err}");
            return (false, err);
        }

        string message = ExtractErrorMessage(responseText, "An OTP verification code has been sent to your email.");
        Debug.Log($"[ApiManager] SendRegisterOtp success: {responseText}");
        return (true, message);
    }

    public async Task<(bool success, string message, UserProfileData profile)> PostConfirmRegisterAsync(
        string email, string username, string password, string otp)
    {
        string url = $"{GetBaseUrl()}/api/auth/register/confirm";
        string body = JsonUtility.ToJson(new RegisterConfirmRequestData
        {
            email = email ?? "",
            username = username ?? "",
            password = password ?? "",
            otp = otp ?? ""
        });

        var (ok, _, responseText, err) = await SendJsonPostAsync(url, body);
        if (!ok)
        {
            Debug.LogError($"[ApiManager] ConfirmRegister failed: {err}");
            return (false, err, null);
        }

        try
        {
            LoginResponseData loginData = JsonUtility.FromJson<LoginResponseData>(responseText);
            UserProfileData profile = loginData?.ResolvedProfile;
            if (profile == null || string.IsNullOrEmpty(profile.uid))
                profile = JsonUtility.FromJson<UserProfileData>(responseText);

            if (profile == null || string.IsNullOrEmpty(profile.uid))
                return (false, "Invalid user data response from server.", null);

            GameSession.CurrentUser = profile;
            if (!string.IsNullOrEmpty(loginData?.idToken))
                GameSession.FirebaseIdToken = loginData.idToken;

            Debug.Log($"[ApiManager] ConfirmRegister success: uid={profile.uid}, username={profile.username}");
            return (true, "Account registered successfully!", profile);
        }
        catch (Exception ex)
        {
            return (false, $"Failed to parse user data: {ex.Message}", null);
        }
    }

    public async Task<(bool success, string message)> PostSendForgotPasswordOtpAsync(string email)
    {
        string url = $"{GetBaseUrl()}/api/auth/forgot-password/send-otp";
        string body = JsonUtility.ToJson(new ForgotPasswordSendOtpRequestData { email = email ?? "" });

        var (ok, _, responseText, err) = await SendJsonPostAsync(url, body);
        if (!ok)
        {
            Debug.LogError($"[ApiManager] SendForgotPasswordOtp failed: {err}");
            return (false, err);
        }

        string message = ExtractErrorMessage(responseText, "An OTP verification code has been sent to your email.");
        Debug.Log($"[ApiManager] SendForgotPasswordOtp success: {responseText}");
        return (true, message);
    }

    public async Task<(bool success, string message)> PostConfirmForgotPasswordAsync(string email, string otp, string newPassword)
    {
        string url = $"{GetBaseUrl()}/api/auth/forgot-password/confirm";
        string body = JsonUtility.ToJson(new ForgotPasswordConfirmRequestData
        {
            email = email ?? "",
            otp = otp ?? "",
            newPassword = newPassword ?? ""
        });

        var (ok, _, responseText, err) = await SendJsonPostAsync(url, body);
        if (!ok)
        {
            Debug.LogError($"[ApiManager] ConfirmForgotPassword failed: {err}");
            return (false, err);
        }

        string message = ExtractErrorMessage(responseText, "Password has been reset successfully.");
        Debug.Log($"[ApiManager] ConfirmForgotPassword success: {responseText}");
        return (true, message);
    }

    public Task<(bool success, string message)> PostRegisterSendOtpAsync(string email, string username) =>
        PostSendRegisterOtpAsync(email, username);

    public Task<(bool success, string message, UserProfileData profile)> PostRegisterConfirmAsync(
        string email, string password, string username, string otp) =>
        PostConfirmRegisterAsync(email, username, password, otp);

    public async Task<PurchaseMapResponseData> PurchaseMapAsync(int mapId)
    {
        if (!HasValidServerSession)
            return new PurchaseMapResponseData { success = false, error = "Not logged in to server." };

        string idToken = await EnsureFreshIdTokenAsync();
        string url = $"{GetBaseUrl()}/api/shop/purchase-map";
        string body = JsonUtility.ToJson(new PurchaseMapRequestData { mapId = mapId });

        var (ok, _, responseText, err) = await SendJsonPostAsync(url, body, bearerToken: idToken, includeSessionHeaders: true);
        if (!ok)
        {
            Debug.LogWarning($"[ApiManager] PurchaseMapAsync({mapId}) failed: {err}");
            return new PurchaseMapResponseData { success = false, error = err };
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

    private async Task<(bool success, string message, UserProfileData profile)> SendAuthRequestWithDetailsAsync(string url, string body, string idToken)
    {
        var (ok, code, responseText, err) = await SendJsonPostAsync(url, body);
        LastAuthStatusCode = code;
        if (!ok)
        {
            string logDetail = IsHtmlPayload(responseText)
                ? "[HTML challenge/gateway page omitted]"
                : responseText;
            Debug.LogError($"[ApiManager] POST {url} failed ({code}): {err}\n{logDetail}");
            return (false, err, null);
        }

        Debug.Log($"[ApiManager] POST {url} -> {code}");
        try
        {
            UserProfileData profile = JsonUtility.FromJson<UserProfileData>(responseText);
            if (profile == null || string.IsNullOrEmpty(profile.uid))
                return (false, "Invalid user profile returned by server.", null);

            if (profile.isBanned)
            {
                Debug.LogWarning($"[ApiManager] Auth blocked: uid={profile.uid} is banned.");
                return (false, "Tài khoản này đã bị khóa.", null);
            }

            GameSession.CurrentUser = profile;
            GameSession.FirebaseIdToken = idToken;
            return (true, "OK", profile);
        }
        catch (Exception ex)
        {
            return (false, $"Failed to parse server profile: {ex.Message}", null);
        }
    }

    private async Task<(bool ok, long code, string body, string error)> SendJsonPostAsync(
        string url, string jsonBody, string bearerToken = null, bool includeSessionHeaders = false)
    {
        // If a cold-start warm-up is already in flight, wait for it instead of sending a parallel POST burst
        if (_activeWarmUpTask != null && !_activeWarmUpTask.IsCompleted)
        {
            Debug.Log($"[ApiManager] Waiting for in-flight backend warm-up before POST {url}...");
            OnBackendStatusHint?.Invoke("Waiting for server to finish waking up...");
            await _activeWarmUpTask;
        }

        if (DateTime.UtcNow < _cloudflareCooldownUntilUtc)
        {
            int waitSeconds = Mathf.Max(1, Mathf.CeilToInt((float)(_cloudflareCooldownUntilUtc - DateTime.UtcNow).TotalSeconds));
            return (false, 429, "", $"Máy chủ đang bận hoặc giới hạn truy cập (429). Vui lòng đợi {waitSeconds} giây rồi thử lại.");
        }

        int[] backoffDelaysMs = { 3500, 7500 };
        string baseUrl = GetBaseUrl();

        for (int attempt = 0; attempt <= MaxTransientRetries; attempt++)
        {
            if (attempt > 0)
            {
                Debug.Log($"[ApiManager] Retrying POST {url} (attempt {attempt}/{MaxTransientRetries})...");
                OnBackendStatusHint?.Invoke($"Server is waking up... retrying ({attempt}/{MaxTransientRetries})");
            }
            else
            {
                Debug.Log($"[ApiManager] POST {url}");
            }

            using UnityWebRequest req = new UnityWebRequest(url, "POST");
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Accept", "application/json");

            if (!string.IsNullOrEmpty(bearerToken))
                req.SetRequestHeader("Authorization", $"Bearer {bearerToken}");

            if (includeSessionHeaders && GameSession.CurrentUser != null)
            {
                if (!string.IsNullOrEmpty(GameSession.CurrentUser.uid))
                    req.SetRequestHeader("X-User-Uid", GameSession.CurrentUser.uid);
                if (!string.IsNullOrEmpty(GameSession.CurrentUser.sessionId))
                    req.SetRequestHeader("X-Session-Id", GameSession.CurrentUser.sessionId);
            }

            req.timeout = AuthRequestTimeoutSeconds;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            req.certificateHandler = new AcceptAllCertificates();
#endif

            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            long code = req.responseCode;
            string responseText = req.downloadHandler?.text ?? "";

            if (req.result == UnityWebRequest.Result.Success)
            {
                MarkBackendReady(baseUrl);
                return (true, code, responseText, null);
            }

            // If Cloudflare serves an HTML challenge page, do NOT auto-retry (retrying immediately extends the IP block)
            if (IsCloudflareChallengeHtml(responseText, code))
            {
                _cloudflareCooldownUntilUtc = DateTime.UtcNow.AddSeconds(CloudflareCooldownSeconds);
                const string cfMsg = "Kết nối bị Cloudflare/Render giới hạn tạm thời (429). Vui lòng đợi khoảng 20 giây (hoặc tắt VPN/WARP) rồi thử lại.";
                return (false, code, responseText, cfMsg);
            }

            bool isTransientColdStart = code == 0 || code == 429 || code == 502 || code == 503 || code == 504;
            if (isTransientColdStart && attempt < MaxTransientRetries)
            {
                int delayMs = ParseRetryAfterMs(req.GetResponseHeader("Retry-After"), backoffDelaysMs[Mathf.Min(attempt, backoffDelaysMs.Length - 1)]);
                Debug.LogWarning($"[ApiManager] Transient HTTP {code} on POST {url}. Backing off {delayMs}ms before retry...");
                await DelayUnscaledAsync(delayMs);
                continue;
            }

            if (code >= 400 && code < 500 && code != 429)
            {
                // A normal 400/401/403 from our API still proves the backend container is awake
                MarkBackendReady(baseUrl);
            }

            string err = ExtractErrorMessage(responseText, FormatCleanHttpError(code, req.error));
            return (false, code, responseText, err);
        }

        return (false, 503, "", "Máy chủ đang khởi động. Vui lòng thử lại sau ít giây.");
    }

    private static bool IsHtmlPayload(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        string trimmed = text.TrimStart();
        return trimmed.StartsWith("<!DOCTYPE html", StringComparison.OrdinalIgnoreCase) ||
               trimmed.StartsWith("<html", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsCloudflareChallengeHtml(string text, long statusCode)
    {
        if (!IsHtmlPayload(text)) return false;
        return statusCode == 429 ||
               statusCode == 403 ||
               statusCode == 503 ||
               text.IndexOf("challenges.cloudflare.com", StringComparison.OrdinalIgnoreCase) >= 0 ||
               text.IndexOf("_cf_chl_opt", StringComparison.OrdinalIgnoreCase) >= 0 ||
               text.IndexOf("Just a moment...", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static string FormatCleanHttpError(long statusCode, string rawError)
    {
        if (statusCode == 429)
            return "Quá nhiều yêu cầu (429). Vui lòng đợi ít giây rồi thử lại.";
        if (statusCode == 502 || statusCode == 503 || statusCode == 504)
            return "Máy chủ đang khởi động lại (Cold Start). Vui lòng thử lại sau vài giây.";
        if (statusCode == 0)
            return "Không thể kết nối tới máy chủ hoặc máy chủ đang thức dậy. Vui lòng thử lại.";
        return !string.IsNullOrWhiteSpace(rawError) ? rawError : $"HTTP {statusCode}";
    }

    private static int ParseRetryAfterMs(string retryAfterHeader, int fallbackMs)
    {
        if (!string.IsNullOrWhiteSpace(retryAfterHeader) &&
            int.TryParse(retryAfterHeader.Trim(), out int seconds) &&
            seconds > 0)
        {
            return Mathf.Clamp(seconds * 1000, 1000, 20000);
        }
        return fallbackMs;
    }

    private static async Task DelayUnscaledAsync(int milliseconds)
    {
        float target = Time.realtimeSinceStartup + (milliseconds / 1000f);
        while (Time.realtimeSinceStartup < target)
            await Task.Yield();
    }

    private static string ExtractErrorMessage(string json, string defaultError)
    {
        if (string.IsNullOrEmpty(json)) return defaultError;
        try
        {
            foreach (string key in ErrorJsonKeys)
            {
                if (TryExtractJsonStringProperty(json, key, out string val) && !string.IsNullOrWhiteSpace(val))
                    return val;
            }
        }
        catch { }
        return defaultError;
    }

    private static bool TryExtractJsonStringProperty(string json, string propertyName, out string value)
    {
        value = null;
        string token = $"\"{propertyName}\"";
        int keyIdx = json.IndexOf(token, StringComparison.OrdinalIgnoreCase);
        if (keyIdx < 0) return false;

        int colonIdx = json.IndexOf(':', keyIdx + token.Length);
        if (colonIdx < 0) return false;

        int i = colonIdx + 1;
        while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
        if (i >= json.Length || json[i] != '"') return false;

        i++;
        var sb = new StringBuilder();
        while (i < json.Length)
        {
            char c = json[i++];
            if (c == '\\' && i < json.Length)
            {
                char esc = json[i++];
                switch (esc)
                {
                    case '"':  sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/':  sb.Append('/'); break;
                    case 'n':  sb.Append('\n'); break;
                    case 'r':  sb.Append('\r'); break;
                    case 't':  sb.Append('\t'); break;
                    case 'u':
                        if (i + 4 <= json.Length && int.TryParse(json.Substring(i, 4), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out int codePoint))
                        {
                            sb.Append((char)codePoint);
                            i += 4;
                        }
                        else
                        {
                            sb.Append('u');
                        }
                        break;
                    default:   sb.Append(esc); break;
                }
            }
            else if (c == '"')
            {
                value = sb.ToString();
                return true;
            }
            else
            {
                sb.Append(c);
            }
        }
        return false;
    }
}
