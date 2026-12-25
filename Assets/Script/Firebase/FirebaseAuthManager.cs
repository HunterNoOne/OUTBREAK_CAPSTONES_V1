using System;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;
using OUTBREAK;
using OUTBREAK.Core;
using UnityEngine;

public class FirebaseAuthManager : MonoBehaviour
{
    private const string PrefLinkedPrimaryPrefix = "OUTBREAK_LINKED_EMAIL_TO_PRIMARY_";
    private const string PrefLinkedUsernamePrefix = "OUTBREAK_LINKED_EMAIL_TO_USERNAME_";

    private static readonly string[] LoginSceneCandidates =
    {
        "Trieu_Login_V2", "Khoa_Login", "Trieu_Login", "Phuc_Login"
    };

    public const int MIN_USERNAME_LENGTH = 3;
    public const int MAX_USERNAME_LENGTH = 16;

    public static event Action<UserProfileData> OnLoginSuccess;
    public static event Action<string>          OnLoginFailed;
    public static event Action<string>          OnOtpSent;
    public static event Action<string>          OnOtpSendFailed;
    public static event Action<UserProfileData> OnRegisterSuccess;
    public static event Action<string>          OnRegisterFailed;
    public static event Action<string>          OnForgotPasswordOtpSent;
    public static event Action<string>          OnForgotPasswordOtpFailed;
    public static event Action<string>          OnPasswordResetSuccess;
    public static event Action<string>          OnPasswordResetFailed;
    public static event Action                  OnLogout;

    public static FirebaseAuthManager Instance { get; private set; }

    public FirebaseUser CurrentUser => _auth?.CurrentUser;
    public bool         IsReady     => _firebaseReady;

    private FirebaseAuth _auth;
    private bool         _firebaseReady;

