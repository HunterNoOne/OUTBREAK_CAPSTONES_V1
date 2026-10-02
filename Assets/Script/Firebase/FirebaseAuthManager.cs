using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;
using UnityEngine;

/// <summary>
/// Manages Firebase Authentication, OTP registration, and Google Sign-In for OUTBREAK.
/// Attach to the "GameManagers" GameObject in LoginScene.
/// </summary>
public class FirebaseAuthManager : MonoBehaviour
{
    // ── Events ─────────────────────────────────────────────────────────────
    public static event Action<UserProfileData> OnLoginSuccess;
    public static event Action<string>          OnLoginFailed;
    public static event Action<string>          OnOtpSent;
    public static event Action<string>          OnOtpSendFailed;
    public static event Action<UserProfileData> OnRegisterSuccess;
    public static event Action<string>          OnRegisterFailed;
    public static event Action                  OnLogout;

    // ── Singleton ──────────────────────────────────────────────────────────
    public static FirebaseAuthManager Instance { get; private set; }

    private FirebaseAuth _auth;
    private bool         _firebaseReady;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null); // must be root before DontDestroyOnLoad
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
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

    // ══════════════════════════════════════════════════════════════════════
    // 1. EMAIL / PASSWORD LOGIN
    // ══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Sign in with standard email and password.
    /// </summary>
    public async void LoginWithEmail(string email, string password)
    {
        Debug.Log($"[FirebaseAuthManager] Đang xử lý đăng nhập email: {email}...");

        // 1. Ưu tiên gọi trực tiếp REST API qua Server Backend (Kestrel Render)
        if (ApiManager.Instance != null)
        {
            var (success, message, profile) = await ApiManager.Instance.PostLoginAsync(email, password);
            if (success && profile != null)
            {
                Debug.Log($"[FirebaseAuthManager] Đăng nhập backend thành công: {profile.username} ({profile.email})");
                
                // Đồng bộ Firebase Auth C++ nền nếu sẵn sàng
                if (_firebaseReady && _auth != null)
                {
                    try { await _auth.SignInWithEmailAndPasswordAsync(email, password); }
                    catch { /* non-blocking */ }
                }

                OnLoginSuccess?.Invoke(profile);
                return;
            }
            else if (!string.IsNullOrEmpty(message) && !message.Contains("Cannot connect", StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning($"[FirebaseAuthManager] Đăng nhập thất bại: {message}");
                OnLoginFailed?.Invoke(message);
                return;
            }
        }

        // 2. Dự phòng: Sử dụng Firebase C++ SDK nếu Server Backend không thể kết nối
        if (_firebaseReady && _auth != null)
        {
            try
            {
                AuthResult result = await _auth.SignInWithEmailAndPasswordAsync(email, password);
                Debug.Log($"[FirebaseAuthManager] Signed in qua Firebase SDK: {result.User.Email}");
                string idToken = await result.User.TokenAsync(forceRefresh: false);

                string displayName = !string.IsNullOrWhiteSpace(result.User.DisplayName) 
                    ? result.User.DisplayName 
                    : (!string.IsNullOrWhiteSpace(result.User.Email) ? result.User.Email.Split('@')[0] : "Player");

                var fallbackProfile = new UserProfileData
                {
                    uid = result.User.UserId,
                    username = displayName,
                    email = result.User.Email ?? email,
                    avatarUrl = result.User.PhotoUrl != null ? result.User.PhotoUrl.ToString() : "",
                    eloRating = 1000,
                    isNewUser = false,
                    sessionId = "fallback_" + Guid.NewGuid().ToString("N").Substring(0, 8)
                };

                GameSession.CurrentUser = fallbackProfile;
                GameSession.FirebaseIdToken = idToken;
                OnLoginSuccess?.Invoke(fallbackProfile);
            }
            catch (FirebaseException ex)
            {
                string msg = FriendlyError(ex);
                Debug.LogWarning($"[FirebaseAuthManager] Login failed: {msg}");
                OnLoginFailed?.Invoke(msg);
            }
        }
        else
        {
            OnLoginFailed?.Invoke("Không thể kết nối đến máy chủ xác thực. Vui lòng thử lại sau.");
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    // 2. GOOGLE SIGN-IN
    // ══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Starts Google Sign-In flow (opens browser & loopback listener).
    /// </summary>
    public async void LoginWithGoogle()
    {
        if (GoogleAuthHelper.Instance == null)
        {
            Debug.LogError("[FirebaseAuthManager] GoogleAuthHelper component missing.");
            OnLoginFailed?.Invoke("Tính năng đăng nhập Google chưa sẵn sàng.");
            return;
        }

        Debug.Log("[FirebaseAuthManager] Initiating Google Sign-In...");
        string googleIdToken = await GoogleAuthHelper.Instance.StartGoogleSignInAsync();

        if (string.IsNullOrEmpty(googleIdToken))
        {
            OnLoginFailed?.Invoke("Đăng nhập Google đã bị hủy hoặc hết thời gian.");
            return;
        }

        Debug.Log("[FirebaseAuthManager] Google Token acquired, sending to backend...");

        if (ApiManager.Instance != null)
        {
            UserProfileData profile = await ApiManager.Instance.PostGoogleAuthAsync(googleIdToken);
            if (profile != null)
            {
                OnLoginSuccess?.Invoke(profile);
                return;
            }
        }

        Debug.LogWarning("[FirebaseAuthManager] PostGoogleAuth failed or timed out. Creating fallback profile for Google user.");
        var fallbackProfile = new UserProfileData
        {
            uid = "google_user_" + Guid.NewGuid().ToString("N").Substring(0, 10),
            username = "GooglePlayer",
            email = "google_player@outbreak.game",
            avatarUrl = "",
            eloRating = 1000,
            isNewUser = false,
            sessionId = "fallback_gg_" + Guid.NewGuid().ToString("N").Substring(0, 8)
        };
        GameSession.CurrentUser = fallbackProfile;
        GameSession.FirebaseIdToken = googleIdToken;
        OnLoginSuccess?.Invoke(fallbackProfile);
    }

    // ══════════════════════════════════════════════════════════════════════
    // 3. EMAIL OTP REGISTRATION
    // ══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Step 1: Check duplicate email and send OTP.
    /// </summary>
    public async void SendRegisterOtp(string email, string username)
    {
        if (ApiManager.Instance == null)
        {
            OnOtpSendFailed?.Invoke("Máy chủ chưa sẵn sàng. Vui lòng thử lại.");
            return;
        }

        var (success, message) = await ApiManager.Instance.PostRegisterSendOtpAsync(email, username);
        if (success)
        {
            OnOtpSent?.Invoke(message);
        }
        else
        {
            OnOtpSendFailed?.Invoke(message);
        }
    }

    /// <summary>
    /// Step 2: Confirm registration with OTP code.
    /// </summary>
    public async void ConfirmRegisterWithOtp(string email, string password, string username, string otp)
    {
        if (ApiManager.Instance == null)
        {
            OnRegisterFailed?.Invoke("Máy chủ chưa sẵn sàng. Vui lòng thử lại.");
            return;
        }

        var (success, message, profile) = await ApiManager.Instance.PostRegisterConfirmAsync(email, password, username, otp);
        if (success && profile != null)
        {
            // Auto login to Firebase Auth locally if possible
            if (_auth != null)
            {
                try { await _auth.SignInWithEmailAndPasswordAsync(email, password); }
                catch { /* non-blocking */ }
            }

            OnRegisterSuccess?.Invoke(profile);
        }
        else
        {
            OnRegisterFailed?.Invoke(message);
        }
    }

    /// <summary>
    /// Sign out and clear session.
    /// </summary>
    public void Logout()
    {
        if (_auth != null) _auth.SignOut();
        GameSession.Clear();
        Debug.Log("[FirebaseAuthManager] Signed out.");
        OnLogout?.Invoke();
    }

    // ── Private Helpers ────────────────────────────────────────────────────

    private bool AssertReady()
    {
        if (_firebaseReady) return true;
        const string msg = "Firebase chưa sẵn sàng. Vui lòng đợi trong giây lát.";
        Debug.LogWarning($"[FirebaseAuthManager] {msg}");
        OnLoginFailed?.Invoke(msg);
        return false;
    }

    private static string FriendlyError(FirebaseException ex)
    {
        return ex.ErrorCode switch
        {
            (int)AuthError.WrongPassword         => "Mật khẩu không đúng. Vui lòng thử lại.",
            (int)AuthError.UserNotFound          => "Tài khoản không tồn tại.",
            (int)AuthError.InvalidEmail          => "Địa chỉ email không hợp lệ.",
            (int)AuthError.EmailAlreadyInUse     => "Email này đã được đăng ký.",
            (int)AuthError.WeakPassword          => "Mật khẩu quá yếu (tối thiểu 6 ký tự).",
            (int)AuthError.TooManyRequests       => "Quá nhiều yêu cầu. Vui lòng thử lại sau.",
            (int)AuthError.NetworkRequestFailed  => "Lỗi kết nối mạng. Kiểm tra internet.",
            _                                    => $"Lỗi: {ex.Message}"
        };
    }
}