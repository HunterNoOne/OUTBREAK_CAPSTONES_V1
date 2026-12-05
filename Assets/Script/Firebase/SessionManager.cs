using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

public class SessionManager : MonoBehaviour
{
    [Serializable]
    private class ValidateSessionResponseData
    {
        public bool isValid;
        public string reason;
        public string message;
    }

    public static SessionManager Instance { get; private set; }

    [Header("Settings")]
    [Tooltip("Interval in seconds between session validity checks.")]
    [SerializeField] private float checkInterval = 5f;

    [Tooltip("Scene name to load when session is invalidated.")]
    [SerializeField] private string loginSceneName = "Khoa_Login";

    public static event Action<string> OnSessionKicked;

    private Coroutine _heartbeatCoroutine;
    private bool _isKicked = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        StartMonitoring();
    }

    private void OnEnable()
    {
        FirebaseAuthManager.OnLoginSuccess    += OnUserLoggedIn;
        FirebaseAuthManager.OnRegisterSuccess += OnUserLoggedIn;
        FirebaseAuthManager.OnLogout          += OnUserLoggedOut;
    }

    private void OnDisable()
    {
        FirebaseAuthManager.OnLoginSuccess    -= OnUserLoggedIn;
        FirebaseAuthManager.OnRegisterSuccess -= OnUserLoggedIn;
        FirebaseAuthManager.OnLogout          -= OnUserLoggedOut;
    }

    private void OnUserLoggedIn(UserProfileData profile)
    {
        _isKicked = false;
        StartMonitoring();
    }

    private void OnUserLoggedOut()
    {
        StopMonitoring();
    }

    public void StartMonitoring()
    {
        if (_heartbeatCoroutine != null)
            StopCoroutine(_heartbeatCoroutine);

        _heartbeatCoroutine = StartCoroutine(HeartbeatLoop());
    }

    public void StopMonitoring()
    {
        if (_heartbeatCoroutine != null)
        {
            StopCoroutine(_heartbeatCoroutine);
            _heartbeatCoroutine = null;
        }
    }


    private IEnumerator HeartbeatLoop()
    {
        WaitForSeconds wait = new WaitForSeconds(checkInterval);

        Debug.Log("[SessionManager] Heartbeat loop started.");

        while (true)
        {
            yield return wait;

            if (_isKicked) yield break;

            bool isAuth = GameSession.IsAuthenticated;
            string sid  = GameSession.SessionId;

            if (isAuth && !string.IsNullOrEmpty(sid))
            {
                string uid       = GameSession.CurrentUser.uid;
                string sessionId = sid;

                if ((!string.IsNullOrEmpty(uid) && (uid.StartsWith("dev_") || uid.StartsWith("offline_") || uid.StartsWith("fallback_") || uid.StartsWith("direct_")))
                    || (!string.IsNullOrEmpty(sessionId) && (sessionId.StartsWith("direct_") || sessionId.StartsWith("fallback_") || sessionId.StartsWith("offline_") || sessionId.StartsWith("dev_"))))
                {
                    continue;
                }

                Debug.Log($"[SessionManager] Validating session uid={uid}, sid={sessionId}");

                string baseUrl = ApiManager.Instance != null 
                    ? ApiManager.Instance.GetBaseUrl() 
                    : OUTBREAK.Core.BackendConfig.ActiveBaseUrl;
                string url     = $"{baseUrl}/api/auth/validate-session";
                string jsonBody = $"{{\"uid\":\"{EscapeJson(uid)}\",\"sessionId\":\"{EscapeJson(sessionId)}\"}}";

                using UnityWebRequest req = new UnityWebRequest(url, "POST");
                req.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 15;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                req.certificateHandler = new AcceptAllCertificates();
#endif

                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[SessionManager] Network issue while checking session: {req.error}");
                    continue;
                }

                string responseText = req.downloadHandler.text;
                Debug.Log($"[SessionManager] Server response: {responseText}");

                ValidateSessionResponseData parsed = null;
                try
                {
                    parsed = JsonUtility.FromJson<ValidateSessionResponseData>(responseText);
                }
                catch { }

                bool isValid = (parsed != null && parsed.isValid)
                            || responseText.IndexOf("\"isValid\":true", StringComparison.OrdinalIgnoreCase) >= 0
                            || responseText.IndexOf("\"isValid\": true", StringComparison.OrdinalIgnoreCase) >= 0;

                if (!isValid)
                {
                    bool isBanned = (parsed != null && string.Equals(parsed.reason, "banned", StringComparison.OrdinalIgnoreCase))
                                 || responseText.IndexOf("\"banned\"", StringComparison.OrdinalIgnoreCase) >= 0;

                    string kickMessage = isBanned
                        ? (!string.IsNullOrWhiteSpace(parsed?.message) ? parsed.message : "Tài khoản của bạn đã bị khóa.")
                        : "Your account has been signed in from another device.";

                    Debug.LogWarning($"[SessionManager] Session INVALIDATED (banned={isBanned})! Kicking user back to Login scene...");
                    HandleSessionKicked(kickMessage);
                    yield break;
                }
                else
                {
                    Debug.Log("[SessionManager] Session VALID.");
                }
            }
            else
            {
                Debug.Log("[SessionManager] Not authenticated or sessionId empty – skipping check.");
            }
        }
    }

    private static string EscapeJson(string text)
        => string.IsNullOrEmpty(text) ? "" : text.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private void HandleSessionKicked(string reason)
    {
        if (_isKicked) return;
        _isKicked = true;

        StopMonitoring();

        string msg = string.IsNullOrEmpty(reason)
            ? "Your account has been signed in from another device."
            : reason;

        OnSessionKicked?.Invoke(msg);

        if (FirebaseAuthManager.Instance != null)
        {
            FirebaseAuthManager.Instance.Logout();
        }
        else
        {
            GameSession.Clear();
        }

        string targetScene = FirebaseAuthManager.ResolveLoginSceneName(loginSceneName);

        Debug.Log($"[SessionManager] Loading {targetScene} scene...");
        SceneManager.LoadScene(targetScene);
    }
}
