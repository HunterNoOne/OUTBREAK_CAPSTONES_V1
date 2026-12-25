using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SessionManager : MonoBehaviour
{
    private const string DefaultKickedMessage = "Your account has been signed in from another device.";
    private const string DefaultBannedMessage = "Tài khoản của bạn đã bị khóa.";

    public static SessionManager Instance { get; private set; }

    [Header("Settings")]
    [Tooltip("Scene name to load when session is invalidated.")]
    [SerializeField] private string loginSceneName = "Khoa_Login";

    public static event Action<string> OnSessionKicked;

    private readonly ConcurrentQueue<string> _kickQueue = new ConcurrentQueue<string>();
    private ISessionTransport _transport;
    private CancellationTokenSource _monitorCts;
    private bool _isKicked;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        EnsureTransport();
    }

    private void Start()
    {
        StartMonitoring();
    }

    private void Update()
    {
        while (_kickQueue.TryDequeue(out string message))
        {
            HandleSessionKicked(message);
        }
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

    private void OnDestroy()
    {
        StopMonitoring();
        if (_transport != null)
            _transport.OnKicked -= OnTransportKicked;
    }

    private void OnApplicationQuit()
    {
        StopMonitoring();
    }

    public void SetTransport(ISessionTransport transport)
    {
        if (transport == null)
            throw new ArgumentNullException(nameof(transport));

        StopMonitoring();

        if (_transport != null)
            _transport.OnKicked -= OnTransportKicked;

        _transport = transport;
        _transport.OnKicked += OnTransportKicked;
    }

    private void EnsureTransport()
    {
        if (_transport != null)
            return;

        _transport = new WebSocketSessionTransport();
        _transport.OnKicked += OnTransportKicked;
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
        StopMonitoring();

        if (_isKicked)
            return;

        if (!GameSession.IsAuthenticated || string.IsNullOrEmpty(GameSession.SessionId))
            return;

        string uid = GameSession.CurrentUser.uid;
        string sessionId = GameSession.SessionId;

        if (ShouldSkipMonitoring(uid, sessionId))
            return;

        EnsureTransport();

        string wsUrl = BuildWebSocketUrl(uid, sessionId);
        _monitorCts = new CancellationTokenSource();
        CancellationToken ct = _monitorCts.Token;

        _ = RunTransportAsync(wsUrl, ct);
    }

    public void StopMonitoring()
    {
        if (_monitorCts != null)
        {
            try { _monitorCts.Cancel(); } catch { }
            _monitorCts.Dispose();
            _monitorCts = null;
        }

        if (_transport != null)
        {
            _ = DisconnectTransportSafeAsync(_transport);
        }
    }

    private async Task RunTransportAsync(string wsUrl, CancellationToken ct)
    {
        try
        {
            await _transport.ConnectAsync(wsUrl, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SessionManager] Session transport stopped with error: {ex.Message}");
        }
    }

    private static async Task DisconnectTransportSafeAsync(ISessionTransport transport)
    {
        try
        {
            await transport.DisconnectAsync().ConfigureAwait(false);
        }
        catch
        {
        }
    }

    private void OnTransportKicked(string reason, string message)
    {
        string kickMessage = !string.IsNullOrWhiteSpace(message)
            ? message
            : string.Equals(reason, "banned", StringComparison.OrdinalIgnoreCase)
                ? DefaultBannedMessage
                : DefaultKickedMessage;

        _kickQueue.Enqueue(kickMessage);
    }

    private static bool ShouldSkipMonitoring(string uid, string sessionId)
    {
        return (!string.IsNullOrEmpty(uid) &&
                (uid.StartsWith("dev_") || uid.StartsWith("offline_") || uid.StartsWith("fallback_") || uid.StartsWith("direct_")))
            || (!string.IsNullOrEmpty(sessionId) &&
                (sessionId.StartsWith("direct_") || sessionId.StartsWith("fallback_") || sessionId.StartsWith("offline_") || sessionId.StartsWith("dev_")));
    }

    private static string BuildWebSocketUrl(string uid, string sessionId)
    {
        string baseUrl = ApiManager.Instance != null
            ? ApiManager.Instance.GetBaseUrl()
            : OUTBREAK.Core.BackendConfig.ActiveBaseUrl;

        string wsBase = baseUrl.TrimEnd('/');
        if (wsBase.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            wsBase = "wss://" + wsBase.Substring("https://".Length);
        else if (wsBase.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            wsBase = "ws://" + wsBase.Substring("http://".Length);

        return $"{wsBase}/ws/session?uid={Uri.EscapeDataString(uid)}&sessionId={Uri.EscapeDataString(sessionId)}";
    }

    private void HandleSessionKicked(string reason)
    {
        if (_isKicked) return;
        _isKicked = true;

        StopMonitoring();

        string msg = string.IsNullOrEmpty(reason) ? DefaultKickedMessage : reason;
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
        OUTBREAK.Game.LoadingScreenManager.LoadSceneAsyncSafe(targetScene);
    }
}
