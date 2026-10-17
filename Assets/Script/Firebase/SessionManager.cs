using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

/// <summary>
/// Monitors session validity by periodically pinging POST /api/auth/validate-session.
/// If another device logs in with the same account, this manager automatically forces
/// logout and redirects the user to LoginScene with a notification message.
/// Attach to GameManagers or dynamically created at runtime.
/// </summary>
public class SessionManager : MonoBehaviour
{
    public static SessionManager Instance { get; private set; }

    [Header("Settings")]
    [Tooltip("Interval in seconds between session validity checks.")]
    [SerializeField] private float checkInterval = 5f;

    [Tooltip("Scene name to load when session is invalidated.")]
    [SerializeField] private string loginSceneName = "Phuc_Login";

    /// <summary>
    /// Event triggered when session is invalidated from another device.
    /// Passes the error / kick reason string.
    /// </summary>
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
        FirebaseAuthManager.OnLoginSuccess += OnUserLoggedIn;
        FirebaseAuthManager.OnLogout       += OnUserLoggedOut;
    }

    private void OnDisable()
    {
        FirebaseAuthManager.OnLoginSuccess -= OnUserLoggedIn;
        FirebaseAuthManager.OnLogout       -= OnUserLoggedOut;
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

    [Header("Backend")]
    [SerializeField] private string apiBaseUrl = "http://localhost:5126";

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

                // Direct Firebase Auth / dev bypass / offline fallback accounts are local only - skip remote validation to prevent kicking
                if ((!string.IsNullOrEmpty(uid) && (uid.StartsWith("dev_") || uid.StartsWith("offline_") || uid.StartsWith("fallback_") || uid.StartsWith("direct_")))
                    || (!string.IsNullOrEmpty(sessionId) && (sessionId.StartsWith("direct_") || sessionId.StartsWith("fallback_") || sessionId.StartsWith("offline_") || sessionId.StartsWith("dev_"))))
                {
                    continue;
                }

                Debug.Log($"[SessionManager] Validating session uid={uid}, sid={sessionId}");

                string baseUrl = ApiManager.Instance != null 
                    ? ApiManager.Instance.GetBaseUrl() 
                    : (string.IsNullOrWhiteSpace(apiBaseUrl) ? "http://localhost:5126" : apiBaseUrl.Trim().TrimEnd('/'));
                string url     = $"{baseUrl}/api/auth/validate-session";
                string jsonBody = $"{{\"uid\":\"{EscapeJson(uid)}\",\"sessionId\":\"{EscapeJson(sessionId)}\"}}";

                using UnityWebRequest req = new UnityWebRequest(url, "POST");
                req.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.certificateHandler = new AcceptAllCertificates();

                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[SessionManager] Network issue while checking session: {req.error}");
                    // Do not kick on temporary network loss
                    continue;
                }

                string responseText = req.downloadHandler.text;
                Debug.Log($"[SessionManager] Server response: {responseText}");

                bool isValid = responseText.IndexOf("\"isValid\":true", StringComparison.OrdinalIgnoreCase) >= 0
                            || responseText.IndexOf("\"isValid\": true", StringComparison.OrdinalIgnoreCase) >= 0;

                if (!isValid)
                {
                    Debug.LogWarning("[SessionManager] Session INVALIDATED! Kicking user back to Login scene...");
                    HandleSessionKicked("Tài khoản của bạn đã được đăng nhập từ một thiết bị khác.");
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
            ? "Tài khoản của bạn đã được đăng nhập từ một thiết bị khác."
            : reason;

        // Fire kick event for any UI popup to subscribe
        OnSessionKicked?.Invoke(msg);

        // Sign out Firebase & Clear Session
        if (FirebaseAuthManager.Instance != null)
        {
            FirebaseAuthManager.Instance.Logout();
        }
        else
        {
            GameSession.Clear();
        }

        // Explicitly reload Login Scene to ensure kicked player is returned immediately
        string targetScene = string.IsNullOrEmpty(loginSceneName) || loginSceneName.Equals("Login", StringComparison.OrdinalIgnoreCase)
            ? "Phuc_Login"
            : loginSceneName;

        Debug.Log($"[SessionManager] Loading {targetScene} scene...");
        SceneManager.LoadScene(targetScene);
    }
}