    public static string ResolveLoginSceneName(string preferred = null)
    {
        if (!string.IsNullOrEmpty(preferred) && Application.CanStreamedLevelBeLoaded(preferred))
            return preferred;

        foreach (string candidate in LoginSceneCandidates)
        {
            if (Application.CanStreamedLevelBeLoaded(candidate))
                return candidate;
        }

        return !string.IsNullOrEmpty(preferred) ? preferred : "Trieu_Login_V2";
    }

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
            bool isAsciiDigit = c >= '0' && c <= '9';
            if (!isAsciiLetter && !isAsciiDigit && c != '_' && c != '-')
            {
                errorMessage = "Account name may only contain letters (A-Z), numbers (0-9), '_' or '-'.";
                return false;
            }
        }

        errorMessage = string.Empty;
        return true;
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
                _auth = FirebaseAuth.DefaultInstance;
                _firebaseReady = true;
                Debug.Log("[FirebaseAuthManager] Firebase Auth ready.");
            }
            else
            {
                Debug.LogError($"[FirebaseAuthManager] Firebase dependency error: {(task.IsFaulted ? task.Exception?.GetBaseException().Message : task.Result.ToString())}");
            }
        });
    }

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

    public async void LoginWithEmail(string emailOrUsername, string password)
    {
        try
        {
            emailOrUsername = emailOrUsername?.Trim() ?? "";

            string inputKey = emailOrUsername.ToLower();
            string mappedPrimary = PlayerPrefs.GetString(PrefLinkedPrimaryPrefix + inputKey, "");
            string targetAccount = !string.IsNullOrEmpty(mappedPrimary) ? mappedPrimary : emailOrUsername;
            string email = targetAccount.Contains("@") ? targetAccount : $"{targetAccount.ToLower()}@outbreak.local";

            string fallbackUsername = PlayerPrefs.GetString(PrefLinkedUsernamePrefix + inputKey, "");
            if (string.IsNullOrEmpty(fallbackUsername))
                fallbackUsername = emailOrUsername.Contains("@") ? emailOrUsername.Split('@')[0] : emailOrUsername;

            Debug.Log($"[FirebaseAuthManager] Logging in: {emailOrUsername} -> {email}");

            if (ApiManager.Instance != null)
            {
                var (success, message, profile) = await ApiManager.Instance.PostLoginAsync(email, password);
                if (success && profile != null)
                {
                    PlayerProfileManager.SetNickname(profile.username);

                    if (_firebaseReady && _auth != null)
                    {
                        try
                        {
                            AuthResult res = await _auth.SignInWithEmailAndPasswordAsync(email, password);
                            if (res.User != null)
                            {
                                if (string.IsNullOrEmpty(res.User.DisplayName))
                                    await res.User.UpdateUserProfileAsync(new UserProfile { DisplayName = profile.username });
                                CacheLinkedProviders(res.User);
                            }
                        }
                        catch { }
                    }

                    GameSession.CurrentUser = profile;
                    OnLoginSuccess?.Invoke(profile);
                    return;
                }

                if (!string.IsNullOrEmpty(message) && !message.Contains("Cannot connect", StringComparison.OrdinalIgnoreCase))
                    Debug.LogWarning($"[FirebaseAuthManager] Backend login warning: {message}");

                if (ApiManager.Instance.LastAuthStatusCode == 403 || IsBannedErrorMessage(message))
                {
                    OnLoginFailed?.Invoke(!string.IsNullOrWhiteSpace(message) ? message : "Tài khoản này đã bị khóa.");
                    return;
                }

                long statusCode = ApiManager.Instance.LastAuthStatusCode;
                if (statusCode == 429 || statusCode == 502 || statusCode == 503 || statusCode == 504)
                {
                    OnLoginFailed?.Invoke(!string.IsNullOrWhiteSpace(message)
                        ? message
                        : "Máy chủ đang khởi động hoặc giới hạn truy cập (429). Vui lòng đợi vài giây rồi đăng nhập lại.");
                    return;
                }
            }

            if (_firebaseReady && _auth != null)
            {
                try
                {
                    AuthResult result = await _auth.SignInWithEmailAndPasswordAsync(email, password);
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

            FirebaseUser firebaseUser = null;
            string firebaseIdToken = googleIdToken;

            if (_firebaseReady && _auth != null)
            {
                try
                {
                    Credential credential = GoogleAuthProvider.GetCredential(googleIdToken, null);
                    firebaseUser = await _auth.SignInWithCredentialAsync(credential);
                    try { firebaseIdToken = await firebaseUser.TokenAsync(forceRefresh: false); } catch { }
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

            if (ApiManager.Instance != null)
            {
                var (success, message, profile) = await ApiManager.Instance.PostGoogleAuthWithDetailsAsync(firebaseIdToken);
                if (success && profile != null)
                {
                    string existingNick = ResolveUsernameForUser(firebaseUser, profile.username);
                    profile.username = existingNick;
                    PlayerProfileManager.SetNickname(existingNick);

                    GameSession.CurrentUser = profile;
                    GameSession.FirebaseIdToken = firebaseIdToken;
                    OnLoginSuccess?.Invoke(profile);
                    return;
                }

                if (ApiManager.Instance.LastAuthStatusCode == 403 || IsBannedErrorMessage(message))
                {
                    try { _auth?.SignOut(); } catch { }
                    OnLoginFailed?.Invoke(!string.IsNullOrWhiteSpace(message) ? message : "Tài khoản này đã bị khóa.");
                    return;
                }

                long googleStatusCode = ApiManager.Instance.LastAuthStatusCode;
                if (googleStatusCode == 429 || googleStatusCode == 502 || googleStatusCode == 503 || googleStatusCode == 504)
                {
                    OnLoginFailed?.Invoke(!string.IsNullOrWhiteSpace(message)
                        ? message
                        : "Máy chủ đang khởi động hoặc giới hạn truy cập (429). Vui lòng đợi vài giây rồi thử lại.");
                    return;
                }
            }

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

                string currentNick = PlayerProfileManager.GetNickname();
                if (!string.IsNullOrEmpty(currentNick))
                {
                    try { await linkResult.User.UpdateUserProfileAsync(new UserProfile { DisplayName = currentNick }); } catch { }
                }

                CacheLinkedProviders(linkResult.User);
            }

            onComplete?.Invoke(true, linkedEmail);
        }
        catch (FirebaseException ex)
        {
            string err = FriendlyLinkError(ex);
            Debug.LogWarning($"[FirebaseAuthManager] Google link error: {err} (code={ex.ErrorCode})");
            onComplete?.Invoke(false, err);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[FirebaseAuthManager] Google link exception: {ex.Message}");
            onComplete?.Invoke(false, ex.Message);
        }
    }

    public bool IsGoogleLinked(out string linkedEmail)
    {
        linkedEmail = "";
        if (_auth != null && _auth.CurrentUser != null)
        {
            foreach (var provider in _auth.CurrentUser.ProviderData)
            {
                if (provider.ProviderId == "google.com")
                {
                    linkedEmail = !string.IsNullOrEmpty(provider.Email) ? provider.Email : _auth.CurrentUser.Email;
                    return true;
                }
            }
        }
        return false;
    }

    public async void SendRegisterOtp(string email, string username)
    {
        try
        {
            if (ApiManager.Instance == null)
            {
                OnOtpSendFailed?.Invoke("Server is not ready. Please try again.");
                return;
            }

            var (success, message) = await ApiManager.Instance.PostSendRegisterOtpAsync(email, username);
            if (success)
                OnOtpSent?.Invoke(message);
            else
                OnOtpSendFailed?.Invoke(message);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[FirebaseAuthManager] SendRegisterOtp exception: {ex.Message}");
            OnOtpSendFailed?.Invoke("Unable to send OTP code. Please try again.");
        }
    }

    public async void ConfirmRegisterWithOtp(string email, string username, string password, string otp)
    {
        try
        {
            if (ApiManager.Instance == null)
            {
                OnRegisterFailed?.Invoke("Server is not ready. Please try again.");
                return;
            }

            var (success, message, profile) = await ApiManager.Instance.PostConfirmRegisterAsync(email, username, password, otp);
            if (success && profile != null && !string.IsNullOrEmpty(profile.uid))
            {
                string idToken = GameSession.FirebaseIdToken;
                if (_firebaseReady && _auth != null)
                {
                    try
                    {
                        AuthResult authResult = await _auth.SignInWithEmailAndPasswordAsync(email, password);
                        if (authResult.User != null)
                            idToken = await authResult.User.TokenAsync(forceRefresh: true);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[FirebaseAuthManager] Post-OTP Firebase sign-in warning: {ex.Message}");
                    }
                }

                if (!string.IsNullOrEmpty(idToken))
                    GameSession.FirebaseIdToken = idToken;

                GameSession.CurrentUser = profile;
                if (!string.IsNullOrWhiteSpace(profile.username))
                    PlayerProfileManager.SetNickname(profile.username);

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

    public async void SendForgotPasswordOtp(string email)
    {
        try
        {
            if (ApiManager.Instance == null)
            {
                OnForgotPasswordOtpFailed?.Invoke("Server is not ready. Please try again.");
                return;
            }

            var (success, message) = await ApiManager.Instance.PostSendForgotPasswordOtpAsync(email);
            if (success)
                OnForgotPasswordOtpSent?.Invoke(message);
            else
                OnForgotPasswordOtpFailed?.Invoke(message);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[FirebaseAuthManager] SendForgotPasswordOtp exception: {ex.Message}");
            OnForgotPasswordOtpFailed?.Invoke("Unable to send OTP code. Please try again.");
        }
    }

    public async void ConfirmForgotPassword(string email, string otp, string newPassword)
    {
        try
        {
            if (ApiManager.Instance == null)
            {
                OnPasswordResetFailed?.Invoke("Server is not ready. Please try again.");
                return;
            }

            var (success, message) = await ApiManager.Instance.PostConfirmForgotPasswordAsync(email, otp, newPassword);
            if (success)
                OnPasswordResetSuccess?.Invoke(message);
            else
                OnPasswordResetFailed?.Invoke(string.IsNullOrEmpty(message) ? "Password reset failed." : message);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[FirebaseAuthManager] ConfirmForgotPassword exception: {ex.Message}");
            OnPasswordResetFailed?.Invoke("Password reset failed due to a system error. Please try again.");
        }
    }

    public void Logout()
    {
        OutbreakLog.TrackUserLogout();
        _auth?.SignOut();
        GameSession.Clear();
        Debug.Log("[FirebaseAuthManager] Signed out.");
        OnLogout?.Invoke();
    }

    public async void UpdateProfileDisplayName(string newDisplayName)
    {
        if (_auth == null || _auth.CurrentUser == null || string.IsNullOrWhiteSpace(newDisplayName)) return;

        try
        {
            await _auth.CurrentUser.UpdateUserProfileAsync(new UserProfile { DisplayName = newDisplayName.Trim() });
            CacheLinkedProviders(_auth.CurrentUser);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[FirebaseAuthManager] UpdateProfileDisplayName failed: {ex.Message}");
        }
    }

    private void AbortRegistration(string errorMessage)
    {
        _auth?.SignOut();
        GameSession.Clear();
        OnRegisterFailed?.Invoke(errorMessage);
    }

    private void HandleOutbreakLogLogin(UserProfileData profile)
    {
        if (profile != null)
            OutbreakLog.TrackUserLogin(profile.uid, profile.username, profile.email);
    }

    private void HandleOutbreakLogLogout() => OutbreakLog.TrackUserLogout();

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
                    PlayerPrefs.SetString(PrefLinkedPrimaryPrefix + gKey, primaryEmail);
                if (!string.IsNullOrEmpty(username) && !username.StartsWith("Agent_"))
                    PlayerPrefs.SetString(PrefLinkedUsernamePrefix + gKey, username);
            }
        }
        PlayerPrefs.Save();
    }

    private string ResolveUsernameForUser(FirebaseUser user, string fallback)
    {
        if (user != null)
        {
            if (!string.IsNullOrWhiteSpace(user.DisplayName) && !user.DisplayName.StartsWith("Agent_"))
                return user.DisplayName.Trim();

            foreach (var p in user.ProviderData)
            {
                if (p.ProviderId == "google.com" && !string.IsNullOrEmpty(p.Email))
                {
                    string mappedName = PlayerPrefs.GetString(PrefLinkedUsernamePrefix + p.Email.ToLower().Trim(), "");
                    if (!string.IsNullOrEmpty(mappedName)) return mappedName;
                }
            }
        }

        string savedNick = PlayerProfileManager.GetNickname();
        if (!string.IsNullOrEmpty(savedNick) && !savedNick.StartsWith("Agent_"))
            return savedNick;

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

    private static string FriendlyError(FirebaseException ex)
    {
        return ex.ErrorCode switch
        {
            (int)AuthError.WrongPassword        => "Incorrect password. Please try again.",
            (int)AuthError.UserNotFound         => "Account does not exist.",
            (int)AuthError.InvalidEmail         => "Invalid email address.",
            (int)AuthError.EmailAlreadyInUse    => "This username or email already exists. Please choose another.",
            (int)AuthError.WeakPassword         => "Password is too weak (minimum 6 characters).",
            (int)AuthError.TooManyRequests      => "Too many requests. Please try again later.",
            (int)AuthError.NetworkRequestFailed => "Network error. Please check your internet connection.",
            _                                   => $"Error: {ex.Message}"
        };
    }

    private static bool IsBannedErrorMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return false;
        return message.IndexOf("bị khóa", StringComparison.OrdinalIgnoreCase) >= 0
            || message.IndexOf("banned", StringComparison.OrdinalIgnoreCase) >= 0
            || message.IndexOf("locked", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
