using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;
using UnityEngine;

/// <summary>
/// Manages Firebase Email/Password authentication for OUTBREAK (PC/Windows build).
///
/// Usage — attach to the "GameManagers" GameObject in LoginScene.
/// FirebaseManager.cs must also be on the same object (it initialises the Firebase App first).
///
/// Event flow:
///   OnLoginSuccess  → FirebaseUser  (uid, email, displayName, photoUrl)
///   OnLoginFailed   → string error message
///   OnLogout        → (no args)
/// </summary>
public class FirebaseAuthManager : MonoBehaviour
{
    // ── Events (bind in LoginUIController or any listener) ────────────────
    public static event Action<FirebaseUser> OnLoginSuccess;
    public static event Action<string>       OnLoginFailed;
    public static event Action               OnLogout;

    // ── Singleton ──────────────────────────────────────────────────────────
    public static FirebaseAuthManager Instance { get; private set; }

    private FirebaseAuth _auth;
    private bool         _firebaseReady;

    // ── Lifecycle ──────────────────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // Wait for Firebase dependencies to be resolved (FirebaseManager handles this),
        // then initialise the auth instance.
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.Result == DependencyStatus.Available)
            {
                _auth          = FirebaseAuth.DefaultInstance;
                _firebaseReady = true;
                Debug.Log("[FirebaseAuthManager] Firebase Auth ready.");
            }
            else
            {
                Debug.LogError($"[FirebaseAuthManager] Firebase dependency error: {task.Result}");
            }
        });
    }

    // ── Public Methods ─────────────────────────────────────────────────────

    /// <summary>
    /// Register a new account with email + password, then auto-login.
    /// Triggers OnLoginSuccess or OnLoginFailed.
    /// </summary>
    public async void RegisterWithEmail(string email, string password)
    {
        if (!AssertReady()) return;

        try
        {
            AuthResult result = await _auth.CreateUserWithEmailAndPasswordAsync(email, password);
            Debug.Log($"[FirebaseAuthManager] Registered: {result.User.Email}");
            await HandleLoginSuccess(result.User);
        }
        catch (FirebaseException ex)
        {
            string msg = FriendlyError(ex);
            Debug.LogWarning($"[FirebaseAuthManager] Register failed: {msg}");
            OnLoginFailed?.Invoke(msg);
        }
    }

    /// <summary>
    /// Sign in with email + password.
    /// Triggers OnLoginSuccess or OnLoginFailed.
    /// </summary>
    public async void LoginWithEmail(string email, string password)
    {
        if (!AssertReady()) return;

        try
        {
            AuthResult result = await _auth.SignInWithEmailAndPasswordAsync(email, password);
            Debug.Log($"[FirebaseAuthManager] Signed in: {result.User.Email}");
            await HandleLoginSuccess(result.User);
        }
        catch (FirebaseException ex)
        {
            string msg = FriendlyError(ex);
            Debug.LogWarning($"[FirebaseAuthManager] Login failed: {msg}");
            OnLoginFailed?.Invoke(msg);
        }
    }

    /// <summary>
    /// Sign out the current user and clear GameSession.
    /// </summary>
    public void Logout()
    {
        if (_auth == null) return;
        _auth.SignOut();
        GameSession.Clear();
        Debug.Log("[FirebaseAuthManager] Signed out.");
        OnLogout?.Invoke();
    }

    /// <summary>
    /// Returns the Firebase ID Token (JWT) for the currently signed-in user.
    /// Pass this to ApiManager.PostAuthVerifyAsync().
    /// Returns null if no user is signed in.
    /// </summary>
    public async Task<string> GetIdTokenAsync()
    {
        if (_auth?.CurrentUser == null)
        {
            Debug.LogWarning("[FirebaseAuthManager] GetIdTokenAsync called but no user is signed in.");
            return null;
        }
        return await _auth.CurrentUser.TokenAsync(forceRefresh: false);
    }

    // ── Private Helpers ────────────────────────────────────────────────────

    /// <summary>
    /// After a successful Firebase sign-in:
    /// 1. Fetch the ID Token.
    /// 2. Call the backend POST /api/auth/verify.
    /// 3. Fire OnLoginSuccess.
    /// </summary>
    private async Task HandleLoginSuccess(FirebaseUser user)
    {
        string idToken = await user.TokenAsync(forceRefresh: false);
        Debug.Log($"[FirebaseAuthManager] ID Token acquired (length={idToken?.Length}).");

        // ── Call backend ───────────────────────────────────────────────────
        if (ApiManager.Instance != null)
        {
            UserProfileData profile = await ApiManager.Instance.PostAuthVerifyAsync(idToken);
            if (profile == null)
            {
                OnLoginFailed?.Invoke("Could not reach the game server. Please try again.");
                return;
            }
        }
        else
        {
            // ApiManager not present: store token anyway (offline/test mode)
            Debug.LogWarning("[FirebaseAuthManager] ApiManager not found — skipping backend verify.");
            GameSession.FirebaseIdToken = idToken;
        }

        OnLoginSuccess?.Invoke(user);
    }

    private bool AssertReady()
    {
        if (_firebaseReady) return true;
        const string msg = "Firebase is not ready yet. Please wait.";
        Debug.LogWarning($"[FirebaseAuthManager] {msg}");
        OnLoginFailed?.Invoke(msg);
        return false;
    }

    /// <summary>Map Firebase error codes to player-friendly Vietnamese messages.</summary>
    private static string FriendlyError(FirebaseException ex)
    {
        return ex.ErrorCode switch
        {
            // Email/Password errors
            (int)AuthError.WrongPassword         => "Mật khẩu không đúng. Vui lòng thử lại.",
            (int)AuthError.UserNotFound          => "Tài khoản không tồn tại.",
            (int)AuthError.InvalidEmail          => "Địa chỉ email không hợp lệ.",
            (int)AuthError.EmailAlreadyInUse     => "Email này đã được đăng ký.",
            (int)AuthError.WeakPassword          => "Mật khẩu quá yếu (tối thiểu 6 ký tự).",
            (int)AuthError.TooManyRequests       => "Quá nhiều yêu cầu. Vui lòng thử lại sau.",
            (int)AuthError.NetworkRequestFailed  => "Lỗi kết nối mạng. Kiểm tra internet.",
            _                                    => $"Đăng nhập thất bại: {ex.Message}"
        };
    }
}