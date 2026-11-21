using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;
using UnityEngine;
using OUTBREAK;
using OUTBREAK.Core;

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

    public FirebaseUser CurrentUser => _auth?.CurrentUser;
    public bool         IsReady     => _firebaseReady;

    private FirebaseAuth _auth;
    private bool         _firebaseReady;

    private void OnEnable()
    {
        OnLoginSuccess += HandleOutbreakLogLogin;
        OnLogout += HandleOutbreakLogLogout;
    }

    private void OnDisable()
    {
        OnLoginSuccess -= HandleOutbreakLogLogin;
        OnLogout -= HandleOutbreakLogLogout;
    }

    private void HandleOutbreakLogLogin(UserProfileData profile)
    {
        if (profile != null)
        {
            OutbreakLog.TrackUserLogin(profile.uid, profile.username, profile.email);
        }
    }

    private void HandleOutbreakLogLogout()
    {
        OutbreakLog.TrackUserLogout();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null); // must be root before DontDestroyOnLoad
        DontDestroyOnLoad(gameObject);
    }

    private static bool _isCheckingDependencies = false;

    private void Start()
    {
        if (_firebaseReady || _isCheckingDependencies) return;
        _isCheckingDependencies = true;

        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            _isCheckingDependencies = false;
            if (task.IsCompletedSuccessfully && task.Result == DependencyStatus.Available)
            {
                _auth          = FirebaseAuth.DefaultInstance;
                _firebaseReady = true;
                Debug.Log("[FirebaseAuthManager] Firebase Auth ready.");
            }
            else
            {
                Debug.LogError($"[FirebaseAuthManager] Firebase dependency error: {(task.IsFaulted ? task.Exception?.Message : task.Result.ToString())}");
            }
        });
    }

    // ══════════════════════════════════════════════════════════════════════
    // 1. EMAIL / USERNAME & PASSWORD LOGIN
    // ══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Sign in with username or email and password.
    /// Hỗ trợ cả đăng nhập bằng Username, Email chính và Google Email đã liên kết.
    /// </summary>
    public async void LoginWithEmail(string emailOrUsername, string password)
    {
        emailOrUsername = emailOrUsername?.Trim() ?? "";

        // Kiểm tra xem input có phải là email Google đã được liên kết với tài khoản chính hay không
        string inputKey = emailOrUsername.ToLower();
        string mappedPrimary = PlayerPrefs.GetString("OUTBREAK_LINKED_EMAIL_TO_PRIMARY_" + inputKey, "");
        string targetAccount = !string.IsNullOrEmpty(mappedPrimary) ? mappedPrimary : emailOrUsername;

        string email = targetAccount.Contains("@") ? targetAccount : $"{targetAccount.ToLower()}@outbreak.local";
        
        string fallbackUsername = PlayerPrefs.GetString("OUTBREAK_LINKED_EMAIL_TO_USERNAME_" + inputKey, "");
        if (string.IsNullOrEmpty(fallbackUsername))
        {
            fallbackUsername = emailOrUsername.Contains("@") ? emailOrUsername.Split('@')[0] : emailOrUsername;
        }

        Debug.Log($"[FirebaseAuthManager] Đang xử lý đăng nhập: {emailOrUsername} -> {email} (Ánh xạ: {(string.IsNullOrEmpty(mappedPrimary) ? "Không" : mappedPrimary)})...");

        // 1. Ưu tiên gọi trực tiếp REST API qua Server Backend (Kestrel Render) nếu có kết nối
        if (ApiManager.Instance != null)
        {
            var (success, message, profile) = await ApiManager.Instance.PostLoginAsync(email, password);
            if (success && profile != null)
            {
                Debug.Log($"[FirebaseAuthManager] Đăng nhập backend thành công: {profile.username} ({profile.email})");
                PlayerProfileManager.SetNickname(profile.username);
                
                // Đồng bộ Firebase Auth C++ nền nếu sẵn sàng
                if (_firebaseReady && _auth != null)
                {
                    try 
                    { 
                        AuthResult res = await _auth.SignInWithEmailAndPasswordAsync(email, password);
                        if (res.User != null)
                        {
                            if (string.IsNullOrEmpty(res.User.DisplayName))
                            {
                                await res.User.UpdateUserProfileAsync(new UserProfile { DisplayName = profile.username });
                            }
                            CacheLinkedProviders(res.User);
                        }
                    }
                    catch { /* non-blocking */ }
                }

                GameSession.CurrentUser = profile;
                OnLoginSuccess?.Invoke(profile);
                return;
            }
            else if (!string.IsNullOrEmpty(message) && !message.Contains("Cannot connect", StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning($"[FirebaseAuthManager] Đăng nhập backend báo: {message}");
            }
        }

        // 2. Dự phòng / Trực tiếp: Sử dụng Firebase C++ SDK
        if (_firebaseReady && _auth != null)
        {
            try
            {
                AuthResult result = await _auth.SignInWithEmailAndPasswordAsync(email, password);
                Debug.Log($"[FirebaseAuthManager] Signed in qua Firebase SDK: {result.User.Email}");
                string idToken = await result.User.TokenAsync(forceRefresh: false);

                string displayName = !string.IsNullOrWhiteSpace(result.User.DisplayName) 
                    ? result.User.DisplayName 
                    : fallbackUsername;

                var fallbackProfile = new UserProfileData
                {
                    uid = result.User.UserId,
                    username = displayName,
                    email = result.User.Email ?? email,
                    avatarUrl = result.User.PhotoUrl != null ? result.User.PhotoUrl.ToString() : "",
                    isNewUser = false,
                    sessionId = "fallback_" + Guid.NewGuid().ToString("N").Substring(0, 8)
                };

                PlayerProfileManager.SetNickname(displayName);
                CacheLinkedProviders(result.User);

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
    /// Starts Google Sign-In flow (opens browser & loopback listener) and authenticates directly with Firebase SDK.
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

        Debug.Log("[FirebaseAuthManager] Google Token acquired. Authenticating with Firebase SDK...");

        FirebaseUser firebaseUser = null;
        string firebaseIdToken = googleIdToken;

        // 1. Xác thực trực tiếp với Firebase C++ SDK trên máy Client để kích hoạt _auth.CurrentUser
        if (_firebaseReady && _auth != null)
        {
            try
            {
                Credential credential = GoogleAuthProvider.GetCredential(googleIdToken, null);
                firebaseUser = await _auth.SignInWithCredentialAsync(credential);
                Debug.Log($"[FirebaseAuthManager] Firebase SDK Google Sign-In thành công: UID={firebaseUser.UserId}, Email={firebaseUser.Email}, DisplayName={firebaseUser.DisplayName}");

                try
                {
                    firebaseIdToken = await firebaseUser.TokenAsync(forceRefresh: false);
                }
                catch { }

                CacheLinkedProviders(firebaseUser);
            }
            catch (FirebaseException ex)
            {
                Debug.LogWarning($"[FirebaseAuthManager] Firebase SDK SignInWithCredential warning: {FriendlyError(ex)}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FirebaseAuthManager] Firebase SDK SignInWithCredential exception: {ex.Message}");
            }
        }

        // 2. Đồng bộ với Server Backend (Kestrel Render) nếu máy chủ online
        if (ApiManager.Instance != null)
        {
            UserProfileData profile = await ApiManager.Instance.PostGoogleAuthAsync(googleIdToken);
            if (profile != null)
            {
                // Đồng bộ tên hiển thị nếu tài khoản đã có DisplayName hoặc Biệt danh trước đó
                string existingNick = ResolveUsernameForUser(firebaseUser, profile.username);
                profile.username = existingNick;
                PlayerProfileManager.SetNickname(existingNick);

                GameSession.CurrentUser = profile;
                GameSession.FirebaseIdToken = firebaseIdToken;
                OnLoginSuccess?.Invoke(profile);
                return;
            }
        }

        // 3. Dự phòng / Trực tiếp: Tạo UserProfileData chuẩn từ Firebase User
        string finalUid = firebaseUser != null ? firebaseUser.UserId : "google_user_" + Guid.NewGuid().ToString("N").Substring(0, 10);
        string finalEmail = firebaseUser != null && !string.IsNullOrEmpty(firebaseUser.Email) ? firebaseUser.Email : "google_player@outbreak.game";
        string finalAvatar = firebaseUser != null && firebaseUser.PhotoUrl != null ? firebaseUser.PhotoUrl.ToString() : "";
        string finalUsername = ResolveUsernameForUser(firebaseUser, finalEmail.Contains("@") ? finalEmail.Split('@')[0] : "GooglePlayer");

        PlayerProfileManager.SetNickname(finalUsername);

        var fallbackProfile = new UserProfileData
        {
            uid = finalUid,
            username = finalUsername,
            email = finalEmail,
            avatarUrl = finalAvatar,
            isNewUser = false,
            sessionId = "fallback_gg_" + Guid.NewGuid().ToString("N").Substring(0, 8)
        };

        GameSession.CurrentUser = fallbackProfile;
        GameSession.FirebaseIdToken = firebaseIdToken;
        OnLoginSuccess?.Invoke(fallbackProfile);
    }

    /// <summary>
    /// Liên kết tài khoản hiện tại với Google Account qua OAuth 2.0.
    /// Cho phép đăng nhập cả bằng Username/Password lẫn nút Đăng nhập Google.
    /// </summary>
    public async void LinkGoogleAccount(Action<bool, string> onComplete)
    {
        if (_auth == null || _auth.CurrentUser == null)
        {
            onComplete?.Invoke(false, "Chưa đăng nhập vào tài khoản.");
            return;
        }

        if (GoogleAuthHelper.Instance == null)
        {
            onComplete?.Invoke(false, "Tính năng liên kết Google chưa sẵn sàng.");
            return;
        }

        try
        {
            Debug.Log("[FirebaseAuthManager] Đang mở trình duyệt để liên kết Google...");
            string googleIdToken = await GoogleAuthHelper.Instance.StartGoogleSignInAsync();
            if (string.IsNullOrEmpty(googleIdToken))
            {
                onComplete?.Invoke(false, "Đã hủy liên kết Google hoặc hết thời gian.");
                return;
            }

            Credential credential = GoogleAuthProvider.GetCredential(googleIdToken, null);
            AuthResult linkResult = await _auth.CurrentUser.LinkWithCredentialAsync(credential);

            string linkedEmail = "";
            if (linkResult.User != null)
            {
                foreach (var provider in linkResult.User.ProviderData)
                {
                    if (provider.ProviderId == "google.com" && !string.IsNullOrEmpty(provider.Email))
                    {
                        linkedEmail = provider.Email;
                        break;
                    }
                }
                if (string.IsNullOrEmpty(linkedEmail)) linkedEmail = linkResult.User.Email;

                // Đồng bộ DisplayName của tài khoản lên Firebase và lưu Cache ánh xạ
                string currentNick = PlayerProfileManager.GetNickname();
                if (!string.IsNullOrEmpty(currentNick))
                {
                    try
                    {
                        UserProfile profileUpdate = new UserProfile { DisplayName = currentNick };
                        await linkResult.User.UpdateUserProfileAsync(profileUpdate);
                    }
                    catch { }
                }

                CacheLinkedProviders(linkResult.User);
            }

            Debug.Log($"[FirebaseAuthManager] Liên kết Google thành công: {linkedEmail}");
            onComplete?.Invoke(true, linkedEmail);
        }
        catch (FirebaseException ex)
        {
            string err = FriendlyLinkError(ex);
            Debug.LogWarning($"[FirebaseAuthManager] Lỗi liên kết Google: {err} (code={ex.ErrorCode})");
            onComplete?.Invoke(false, err);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[FirebaseAuthManager] Lỗi ngoại lệ liên kết Google: {ex.Message}");
            onComplete?.Invoke(false, ex.Message);
        }
    }

    /// <summary>
    /// Kiểm tra xem tài khoản hiện tại đã liên kết với Google hay chưa.
    /// </summary>
    public bool IsGoogleLinked(out string linkedEmail)
    {
        linkedEmail = "";
        if (_auth != null && _auth.CurrentUser != null)
        {
            foreach (var provider in _auth.CurrentUser.ProviderData)
            {
                if (provider.ProviderId == "google.com")
                {
                    linkedEmail = provider.Email;
                    if (string.IsNullOrEmpty(linkedEmail))
                    {
                        linkedEmail = _auth.CurrentUser.Email;
                    }
                    return true;
                }
            }
        }
        return false;
    }

    // ══════════════════════════════════════════════════════════════════════
    // 3. USERNAME / PASSWORD REGISTRATION (DIRECT CLIENT AUTH)
    // ══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Đăng ký trực tiếp bằng Tên tài khoản (Username) và Mật khẩu (Password).
    /// Hoạt động trực tiếp qua Firebase Auth Client SDK, tốc độ phản hồi tức thì (<1s), không nghẽn OTP mail BE.
    /// </summary>
    public async void RegisterWithUsernamePassword(string username, string password)
    {
        username = username?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(username) || username.Length < 3)
        {
            OnRegisterFailed?.Invoke("Tên tài khoản phải có ít nhất 3 ký tự.");
            return;
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
        {
            OnRegisterFailed?.Invoke("Mật khẩu phải có ít nhất 6 ký tự.");
            return;
        }

        string email = username.Contains("@") ? username : $"{username.ToLower()}@outbreak.local";
        Debug.Log($"[FirebaseAuthManager] Đang tạo tài khoản trực tiếp: {username} ({email})...");

        if (_firebaseReady && _auth != null)
        {
            try
            {
                AuthResult result = await _auth.CreateUserWithEmailAndPasswordAsync(email, password);
                Debug.Log($"[FirebaseAuthManager] Tạo tài khoản Firebase thành công: {result.User.UserId}");

                // Cập nhật DisplayName trên Firebase Auth
                try
                {
                    UserProfile profileUpdate = new UserProfile { DisplayName = username };
                    await result.User.UpdateUserProfileAsync(profileUpdate);
                }
                catch (Exception exProfile)
                {
                    Debug.LogWarning($"[FirebaseAuthManager] UpdateUserProfile non-blocking warning: {exProfile.Message}");
                }

                string idToken = "";
                try { idToken = await result.User.TokenAsync(forceRefresh: false); }
                catch { }

                var profile = new UserProfileData
                {
                    uid = result.User.UserId,
                    username = username,
                    email = email,
                    avatarUrl = "",
                    isNewUser = true,
                    sessionId = "direct_" + Guid.NewGuid().ToString("N").Substring(0, 8)
                };

                // Lưu biệt danh ngay lập tức
                PlayerProfileManager.SetNickname(username);

                GameSession.CurrentUser = profile;
                GameSession.FirebaseIdToken = idToken;

                OnRegisterSuccess?.Invoke(profile);
            }
            catch (FirebaseException ex)
            {
                string msg = FriendlyError(ex);
                Debug.LogWarning($"[FirebaseAuthManager] Đăng ký trực tiếp thất bại: {msg}");
                OnRegisterFailed?.Invoke(msg);
            }
            catch (Exception exGeneral)
            {
                Debug.LogError($"[FirebaseAuthManager] Lỗi đăng ký ngoại lệ: {exGeneral.Message}");
                OnRegisterFailed?.Invoke($"Đăng ký thất bại: {exGeneral.Message}");
            }
        }
        else
        {
            OnRegisterFailed?.Invoke("Hệ thống xác thực chưa sẵn sàng. Vui lòng thử lại sau giây lát.");
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    // 4. EMAIL OTP REGISTRATION (LEGACY BE)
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
        OutbreakLog.TrackUserLogout();
        if (_auth != null) _auth.SignOut();
        GameSession.Clear();
        Debug.Log("[FirebaseAuthManager] Signed out.");
        OnLogout?.Invoke();
    }

    // ── Public Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Cập nhật DisplayName trên Firebase Auth và đồng bộ bộ nhớ đệm
    /// </summary>
    public async void UpdateProfileDisplayName(string newDisplayName)
    {
        if (_auth != null && _auth.CurrentUser != null && !string.IsNullOrWhiteSpace(newDisplayName))
        {
            try
            {
                UserProfile profile = new UserProfile { DisplayName = newDisplayName.Trim() };
                await _auth.CurrentUser.UpdateUserProfileAsync(profile);
                CacheLinkedProviders(_auth.CurrentUser);
                Debug.Log($"[FirebaseAuthManager] Đã cập nhật DisplayName trên Firebase: {newDisplayName}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FirebaseAuthManager] Không thể cập nhật DisplayName lên Firebase: {ex.Message}");
            }
        }
    }

    // ── Private Helpers ────────────────────────────────────────────────────

    /// <summary>
    /// Lưu bộ nhớ đệm ánh xạ giữa các tài khoản liên kết (Google Email -> Primary Email / Username)
    /// </summary>
    private void CacheLinkedProviders(FirebaseUser user)
    {
        if (user == null) return;

        string primaryEmail = user.Email;
        string username = !string.IsNullOrWhiteSpace(user.DisplayName) 
            ? user.DisplayName 
            : PlayerProfileManager.GetNickname();

        foreach (var p in user.ProviderData)
        {
            if (p.ProviderId == "google.com" && !string.IsNullOrEmpty(p.Email))
            {
                string gKey = p.Email.ToLower().Trim();
                if (!string.IsNullOrEmpty(primaryEmail))
                {
                    PlayerPrefs.SetString("OUTBREAK_LINKED_EMAIL_TO_PRIMARY_" + gKey, primaryEmail);
                }
                if (!string.IsNullOrEmpty(username) && !username.StartsWith("Agent_"))
                {
                    PlayerPrefs.SetString("OUTBREAK_LINKED_EMAIL_TO_USERNAME_" + gKey, username);
                }
            }
        }
        PlayerPrefs.Save();
    }

    private string ResolveUsernameForUser(FirebaseUser user, string fallback)
    {
        if (user != null)
        {
            // 1. Kiểm tra DisplayName từ Firebase
            if (!string.IsNullOrWhiteSpace(user.DisplayName) && !user.DisplayName.StartsWith("Agent_"))
            {
                return user.DisplayName.Trim();
            }

            // 2. Kiểm tra bộ nhớ đệm ánh xạ theo Google Email
            foreach (var p in user.ProviderData)
            {
                if (p.ProviderId == "google.com" && !string.IsNullOrEmpty(p.Email))
                {
                    string mappedName = PlayerPrefs.GetString("OUTBREAK_LINKED_EMAIL_TO_USERNAME_" + p.Email.ToLower().Trim(), "");
                    if (!string.IsNullOrEmpty(mappedName)) return mappedName;
                }
            }
        }

        // 3. Biệt danh đã lưu trên thiết bị
        string savedNick = PlayerProfileManager.GetNickname();
        if (!string.IsNullOrEmpty(savedNick) && !savedNick.StartsWith("Agent_"))
        {
            return savedNick;
        }

        return fallback;
    }

    private static string FriendlyLinkError(FirebaseException ex)
    {
        return ex.ErrorCode switch
        {
            (int)AuthError.CredentialAlreadyInUse => "Tài khoản Google này đã được liên kết với một tài khoản game khác. Vui lòng chọn tài khoản Google khác hoặc đăng nhập trực tiếp bằng Google.",
            (int)AuthError.EmailAlreadyInUse      => "Email của tài khoản Google này đã tồn tại trên hệ thống. Không thể liên kết vào tài khoản hiện tại.",
            (int)AuthError.ProviderAlreadyLinked  => "Tài khoản game này đã được liên kết với một tài khoản Google rồi.",
            (int)AuthError.InvalidCredential      => "Thông tin xác thực Google không hợp lệ hoặc đã hết hạn. Vui lòng thử lại.",
            (int)AuthError.NetworkRequestFailed   => "Lỗi kết nối mạng khi liên kết tài khoản. Kiểm tra kết nối internet.",
            _                                     => $"Lỗi liên kết: {ex.Message}"
        };
    }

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
            (int)AuthError.EmailAlreadyInUse     => "Tài khoản hoặc Email này đã tồn tại. Vui lòng chọn tên khác.",
            (int)AuthError.WeakPassword          => "Mật khẩu quá yếu (tối thiểu 6 ký tự).",
            (int)AuthError.TooManyRequests       => "Quá nhiều yêu cầu. Vui lòng thử lại sau.",
            (int)AuthError.NetworkRequestFailed  => "Lỗi kết nối mạng. Kiểm tra internet.",
            _                                    => $"Lỗi: {ex.Message}"
        };
    }
}