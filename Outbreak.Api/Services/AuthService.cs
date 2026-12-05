using System.Net.Http.Json;
using System.Text.Json;
using FirebaseAdmin.Auth;
using Google.Cloud.Firestore;
using Outbreak.Api.DTOs.Auth;

namespace Outbreak.Api.Services;

/// <summary>
/// Thrown when a banned user attempts to authenticate or verify a session.
/// </summary>
public sealed class AccountBannedException : Exception
{
    public const string DefaultMessage = "Tài khoản này đã bị khóa.";

    public AccountBannedException(string? message = null)
        : base(string.IsNullOrWhiteSpace(message) ? DefaultMessage : message)
    {
    }
}

/// <summary>
/// Handles Firebase Authentication, Email OTP verification, Duplicate email checking,
/// Google Sign-In with account linking, direct Email/Password login, and Firestore user profile persistence.
/// </summary>
public class AuthService : IAuthService
{
    private readonly FirestoreDb _firestoreDb;
    private readonly IEmailService _emailService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;
    private readonly IHostEnvironment _env;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        FirestoreDb firestoreDb,
        IEmailService emailService,
        IHttpClientFactory httpClientFactory,
        IConfiguration config,
        IHostEnvironment env,
        ILogger<AuthService> logger)
    {
        _firestoreDb       = firestoreDb;
        _emailService      = emailService;
        _httpClientFactory = httpClientFactory;
        _config            = config;
        _env               = env;
        _logger            = logger;
    }

    // ══════════════════════════════════════════════════════════════════════
    // 1. DIRECT EMAIL + PASSWORD LOGIN (For Swagger / API / Web / Client)
    // ══════════════════════════════════════════════════════════════════════

    /// <inheritdoc/>
    public async Task<(bool Success, string Message, LoginResponse? Data)> LoginWithEmailPasswordAsync(LoginRequest request)
    {
        string email    = request.Email?.Trim() ?? "";
        string password = request.Password ?? "";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return (false, "Email và mật khẩu không được để trống.", null);

        string apiKey = _config["Firebase:ApiKey"] ?? Environment.GetEnvironmentVariable("FIREBASE_API_KEY") ?? "";
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogError("Firebase API Key is missing. Please configure Firebase:ApiKey or FIREBASE_API_KEY environment variable.");
            return (false, "Lỗi cấu hình hệ thống: Thiếu Firebase API Key.", null);
        }
        string url    = $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={apiKey}";

        var payload = new
        {
            email             = email,
            password          = password,
            returnSecureToken = true
        };

        try
        {
            var client   = _httpClientFactory.CreateClient();
            var response = await client.PostAsJsonAsync(url, payload);
            var content  = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Firebase signInWithPassword failed for {Email}: {Content}", email, content);
                string errorMsg = "Email hoặc mật khẩu không chính xác.";
                if (content.Contains("EMAIL_NOT_FOUND"))
                    errorMsg = "Tài khoản không tồn tại.";
                else if (content.Contains("INVALID_PASSWORD") || content.Contains("INVALID_LOGIN_CREDENTIALS"))
                    errorMsg = "Mật khẩu không chính xác.";
                else if (content.Contains("USER_DISABLED"))
                    errorMsg = "Tài khoản này đã bị khóa.";
                else if (content.Contains("TOO_MANY_ATTEMPTS_TRY_LATER"))
                    errorMsg = "Đăng nhập thất bại quá nhiều lần. Vui lòng thử lại sau.";

                return (false, errorMsg, null);
            }

            using var doc = JsonDocument.Parse(content);
            string idToken = doc.RootElement.GetProperty("idToken").GetString()!;

            // Ensure Firestore profile is synced
            UserProfileDto profile = await VerifyAndUpsertAsync(idToken);

            return (true, "Đăng nhập thành công!", new LoginResponse(idToken, profile));
        }
        catch (AccountBannedException ex)
        {
            _logger.LogWarning("Blocked login for banned account {Email}", email);
            return (false, ex.Message, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception during LoginWithEmailPasswordAsync for {Email}", email);
            return (false, "Không thể kết nối đến máy chủ xác thực. Vui lòng thử lại.", null);
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    // 2. VERIFY FIREBASE ID TOKEN (General)
    // ══════════════════════════════════════════════════════════════════════

    /// <inheritdoc/>
    public async Task<UserProfileDto> VerifyAndUpsertAsync(string idToken)
    {
        FirebaseToken decoded = await FirebaseAuth.DefaultInstance.VerifyIdTokenAsync(idToken);

        string uid         = decoded.Uid;
        string rawEmail    = decoded.Claims.TryGetValue("email", out var e) ? e?.ToString() ?? "" : "";
        string email       = AuthSecurityHelper.NormalizeEmail(rawEmail);
        string rawName     = decoded.Claims.TryGetValue("name", out var n) ? n?.ToString() ?? "" : "";
        string displayName = string.IsNullOrWhiteSpace(rawName) ? AuthSecurityHelper.DeriveUsername(email) : rawName.Trim();
        string photoUrl    = decoded.Claims.TryGetValue("picture", out var p) ? p?.ToString() ?? "" : "";
        string provider    = decoded.Claims.TryGetValue("firebase", out var fb) ? ParseProvider(fb) : "password";

        _logger.LogInformation("VerifyAndUpsert: uid={Uid}, email={Email}, provider={Provider}", uid, email, provider);

        string newSessionId = Guid.NewGuid().ToString("N");
        DocumentReference docRef = _firestoreDb.Collection("users").Document(uid);
        DocumentSnapshot  snap   = await docRef.GetSnapshotAsync();

        bool isNewUser;

        if (!snap.Exists)
        {
            isNewUser = true;
            var newUser = AuthSecurityHelper.CreateDefaultUserDocument(
                uid, displayName, email, photoUrl, newSessionId, provider);

            await docRef.SetAsync(newUser);
            _logger.LogInformation("Created new user profile uid={Uid} with sessionId={SessionId}", uid, newSessionId);
        }
        else
        {
            if (snap.TryGetValue<bool>("isBanned", out var isBanned) && isBanned)
            {
                _logger.LogWarning("VerifyAndUpsert blocked for banned user uid={Uid}", uid);
                throw new AccountBannedException();
            }

            isNewUser = false;
            await docRef.UpdateAsync(BuildSessionUpdate(newSessionId, photoUrl));
            _logger.LogInformation("Updated user uid={Uid} with new activeSessionId={SessionId}", uid, newSessionId);
        }

        DocumentSnapshot finalSnap = await docRef.GetSnapshotAsync();
        return await BuildUserProfileFromSnapshotAsync(finalSnap, uid, isNewUser, newSessionId);
    }

    // ══════════════════════════════════════════════════════════════════════
    // 3. GOOGLE SIGN-IN WITH ACCOUNT LINKING
    // ══════════════════════════════════════════════════════════════════════

    /// <inheritdoc/>
    public async Task<UserProfileDto> LoginWithGoogleAsync(string idToken)
    {
        VerifiedIdentity identity = await VerifyGoogleOrFirebaseTokenAsync(idToken);
        _logger.LogInformation("LoginWithGoogle: uid={Uid}, email={Email}", identity.Uid, identity.Email);

        string newSessionId = Guid.NewGuid().ToString("N");
        DocumentReference targetDocRef = _firestoreDb.Collection("users").Document(identity.Uid);
        DocumentSnapshot  directSnap   = await targetDocRef.GetSnapshotAsync();

        bool isNewUser = false;

        if (directSnap.Exists)
        {
            if (directSnap.TryGetValue<bool>("isBanned", out var directBanned) && directBanned)
            {
                _logger.LogWarning("LoginWithGoogle blocked for banned user uid={Uid}", identity.Uid);
                throw new AccountBannedException();
            }

            await targetDocRef.UpdateAsync(BuildSessionUpdate(newSessionId, identity.PhotoUrl));
        }
        else if (!string.IsNullOrEmpty(identity.Email) && identity.EmailVerified)
        {
            QuerySnapshot emailQuery = await _firestoreDb.Collection("users")
                .WhereEqualTo("email", identity.Email)
                .Limit(1)
                .GetSnapshotAsync();

            if (emailQuery.Count > 0)
            {
                DocumentSnapshot existingDoc = emailQuery.Documents[0];
                if (existingDoc.TryGetValue<bool>("isBanned", out var linkedBanned) && linkedBanned)
                {
                    _logger.LogWarning("LoginWithGoogle blocked for banned linked user doc={DocId}, email={Email}", existingDoc.Id, identity.Email);
                    throw new AccountBannedException();
                }

                targetDocRef = existingDoc.Reference;
                await targetDocRef.UpdateAsync(BuildSessionUpdate(newSessionId, identity.PhotoUrl, identity.Uid));
                _logger.LogInformation("Linked Google login for email={Email} to existing doc={DocId}", identity.Email, existingDoc.Id);
            }
            else
            {
                isNewUser = true;
                var newUser = AuthSecurityHelper.CreateDefaultUserDocument(
                    identity.Uid, identity.DisplayName, identity.Email, identity.PhotoUrl, newSessionId, "google.com");
                await targetDocRef.SetAsync(newUser);
                _logger.LogInformation("Created new Google user profile uid={Uid}", identity.Uid);
            }
        }
        else
        {
            isNewUser = true;
            var newUser = AuthSecurityHelper.CreateDefaultUserDocument(
                identity.Uid, identity.DisplayName, identity.Email, identity.PhotoUrl, newSessionId, "google.com");
            await targetDocRef.SetAsync(newUser);
        }

        DocumentSnapshot finalSnap = await targetDocRef.GetSnapshotAsync();
        return await BuildUserProfileFromSnapshotAsync(finalSnap, identity.Uid, isNewUser, newSessionId);
    }

    // ══════════════════════════════════════════════════════════════════════
    // 4. SEND REGISTRATION OTP (With Duplicate Email Checking)
    // ══════════════════════════════════════════════════════════════════════

    /// <inheritdoc/>
    public async Task<(bool Success, string Message)> SendRegistrationOtpAsync(string email, string? username)
    {
        email = AuthSecurityHelper.NormalizeEmail(email);

        if (!AuthSecurityHelper.IsValidEmail(email))
            return (false, "Địa chỉ email không hợp lệ.");

        var (usernameValid, usernameError) = AuthSecurityHelper.ValidateOptionalUsername(username);
        if (!usernameValid)
            return (false, usernameError);

        try
        {
            UserRecord authUser = await FirebaseAuth.DefaultInstance.GetUserByEmailAsync(email);
            if (authUser != null)
            {
                var provider = authUser.ProviderData?.FirstOrDefault()?.ProviderId ?? "password";
                if (provider == "google.com")
                    return (false, "Email này đã được liên kết với Google. Vui lòng đăng nhập bằng nút Google.");

                return (false, "Email này đã được đăng ký tài khoản. Vui lòng chuyển sang tab Đăng Nhập.");
            }
        }
        catch (FirebaseAuthException ex) when (ex.AuthErrorCode == AuthErrorCode.UserNotFound)
        {
            // Email not in Firebase Auth
        }

        QuerySnapshot firestoreUser = await _firestoreDb.Collection("users")
            .WhereEqualTo("email", email)
            .Limit(1)
            .GetSnapshotAsync();

        if (firestoreUser.Count > 0)
        {
            return (false, "Email này đã tồn tại trong hệ thống. Vui lòng sử dụng email khác hoặc đăng nhập.");
        }

        string docId = AuthSecurityHelper.GetEmailOtpDocId(email);
        DocumentReference otpDocRef = _firestoreDb.Collection("email_otps").Document(docId);
        DocumentSnapshot existingSnap = await otpDocRef.GetSnapshotAsync();
        if (existingSnap.Exists && existingSnap.TryGetValue<Timestamp>("createdAt", out var lastCreated))
        {
            var diff = DateTime.UtcNow - lastCreated.ToDateTime();
            if (diff < TimeSpan.FromSeconds(AuthSecurityHelper.OtpCooldownSeconds))
            {
                int waitSec = (int)Math.Ceiling(AuthSecurityHelper.OtpCooldownSeconds - diff.TotalSeconds);
                return (false, $"Vui lòng đợi thêm {waitSec} giây trước khi yêu cầu mã OTP mới.");
            }
        }

        string otpCode  = AuthSecurityHelper.GenerateOtp();
        string otpSalt  = AuthSecurityHelper.GenerateOtpSalt();
        string otpHash  = AuthSecurityHelper.HashOtp(otpCode, otpSalt);
        string safeUser = string.IsNullOrWhiteSpace(username) ? AuthSecurityHelper.DeriveUsername(email) : username.Trim();

        var otpData = new Dictionary<string, object>
        {
            ["email"]          = email,
            ["otpHash"]        = otpHash,
            ["otpSalt"]        = otpSalt,
            ["failedAttempts"] = 0,
            ["username"]       = safeUser,
            ["createdAt"]      = Timestamp.GetCurrentTimestamp(),
            ["expiresAt"]      = Timestamp.FromDateTime(DateTime.UtcNow.AddMinutes(AuthSecurityHelper.OtpExpiryMinutes)),
            ["isUsed"]         = false
        };

        await otpDocRef.SetAsync(otpData);

        bool emailSent = await _emailService.SendOtpEmailAsync(email, otpCode, safeUser);
        if (!emailSent)
        {
            try { await otpDocRef.DeleteAsync(); } catch { /* best-effort cleanup */ }
            return (false, "Không thể gửi email xác thực OTP. Vui lòng thử lại sau.");
        }

        return (true, _env.IsDevelopment()
            ? "Mã xác thực OTP đã được gửi đến email của bạn. Vui lòng kiểm tra hộp thư (hoặc console)."
            : "Mã xác thực OTP đã được gửi đến email của bạn. Vui lòng kiểm tra hộp thư.");
    }

    // ══════════════════════════════════════════════════════════════════════
    // 5. CONFIRM REGISTRATION WITH OTP
    // ══════════════════════════════════════════════════════════════════════

    /// <inheritdoc/>
    public async Task<(bool Success, string Message, UserProfileDto? Profile)> ConfirmRegistrationAsync(RegisterConfirmRequest request)
    {
        string email = AuthSecurityHelper.NormalizeEmail(request.Email);
        string otp   = (request.Otp ?? string.Empty).Trim();

        if (!AuthSecurityHelper.IsValidEmail(email))
            return (false, "Địa chỉ email không hợp lệ.", null);

        var (passwordValid, passwordError) = AuthSecurityHelper.ValidatePassword(request.Password);
        if (!passwordValid)
            return (false, passwordError, null);

        var (usernameValid, usernameError) = AuthSecurityHelper.ValidateOptionalUsername(request.Username);
        if (!usernameValid)
            return (false, usernameError, null);

        if (!AuthSecurityHelper.IsValidOtpFormat(otp))
            return (false, "Mã OTP phải gồm 6 chữ số.", null);

        string docId = AuthSecurityHelper.GetEmailOtpDocId(email);
        DocumentReference otpRef = _firestoreDb.Collection("email_otps").Document(docId);

        var (otpClaimed, otpError) = await TryClaimOtpAsync(otpRef, otp);
        if (!otpClaimed)
            return (false, otpError, null);

        // Re-check Firestore for duplicate email (guards against race with Google sign-in between OTP send & confirm)
        QuerySnapshot existingEmailSnap = await _firestoreDb.Collection("users")
            .WhereEqualTo("email", email)
            .Limit(1)
            .GetSnapshotAsync();
        if (existingEmailSnap.Count > 0)
        {
            return (false, "Email này đã tồn tại trong hệ thống. Vui lòng sử dụng email khác hoặc đăng nhập.", null);
        }

        string displayName = string.IsNullOrWhiteSpace(request.Username)
            ? AuthSecurityHelper.DeriveUsername(email)
            : request.Username.Trim();

        UserRecord userRecord;
        try
        {
            var userRecordArgs = new UserRecordArgs
            {
                Email         = email,
                Password      = request.Password,
                DisplayName   = displayName,
                EmailVerified = true
            };
            userRecord = await FirebaseAuth.DefaultInstance.CreateUserAsync(userRecordArgs);
            _logger.LogInformation("Created Firebase Auth account: uid={Uid}, email={Email}", userRecord.Uid, email);
        }
        catch (FirebaseAuthException ex)
        {
            _logger.LogError(ex, "Failed to create Firebase Auth user for {Email} (Code={Code})", email, ex.AuthErrorCode);
            if (ex.AuthErrorCode != AuthErrorCode.EmailAlreadyExists)
            {
                await TryReleaseOtpClaimAsync(otpRef);
            }
            return (false, AuthSecurityHelper.MapFirebaseAuthError(ex), null);
        }

        string newSessionId = Guid.NewGuid().ToString("N");
        var newUser = AuthSecurityHelper.CreateDefaultUserDocument(
            userRecord.Uid, displayName, email, null, newSessionId, "password");

        try
        {
            await _firestoreDb.Collection("users").Document(userRecord.Uid).SetAsync(newUser);
            _logger.LogInformation("Created Firestore user profile uid={Uid}", userRecord.Uid);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Firestore profile creation failed for uid={Uid}; rolling back Firebase Auth account.", userRecord.Uid);
            try
            {
                await FirebaseAuth.DefaultInstance.DeleteUserAsync(userRecord.Uid);
            }
            catch (Exception rollbackEx)
            {
                _logger.LogCritical(rollbackEx, "Failed to roll back orphaned Firebase Auth account uid={Uid}", userRecord.Uid);
            }
            await TryReleaseOtpClaimAsync(otpRef);
            return (false, "Không thể khởi tạo hồ sơ người dùng. Vui lòng thử lại.", null);
        }

        await SyncRoleCustomClaimAsync(userRecord.Uid, "Player");

        var profile = new UserProfileDto(
            userRecord.Uid,
            displayName,
            email,
            (string)newUser["avatarUrl"],
            true,
            newSessionId,
            "Player",
            false,
            1000,
            new List<int> { 0 }
        );

        return (true, "Đăng ký tài khoản thành công!", profile);
    }

    // ══════════════════════════════════════════════════════════════════════
    // 6. VALIDATE SESSION (Single Device Enforcement)
    // ══════════════════════════════════════════════════════════════════════

    /// <inheritdoc/>
    public async Task<ValidateSessionResponse> ValidateSessionAsync(ValidateSessionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Uid) || string.IsNullOrWhiteSpace(request.SessionId))
            return new ValidateSessionResponse(false, "UID hoặc SessionId không hợp lệ.");

        try
        {
            DocumentReference docRef = _firestoreDb.Collection("users").Document(request.Uid);
            DocumentSnapshot snap = await docRef.GetSnapshotAsync();

            if (!snap.Exists)
                return new ValidateSessionResponse(false, "Người dùng không tồn tại.");

            if (snap.TryGetValue<bool>("isBanned", out var isBanned) && isBanned)
            {
                _logger.LogWarning("Session validation rejected for banned user uid={Uid}", request.Uid);
                return new ValidateSessionResponse(false, "Tài khoản của bạn đã bị khóa.", "banned");
            }

            if (!snap.TryGetValue<string>("activeSessionId", out var currentSessionId))
            {
                // If not set yet, consider valid and update it
                await docRef.UpdateAsync("activeSessionId", request.SessionId);
                return new ValidateSessionResponse(true, "Session valid.");
            }

            if (string.Equals(currentSessionId, request.SessionId, StringComparison.Ordinal))
            {
                return new ValidateSessionResponse(true, "Session valid.");
            }

            _logger.LogWarning("Session mismatch for uid={Uid}. Incoming={Incoming}, Current={Current}", 
                request.Uid, request.SessionId, currentSessionId);
            return new ValidateSessionResponse(false, "Tài khoản của bạn đã được đăng nhập từ một thiết bị khác.", "session_mismatch");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating session for uid={Uid}", request.Uid);
            return new ValidateSessionResponse(false, "Lỗi kiểm tra phiên đăng nhập.");
        }
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private sealed record VerifiedIdentity(string Uid, string Email, string DisplayName, string PhotoUrl, bool EmailVerified);

    private static Dictionary<string, object> BuildSessionUpdate(string sessionId, string photoUrl, string? linkedGoogleUid = null)
    {
        var updates = new Dictionary<string, object>
        {
            ["lastLoginAt"]     = Timestamp.GetCurrentTimestamp(),
            ["activeSessionId"] = sessionId,
        };
        if (!string.IsNullOrEmpty(linkedGoogleUid))
            updates["linkedGoogleUid"] = linkedGoogleUid;
        if (!string.IsNullOrEmpty(photoUrl))
            updates["avatarUrl"] = photoUrl;
        return updates;
    }

    private async Task<UserProfileDto> BuildUserProfileFromSnapshotAsync(
        DocumentSnapshot snap,
        string claimUid,
        bool isNewUser,
        string sessionId)
    {
        string role = snap.TryGetValue<string>("role", out var r) && !string.IsNullOrWhiteSpace(r) ? r : "Player";
        bool isBanned = snap.TryGetValue<bool>("isBanned", out var b) && b;
        int coins = snap.TryGetValue<int>("coins", out var c) ? c : 1000;
        List<int> unlockedMaps = snap.TryGetValue<List<int>>("unlockedMaps", out var um) && um != null
            ? um
            : new List<int> { 0 };

        string email = snap.TryGetValue<string>("email", out var em) ? em ?? "" : "";
        await SyncRoleCustomClaimAsync(claimUid, role, email);

        return new UserProfileDto(
            snap.GetValue<string>("uid"),
            snap.GetValue<string>("username"),
            snap.GetValue<string>("email"),
            snap.GetValue<string>("avatarUrl"),
            isNewUser,
            sessionId,
            role,
            isBanned,
            coins,
            unlockedMaps
        );
    }

    private async Task<VerifiedIdentity> VerifyGoogleOrFirebaseTokenAsync(string idToken)
    {
        string? configuredClientIds = _config["Google:ClientId"] ?? Environment.GetEnvironmentVariable("GOOGLE_CLIENT_ID");
        string[] allowedAudiences = string.IsNullOrWhiteSpace(configuredClientIds)
            ? Array.Empty<string>()
            : configuredClientIds.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (allowedAudiences.Length > 0)
        {
            try
            {
                var settings = new Google.Apis.Auth.GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = allowedAudiences
                };
                var payload = await Google.Apis.Auth.GoogleJsonWebSignature.ValidateAsync(idToken, settings);
                string email = AuthSecurityHelper.NormalizeEmail(payload.Email);
                string displayName = string.IsNullOrWhiteSpace(payload.Name)
                    ? AuthSecurityHelper.DeriveUsername(email)
                    : payload.Name.Trim();

                _logger.LogInformation("Validated Google OpenID Connect Token: email={Email}, verified={Verified}", email, payload.EmailVerified);
                return new VerifiedIdentity(payload.Subject, email, displayName, payload.Picture ?? "", payload.EmailVerified);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("GoogleJsonWebSignature validation failed ({Msg}), attempting Firebase Token verification...", ex.Message);
            }
        }
        else
        {
            _logger.LogWarning("Google:ClientId / GOOGLE_CLIENT_ID is not configured; skipping direct Google OIDC validation and using Firebase ID Token verification.");
        }

        FirebaseToken decoded = await FirebaseAuth.DefaultInstance.VerifyIdTokenAsync(idToken);
        string rawEmail = decoded.Claims.TryGetValue("email", out var e) ? e?.ToString() ?? "" : "";
        string normalizedEmail = AuthSecurityHelper.NormalizeEmail(rawEmail);
        string rawName = decoded.Claims.TryGetValue("name", out var n) ? n?.ToString() ?? "" : "";
        string resolvedName = string.IsNullOrWhiteSpace(rawName)
            ? AuthSecurityHelper.DeriveUsername(normalizedEmail)
            : rawName.Trim();
        string photoUrl = decoded.Claims.TryGetValue("picture", out var p) ? p?.ToString() ?? "" : "";
        bool emailVerified = decoded.Claims.TryGetValue("email_verified", out var ev)
            && (ev is bool evBool ? evBool : bool.TryParse(ev?.ToString(), out var parsedEv) && parsedEv);

        return new VerifiedIdentity(decoded.Uid, normalizedEmail, resolvedName, photoUrl, emailVerified);
    }

    private Task<(bool Claimed, string Error)> TryClaimOtpAsync(DocumentReference otpRef, string otp)
    {
        return _firestoreDb.RunTransactionAsync(async transaction =>
        {
            DocumentSnapshot otpSnap = await transaction.GetSnapshotAsync(otpRef);
            if (!otpSnap.Exists)
                return (Claimed: false, Error: "Không tìm thấy yêu cầu OTP cho email này. Vui lòng bấm 'Gửi mã OTP' trước.");

            bool isUsed = otpSnap.TryGetValue<bool>("isUsed", out var u) && u;
            if (isUsed)
                return (Claimed: false, Error: "Mã OTP này đã được sử dụng. Vui lòng yêu cầu mã mới.");

            int failedAttempts = otpSnap.TryGetValue<int>("failedAttempts", out var fa) ? fa : 0;
            if (failedAttempts >= AuthSecurityHelper.MaxOtpFailedAttempts)
                return (Claimed: false, Error: "Bạn đã nhập sai mã OTP quá nhiều lần. Vui lòng yêu cầu mã OTP mới.");

            Timestamp expiresAt = otpSnap.GetValue<Timestamp>("expiresAt");
            if (DateTime.UtcNow > expiresAt.ToDateTime())
                return (Claimed: false, Error: "Mã OTP đã hết hạn (quá 5 phút). Vui lòng gửi lại mã OTP mới.");

            string? savedHash = otpSnap.TryGetValue<string>("otpHash", out var h) ? h : null;
            string? savedSalt = otpSnap.TryGetValue<string>("otpSalt", out var s) ? s : null;

            if (!AuthSecurityHelper.VerifyOtpHash(otp, savedSalt, savedHash))
            {
                int nextAttempts = failedAttempts + 1;
                var failUpdate = new Dictionary<string, object> { ["failedAttempts"] = nextAttempts };
                if (nextAttempts >= AuthSecurityHelper.MaxOtpFailedAttempts)
                    failUpdate["isUsed"] = true;

                transaction.Update(otpRef, failUpdate);
                return nextAttempts >= AuthSecurityHelper.MaxOtpFailedAttempts
                    ? (Claimed: false, Error: "Bạn đã nhập sai mã OTP quá nhiều lần. Vui lòng yêu cầu mã OTP mới.")
                    : (Claimed: false, Error: "Mã OTP không chính xác. Vui lòng kiểm tra lại.");
            }

            transaction.Update(otpRef, new Dictionary<string, object> { ["isUsed"] = true });
            return (Claimed: true, Error: string.Empty);
        });
    }

    private async Task SyncRoleCustomClaimAsync(string uid, string role, string? fallbackEmail = null)
    {
        var claims = new Dictionary<string, object> { { "role", role.ToLowerInvariant() } };
        try
        {
            await FirebaseAuth.DefaultInstance.SetCustomUserClaimsAsync(uid, claims);
        }
        catch (FirebaseAuthException ex) when (ex.AuthErrorCode == AuthErrorCode.UserNotFound && !string.IsNullOrWhiteSpace(fallbackEmail))
        {
            try
            {
                UserRecord authUser = await FirebaseAuth.DefaultInstance.GetUserByEmailAsync(fallbackEmail);
                await FirebaseAuth.DefaultInstance.SetCustomUserClaimsAsync(authUser.Uid, claims);
                _logger.LogInformation("Synced Firebase custom claim role={Role} via email fallback for email={Email} (firebaseUid={FirebaseUid})",
                    role, fallbackEmail, authUser.Uid);
            }
            catch (Exception fallbackEx)
            {
                _logger.LogWarning("Failed to sync Firebase custom claim for uid={Uid} (and email fallback={Email}): {Message}",
                    uid, fallbackEmail, fallbackEx.Message);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Failed to sync Firebase custom claim for uid={Uid}: {Message}", uid, ex.Message);
        }
    }

    private async Task TryReleaseOtpClaimAsync(DocumentReference otpRef)
    {
        try
        {
            await otpRef.UpdateAsync(new Dictionary<string, object> { ["isUsed"] = false });
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Failed to release OTP claim on rollback: {Message}", ex.Message);
        }
    }

    private static string ParseProvider(object firebaseClaim)
    {
        try
        {
            var json = JsonSerializer.Serialize(firebaseClaim);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("sign_in_provider", out var sip))
                return sip.GetString() ?? "password";
        }
        catch { /* ignore parse errors */ }

        return "password";
    }
}
