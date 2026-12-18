using System;
using System.Text;
using System.Threading.Tasks;
using OUTBREAK.Core;
using UnityEngine;
using UnityEngine.Networking;

public partial class ApiManager : MonoBehaviour
{
    private const int AuthRequestTimeoutSeconds = 20;

    private static readonly string[] ErrorJsonKeys = { "error", "message", "detail", "title" };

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

    public string GetBaseUrl() => BackendConfig.ActiveBaseUrl;

    public async Task<bool> WarmUpBackendAsync()
    {
        string url = GetBaseUrl();
        try
        {
            Debug.Log($"[ApiManager] Warming up backend at {url}...");
            using UnityWebRequest req = UnityWebRequest.Get(url);
            req.timeout = 25;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            req.certificateHandler = new AcceptAllCertificates();
#endif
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
        string idToken = GameSession.FirebaseIdToken;
        if (string.IsNullOrEmpty(idToken))
            return new PurchaseMapResponseData { success = false, error = "Not logged in or missing auth token." };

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
            Debug.LogError($"[ApiManager] POST {url} failed ({code}): {err}\n{responseText}");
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
        Debug.Log($"[ApiManager] POST {url}");

        using UnityWebRequest req = new UnityWebRequest(url, "POST");
        req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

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

        string responseText = req.downloadHandler?.text ?? "";
        if (req.result != UnityWebRequest.Result.Success)
        {
            string err = ExtractErrorMessage(responseText, req.error);
            return (false, req.responseCode, responseText, err);
        }

        return (true, req.responseCode, responseText, null);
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
