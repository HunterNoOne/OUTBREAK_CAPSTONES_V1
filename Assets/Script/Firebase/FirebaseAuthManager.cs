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

    /// <summary>
    /// Resolves the active login scene from the current Unity Build Profile / Scene List
    /// so logout and session-kick transitions never fail with a missing scene error.
    /// </summary>
    public static string ResolveLoginSceneName(string preferred = null)
    {
        if (!string.IsNullOrEmpty(preferred) && Application.CanStreamedLevelBeLoaded(preferred))
            return preferred;

        string[] candidates = { "Trieu_Login_V2", "Khoa_Login", "Trieu_Login", "Phuc_Login" };
        foreach (string candidate in candidates)
        {
            if (Application.CanStreamedLevelBeLoaded(candidate))
                return candidate;
        }

        return !string.IsNullOrEmpty(preferred) ? preferred : "Trieu_Login_V2";
    }

    private FirebaseAuth _auth;
    private bool         _firebaseReady;

    private void OnEnable()
    {
        OnLoginSuccess += HandleOutbreakLogLogin;
        OnRegisterSuccess += HandleOutbreakLogLogin;
        OnLogout += HandleOutbreakLogLogout;
    }

    private void OnDisable()
    {
        OnLoginSuccess -= HandleOutbreakLogLogin;
        OnRegisterSuccess -= HandleOutbreakLogLogin;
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

    private void Start()
    {
        if (_firebaseReady) return;

        FirebaseManager.EnsureDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsCompletedSuccessfully && task.Result == DependencyStatus.Available)
            {
                _auth          = FirebaseAuth.DefaultInstance;
                _firebaseReady = true;
                Debug.Log("[FirebaseAuthManager] Firebase Auth ready.");
            }
            else
            {
                Debug.LogError($"[FirebaseAuthManager] Firebase dependency error: {(task.IsFaulted ? task.Exception?.GetBaseException().Message : task.Result.ToString())}");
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
        try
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
            OnLoginFailed?.Invoke("Unable to connect to authentication server. Please try again later.");
        }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[FirebaseAuthManager] LoginWithEmail exception: {ex.Message}");
            OnLoginFailed?.Invoke("Login failed due to a system error. Please try again.");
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
        try
        {
        if (GoogleAuthHelper.Instance == null)
        {
            Debug.LogError("[FirebaseAuthManager] GoogleAuthHelper component missing.");
            OnLoginFailed?.Invoke("Google Sign-In is not ready yet.");
            return;
        }

        Debug.Log("[FirebaseAuthManager] Initiating Google Sign-In...");
        string googleIdToken = await GoogleAuthHelper.Instance.StartGoogleSignInAsync();

        if (string.IsNullOrEmpty(googleIdToken))
        {
            OnLoginFailed?.Invoke("Google Sign-In was cancelled or timed out.");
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
            UserProfileData profile = await ApiManager.Instance.PostGoogleAuthAsync(firebaseIdToken);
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
        catch (Exception ex)
        {
            Debug.LogError($"[FirebaseAuthManager] LoginWithGoogle exception: {ex.Message}");
            OnLoginFailed?.Invoke("Google Sign-In failed due to a system error. Please try again.");
        }
    }

    /// <summary>
    /// Liên kết tài khoản hiện tại với Google Account qua OAuth 2.0.
    /// Cho phép đăng nhập cả bằng Username/Password lẫn nút Đăng nhập Google.
    /// </summary>
    public async void LinkGoogleAccount(Action<bool, string> onComplete)
    {
        if (_auth == null || _auth.CurrentUser == null)
        {
            onComplete?.Invoke(false, "Not signed in to an account.");
            return;
        }

        if (GoogleAuthHelper.Instance == null)
        {
            onComplete?.Invoke(false, "Google account linking is not ready yet.");
            return;
        }

        try
        {
            Debug.Log("[FirebaseAuthManager] Đang mở trình duyệt để liên kết Google...");
            string googleIdToken = await GoogleAuthHelper.Instance.StartGoogleSignInAsync();
            if (string.IsNullOrEmpty(googleIdToken))
            {
                onComplete?.Invoke(false, "Google account linking was cancelled or timed out.");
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
    // 3. USERNAME / PASSWORD REGISTRATION (FIREBASE AUTH + BACKEND SYNC)
    // ══════════════════════════════════════════════════════════════════════

    public const int MIN_USERNAME_LENGTH = 3;
    public const int MAX_USERNAME_LENGTH = 16;

    /// <summary>
    /// Unified username validation for registration:
    /// 3-16 characters, ASCII letters, digits, '_' or '-' only so both
    /// synthetic email ({username}@outbreak.local) and PlayerProfileManager.SetNickname always succeed.
    /// </summary>
    public static bool ValidateRegistrationUsername(string rawUsername, out string normalizedUsername, out string errorMessage)
    {
        normalizedUsername = rawUsername?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(normalizedUsername))
        {
            errorMessage = "Please enter an Account Name.";
            return false;
        }

        if (normalizedUsername.Length < MIN_USERNAME_LENGTH || normalizedUsername.Length > MAX_USERNAME_LENGTH)
        {
            errorMessage = $"Account name must be between {MIN_USERNAME_LENGTH} and {MAX_USERNAME_LENGTH} characters.";
            return false;
        }

        foreach (char c in normalizedUsername)
        {
            bool isAsciiLetter = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
            bool isAsciiDigit  = c >= '0' && c <= '9';
            if (!isAsciiLetter && !isAsciiDigit && c != '_' && c != '-')
            {
                errorMessage = "Account name may only contain letters (A-Z), numbers (0-9), '_' or '-'.";
                return false;
            }
        }

        errorMessage = string.Empty;
        return true;
    }

    /// <summary>
    /// Register with Username and Password via Firebase Auth Client SDK, then sync with backend POST /api/auth/verify.
    /// </summary>
    public async void RegisterWithUsernamePassword(string username, string password)
    {
        try
        {
            if (!ValidateRegistrationUsername(username, out string cleanUsername, out string usernameError))
            {
                OnRegisterFailed?.Invoke(usernameError);
                return;
            }

            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            {
                OnRegisterFailed?.Invoke("Password must have at least 6 characters.");
                return;
            }

            string email = $"{cleanUsername.ToLowerInvariant()}@outbreak.local";
            Debug.Log($"[FirebaseAuthManager] Creating account: {cleanUsername} ({email})...");

            if (!_firebaseReady || _auth == null)
            {
                OnRegisterFailed?.Invoke("Authentication system is not ready yet. Please try again in a moment.");
                return;
            }

            AuthResult result = await _auth.CreateUserWithEmailAndPasswordAsync(email, password);
            if (result.User == null)
            {
                OnRegisterFailed?.Invoke("Account creation failed: Firebase returned no user.");
                return;
            }

            Debug.Log($"[FirebaseAuthManager] Firebase account created: {result.User.UserId}");

            // Update DisplayName on Firebase Auth before refreshing ID token so the token carries the name claim
            try
            {
                UserProfile profileUpdate = new UserProfile { DisplayName = cleanUsername };
                await result.User.UpdateUserProfileAsync(profileUpdate);
            }
            catch (Exception exProfile)
            {
                Debug.LogWarning($"[FirebaseAuthManager] UpdateUserProfile non-blocking warning: {exProfile.Message}");
            }

            // Force-refresh ID token (do NOT swallow errors or proceed with empty token)
            string idToken;
            try
            {
                idToken = await result.User.TokenAsync(forceRefresh: true);
            }
            catch (Exception exToken)
            {
                Debug.LogError($"[FirebaseAuthManager] Failed to retrieve ID token after registration: {exToken.Message}");
                _auth.SignOut();
                GameSession.Clear();
                OnRegisterFailed?.Invoke("Account created, but failed to obtain authentication token. Please log in.");
                return;
            }

            if (string.IsNullOrWhiteSpace(idToken))
            {
                _auth.SignOut();
                GameSession.Clear();
                OnRegisterFailed?.Invoke("Account created, but authentication token was empty. Please log in.");
                return;
            }

            // Sync with backend API (POST /api/auth/verify) to create Firestore user doc & receive real sessionId/role
            if (ApiManager.Instance == null)
            {
                _auth.SignOut();
                GameSession.Clear();
                OnRegisterFailed?.Invoke("Backend service is unavailable. Please try logging in again.");
                return;
            }

            var (syncOk, syncMsg, syncedProfile) = await ApiManager.Instance.PostAuthVerifyWithDetailsAsync(idToken);
            if (!syncOk || syncedProfile == null || string.IsNullOrEmpty(syncedProfile.uid))
            {
                Debug.LogError($"[FirebaseAuthManager] Backend sync failed after registration: {syncMsg}");
                _auth.SignOut();
                GameSession.Clear();
                string errDetail = string.IsNullOrWhiteSpace(syncMsg) ? "Unable to sync profile with server." : syncMsg;
                OnRegisterFailed?.Invoke($"Registration sync failed: {errDetail}");
                return;
            }

            if (string.IsNullOrWhiteSpace(syncedProfile.username))
            {
                syncedProfile.username = cleanUsername;
            }

            GameSession.CurrentUser     = syncedProfile;
            GameSession.FirebaseIdToken = idToken;
            PlayerProfileManager.SetNickname(syncedProfile.username);

            OnRegisterSuccess?.Invoke(syncedProfile);
        }
        catch (FirebaseException ex)
        {
            string msg = FriendlyError(ex);
            Debug.LogWarning($"[FirebaseAuthManager] Registration failed: {msg}");
            OnRegisterFailed?.Invoke(msg);
        }
        catch (Exception exGeneral)
        {
            Debug.LogError($"[FirebaseAuthManager] Registration exception: {exGeneral.Message}");
            OnRegisterFailed?.Invoke($"Registration failed: {exGeneral.Message}");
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
        try
        {
            if (ApiManager.Instance == null)
            {
                OnOtpSendFailed?.Invoke("Server is not ready. Please try again.");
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
        catch (Exception ex)
        {
            Debug.LogError($"[FirebaseAuthManager] SendRegisterOtp exception: {ex.Message}");
            OnOtpSendFailed?.Invoke("Unable to send OTP code. Please try again.");
        }
    }

    /// <summary>
    /// Step 2: Confirm registration with OTP code.
    /// </summary>
    public async void ConfirmRegisterWithOtp(string email, string password, string username, string otp)
    {
        try
        {
            if (ApiManager.Instance == null)
            {
                OnRegisterFailed?.Invoke("Server is not ready. Please try again.");
                return;
            }

            var (success, message, profile) = await ApiManager.Instance.PostRegisterConfirmAsync(email, password, username, otp);
            if (success && profile != null && !string.IsNullOrEmpty(profile.uid))
            {
                string idToken = "";
                if (_auth != null)
                {
                    try
                    {
                        AuthResult authResult = await _auth.SignInWithEmailAndPasswordAsync(email, password);
                        if (authResult.User != null)
                        {
                            idToken = await authResult.User.TokenAsync(forceRefresh: true);
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[FirebaseAuthManager] Post-OTP Firebase sign-in warning: {ex.Message}");
                    }
                }

                if (!string.IsNullOrEmpty(idToken))
                {
                    GameSession.FirebaseIdToken = idToken;
                }
                GameSession.CurrentUser = profile;
                if (!string.IsNullOrWhiteSpace(profile.username))
                {
                    PlayerProfileManager.SetNickname(profile.username);
                }

                OnRegisterSuccess?.Invoke(profile);
            }
            else
            {
                OnRegisterFailed?.Invoke(string.IsNullOrEmpty(message) ? "Registration failed." : message);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[FirebaseAuthManager] ConfirmRegisterWithOtp exception: {ex.Message}");
            OnRegisterFailed?.Invoke("Registration failed due to a system error. Please try again.");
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
            (int)AuthError.CredentialAlreadyInUse => "This Google account is already linked to another game account. Please choose another Google account or sign in directly with Google.",
            (int)AuthError.EmailAlreadyInUse      => "This Google account's email is already registered. Cannot link to the current account.",
            (int)AuthError.ProviderAlreadyLinked  => "This game account is already linked to a Google account.",
            (int)AuthError.InvalidCredential      => "Google credentials are invalid or expired. Please try again.",
            (int)AuthError.NetworkRequestFailed   => "Network error while linking account. Please check your internet connection.",
            _                                     => $"Linking error: {ex.Message}"
        };
    }

    private bool AssertReady()
    {
        if (_firebaseReady) return true;
        const string msg = "Firebase is not ready yet. Please wait a moment.";
        Debug.LogWarning($"[FirebaseAuthManager] {msg}");
        OnLoginFailed?.Invoke(msg);
        return false;
    }

    private static string FriendlyError(FirebaseException ex)
    {
        return ex.ErrorCode switch
        {
            (int)AuthError.WrongPassword         => "Incorrect password. Please try again.",
            (int)AuthError.UserNotFound          => "Account does not exist.",
            (int)AuthError.InvalidEmail          => "Invalid email address.",
            (int)AuthError.EmailAlreadyInUse     => "This username or email already exists. Please choose another.",
            (int)AuthError.WeakPassword          => "Password is too weak (minimum 6 characters).",
            (int)AuthError.TooManyRequests       => "Too many requests. Please try again later.",
            (int)AuthError.NetworkRequestFailed  => "Network error. Please check your internet connection.",
            _                                    => $"Error: {ex.Message}"
        };
    }
}