using System.Net.Http.Json;
using System.Text.Json;
using FirebaseAdmin.Auth;
using Google.Cloud.Firestore;
using Outbreak.Api.DTOs.Auth;
using Outbreak.Api.Services.Session;

namespace Outbreak.Api.Services;

public sealed class AccountBannedException : Exception
{
    public const string DefaultMessage = "Tài khoản này đã bị khóa.";

    public AccountBannedException(string? message = null)
        : base(string.IsNullOrWhiteSpace(message) ? DefaultMessage : message)
    {
    }
}

public class AuthService : IAuthService
{
    private readonly FirestoreDb _firestoreDb;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;
    private readonly ISessionCache _sessionCache;
    private readonly ISessionConnectionManager _sessionConnections;
    private readonly IEmailService _emailService;
    private readonly IOtpStore _otpStore;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        FirestoreDb firestoreDb,
        IHttpClientFactory httpClientFactory,
        IConfiguration config,
        ISessionCache sessionCache,
        ISessionConnectionManager sessionConnections,
        IEmailService emailService,
        IOtpStore otpStore,
        ILogger<AuthService> logger)
    {
        _firestoreDb        = firestoreDb;
        _httpClientFactory  = httpClientFactory;
        _config             = config;
        _sessionCache       = sessionCache;
        _sessionConnections = sessionConnections;
        _emailService       = emailService;
        _otpStore           = otpStore;
        _logger             = logger;
    }

    public async Task<(bool Success, string Message)> SendRegisterOtpAsync(RegisterSendOtpRequest request)
    {
        string email = AuthSecurityHelper.NormalizeEmail(request.Email);
        if (!AuthSecurityHelper.IsValidEmail(email))
            return (false, "Địa chỉ email không hợp lệ.");

        var (usernameValid, usernameError) = AuthSecurityHelper.ValidateOptionalUsername(request.Username);
        if (!usernameValid)
            return (false, usernameError);

        if (!string.IsNullOrWhiteSpace(request.Username)
            && !await UsernameReservation.IsAvailableAsync(_firestoreDb, request.Username))
            return (false, UsernameReservation.DuplicateMessage);

        try
        {
            await FirebaseAuth.DefaultInstance.GetUserByEmailAsync(email);
            return (false, "Email này đã được đăng ký tài khoản. Vui lòng chuyển sang tab Đăng Nhập.");
        }
        catch (FirebaseAuthException ex) when (ex.AuthErrorCode == AuthErrorCode.UserNotFound)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking existing Firebase user for {Email}", email);
            return (false, "Không thể kiểm tra thông tin email. Vui lòng thử lại sau.");
        }

        OtpIssueResult issue = _otpStore.IssueOtp(email, OtpPurpose.Register);
        if (!issue.Success || string.IsNullOrEmpty(issue.Otp))
            return (false, issue.ErrorMessage);

        bool sent = await _emailService.SendOtpEmailAsync(email, issue.Otp, OtpPurpose.Register, request.Username);
        if (!sent)
        {
            _otpStore.Remove(email, OtpPurpose.Register);
            return (false, "Không thể gửi email xác thực OTP. Vui lòng thử lại sau.");
        }

        return (true, "Mã OTP đã được gửi đến email của bạn. Vui lòng kiểm tra hộp thư.");
    }

    public async Task<(bool Success, string Message, LoginResponse? Data)> ConfirmRegisterAsync(RegisterConfirmRequest request)
    {
        string email = AuthSecurityHelper.NormalizeEmail(request.Email);
        if (!AuthSecurityHelper.IsValidEmail(email))
            return (false, "Địa chỉ email không hợp lệ.", null);

        var (usernameValid, usernameError) = AuthSecurityHelper.ValidateOptionalUsername(request.Username);
        if (!usernameValid)
            return (false, usernameError, null);

        var (passwordValid, passwordError) = AuthSecurityHelper.ValidatePassword(request.Password);
        if (!passwordValid)
            return (false, passwordError, null);

        string otp = (request.Otp ?? string.Empty).Trim();
        if (!AuthSecurityHelper.IsValidOtpFormat(otp))
            return (false, "Mã OTP phải gồm 6 chữ số.", null);

        string requestedUsername = AuthSecurityHelper.NormalizeUsername(request.Username);
        bool hasRequestedUsername = !string.IsNullOrEmpty(requestedUsername);
        if (hasRequestedUsername && !await UsernameReservation.IsAvailableAsync(_firestoreDb, requestedUsername))
            return (false, UsernameReservation.DuplicateMessage, null);

        OtpVerificationResult verification = _otpStore.VerifyAndConsume(email, OtpPurpose.Register, otp);
        if (!verification.Success)
            return (false, verification.ErrorMessage, null);

        string displayName = hasRequestedUsername
            ? requestedUsername
            : AuthSecurityHelper.SanitizeUsernameSeed(email);

        string? reservedUid = null;
        try
        {
            UserRecord createdUser = await FirebaseAuth.DefaultInstance.CreateUserAsync(new UserRecordArgs
            {
                Email = email,
                Password = request.Password,
                DisplayName = displayName,
                EmailVerified = true
            });

            string uid = createdUser.Uid;
            reservedUid = uid;

            if (hasRequestedUsername)
            {
                if (!await UsernameReservation.TryReserveAsync(_firestoreDb, uid, displayName))
                {
                    try { await FirebaseAuth.DefaultInstance.DeleteUserAsync(uid); } catch { }
                    return (false, UsernameReservation.DuplicateMessage, null);
                }
            }
            else
            {
                displayName = await UsernameReservation.ReserveUniqueFromSeedAsync(_firestoreDb, uid, email);
                try { await FirebaseAuth.DefaultInstance.UpdateUserAsync(new UserRecordArgs { Uid = uid, DisplayName = displayName }); } catch { }
            }

            string sessionId = Guid.NewGuid().ToString("N");
            var newUserDoc = AuthSecurityHelper.CreateDefaultUserDocument(
                uid, displayName, email, null, sessionId, "password");

            DocumentReference docRef = _firestoreDb.Collection("users").Document(uid);
            await docRef.SetAsync(newUserDoc);
            await SyncRoleCustomClaimAsync(uid, "Player", email);

            var profile = new UserProfileDto(
                uid,
                displayName,
                email,
                (string)newUserDoc["avatarUrl"],
                true,
                sessionId,
                "Player",
                false,
                0,
                new List<int> { 0 },
                new List<string> { "kane" });

            _logger.LogInformation("Registered new user uid={Uid}, email={Email}", uid, email);

            var loginResult = await LoginWithEmailPasswordAsync(new LoginRequest(email, request.Password));
            LoginResponse response = loginResult.Success && loginResult.Data != null
                ? loginResult.Data
                : new LoginResponse(string.Empty, profile);

            return (true, "Đăng ký tài khoản thành công!", response);
        }
        catch (FirebaseAuthException ex)
        {
            _logger.LogWarning("Firebase CreateUserAsync failed for {Email}: {Code}", email, ex.AuthErrorCode);
            return (false, AuthSecurityHelper.MapFirebaseAuthError(ex), null);
        }
        catch (Exception ex)
        {
            if (reservedUid != null)
            {
                try { await UsernameReservation.ReleaseAsync(_firestoreDb, reservedUid, displayName); } catch { }
                try { await FirebaseAuth.DefaultInstance.DeleteUserAsync(reservedUid); } catch { }
            }
            _logger.LogError(ex, "Unexpected error during ConfirmRegisterAsync for {Email}", email);
            return (false, "Đăng ký tài khoản thất bại. Vui lòng thử lại sau.", null);
        }
    }

    public async Task<(bool Success, string Message)> SendForgotPasswordOtpAsync(ForgotPasswordSendOtpRequest request)
    {
        string email = AuthSecurityHelper.NormalizeEmail(request.Email);
        if (!AuthSecurityHelper.IsValidEmail(email))
            return (false, "Địa chỉ email không hợp lệ.");

        UserRecord userRecord;
        try
        {
            userRecord = await FirebaseAuth.DefaultInstance.GetUserByEmailAsync(email);
        }
        catch (FirebaseAuthException ex) when (ex.AuthErrorCode == AuthErrorCode.UserNotFound)
        {
            return (false, "Tài khoản với email này không tồn tại.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error looking up Firebase user for forgot-password {Email}", email);
            return (false, "Không thể kiểm tra thông tin tài khoản. Vui lòng thử lại sau.");
        }

        if (await IsAccountBannedAsync(userRecord))
        {
            _logger.LogWarning("Forgot-password OTP blocked for banned user uid={Uid}", userRecord.Uid);
            return (false, AccountBannedException.DefaultMessage);
        }

        OtpIssueResult issue = _otpStore.IssueOtp(email, OtpPurpose.ResetPassword);
        if (!issue.Success || string.IsNullOrEmpty(issue.Otp))
            return (false, issue.ErrorMessage);

        bool sent = await _emailService.SendOtpEmailAsync(email, issue.Otp, OtpPurpose.ResetPassword, userRecord.DisplayName);
        if (!sent)
        {
            _otpStore.Remove(email, OtpPurpose.ResetPassword);
            return (false, "Không thể gửi email xác thực OTP. Vui lòng thử lại sau.");
        }

        return (true, "Mã OTP đặt lại mật khẩu đã được gửi đến email của bạn.");
    }

    public async Task<(bool Success, string Message)> ConfirmForgotPasswordAsync(ForgotPasswordConfirmRequest request)
    {
        string email = AuthSecurityHelper.NormalizeEmail(request.Email);
        if (!AuthSecurityHelper.IsValidEmail(email))
            return (false, "Địa chỉ email không hợp lệ.");

        var (passwordValid, passwordError) = AuthSecurityHelper.ValidatePassword(request.NewPassword);
        if (!passwordValid)
            return (false, passwordError);

        string otp = (request.Otp ?? string.Empty).Trim();
        if (!AuthSecurityHelper.IsValidOtpFormat(otp))
            return (false, "Mã OTP phải gồm 6 chữ số.");

        UserRecord userRecord;
        try
        {
            userRecord = await FirebaseAuth.DefaultInstance.GetUserByEmailAsync(email);
        }
        catch (FirebaseAuthException ex) when (ex.AuthErrorCode == AuthErrorCode.UserNotFound)
        {
            return (false, "Tài khoản với email này không tồn tại.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error looking up Firebase user for password reset {Email}", email);
            return (false, "Không thể kiểm tra thông tin tài khoản. Vui lòng thử lại sau.");
        }

        if (await IsAccountBannedAsync(userRecord))
        {
            _logger.LogWarning("Forgot-password confirm blocked for banned user uid={Uid}", userRecord.Uid);
            return (false, AccountBannedException.DefaultMessage);
        }

        OtpVerificationResult verification = _otpStore.VerifyAndConsume(email, OtpPurpose.ResetPassword, otp);
        if (!verification.Success)
            return (false, verification.ErrorMessage);

        try
        {
            await FirebaseAuth.DefaultInstance.UpdateUserAsync(new UserRecordArgs
            {
                Uid = userRecord.Uid,
                Password = request.NewPassword
            });

            _logger.LogInformation("Password reset completed for uid={Uid}, email={Email}", userRecord.Uid, email);
            return (true, "Đặt lại mật khẩu thành công! Bạn có thể đăng nhập bằng mật khẩu mới.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update password in Firebase for uid={Uid}", userRecord.Uid);
            return (false, "Đặt lại mật khẩu thất bại. Vui lòng thử lại sau.");
        }
    }

    private async Task<bool> IsAccountBannedAsync(UserRecord userRecord)
    {
        if (userRecord.Disabled)
            return true;

        DocumentSnapshot snap = await _firestoreDb.Collection("users").Document(userRecord.Uid).GetSnapshotAsync();
        return snap.Exists && snap.TryGetValue<bool>("isBanned", out var isBanned) && isBanned;
    }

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
            string uniqueName = await UsernameReservation.ReserveUniqueFromSeedAsync(
                _firestoreDb, uid, !string.IsNullOrWhiteSpace(displayName) ? displayName : email);
            var newUser = AuthSecurityHelper.CreateDefaultUserDocument(
                uid, uniqueName, email, photoUrl, newSessionId, provider);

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
            await docRef.UpdateAsync(BuildSessionUpdate(uid, newSessionId, photoUrl));
            _logger.LogInformation("Updated user uid={Uid} with new activeSessionId={SessionId}", uid, newSessionId);
        }

        _sessionCache.Set(uid, new UserSessionState(newSessionId, false));
        await _sessionConnections.KickAsync(
            uid,
            "session_mismatch",
            "Tài khoản của bạn đã được đăng nhập từ một thiết bị khác.");

        DocumentSnapshot finalSnap = await docRef.GetSnapshotAsync();
        return await BuildUserProfileFromSnapshotAsync(finalSnap, uid, isNewUser, newSessionId);
    }

    public async Task<UserProfileDto> LoginWithGoogleAsync(string idToken)
    {
        VerifiedIdentity identity = await VerifyGoogleOrFirebaseTokenAsync(idToken);
        _logger.LogInformation("LoginWithGoogle: uid={Uid}, email={Email}", identity.Uid, identity.Email);

        string newSessionId = Guid.NewGuid().ToString("N");
        // Canonical resolution order:
        // 1) Direct doc users/{googleUid}
        // 2) Existing doc previously linked via linkedGoogleUid == googleUid
        // 3) Existing doc matching verified email (writes linkedGoogleUid = googleUid)
        // 4) Create new doc users/{googleUid}
        DocumentReference targetDocRef = _firestoreDb.Collection(UserIdentityResolver.UsersCollection).Document(identity.Uid);
        DocumentSnapshot? existingSnap = await targetDocRef.GetSnapshotAsync();
        if (!existingSnap.Exists)
            existingSnap = await UserIdentityResolver.FindLinkedUserSnapshotAsync(_firestoreDb, identity.Uid);

        bool isNewUser = false;
        string? newLinkedGoogleUid = null;

        if (existingSnap is { Exists: true })
        {
            if (existingSnap.TryGetValue<bool>("isBanned", out var existingBanned) && existingBanned)
            {
                _logger.LogWarning("LoginWithGoogle blocked for banned user doc={DocId}, googleUid={Uid}", existingSnap.Id, identity.Uid);
                throw new AccountBannedException();
            }

            targetDocRef = existingSnap.Reference;
            await targetDocRef.UpdateAsync(BuildSessionUpdate(existingSnap.Id, newSessionId, identity.PhotoUrl));
        }
        else if (!string.IsNullOrEmpty(identity.Email) && identity.EmailVerified)
        {
            QuerySnapshot emailQuery = await _firestoreDb.Collection(UserIdentityResolver.UsersCollection)
                .WhereEqualTo("email", identity.Email)
                .Limit(1)
                .GetSnapshotAsync();

            if (emailQuery.Count > 0)
            {
                DocumentSnapshot emailDoc = emailQuery.Documents[0];
                if (emailDoc.TryGetValue<bool>("isBanned", out var linkedBanned) && linkedBanned)
                {
                    _logger.LogWarning("LoginWithGoogle blocked for banned linked user doc={DocId}, email={Email}", emailDoc.Id, identity.Email);
                    throw new AccountBannedException();
                }

                targetDocRef = emailDoc.Reference;
                newLinkedGoogleUid = string.Equals(emailDoc.Id, identity.Uid, StringComparison.Ordinal) ? null : identity.Uid;
                await targetDocRef.UpdateAsync(BuildSessionUpdate(emailDoc.Id, newSessionId, identity.PhotoUrl, newLinkedGoogleUid));
                if (newLinkedGoogleUid != null)
                    UserIdentityResolver.CacheLink(newLinkedGoogleUid, emailDoc.Id);
                _logger.LogInformation("Linked Google login googleUid={GoogleUid} to primary uid={PrimaryUid} (email={Email})",
                    identity.Uid, emailDoc.Id, identity.Email);
            }
            else
            {
                isNewUser = true;
                string uniqueName = await UsernameReservation.ReserveUniqueFromSeedAsync(
                    _firestoreDb, identity.Uid, !string.IsNullOrWhiteSpace(identity.DisplayName) ? identity.DisplayName : identity.Email);
                var newUser = AuthSecurityHelper.CreateDefaultUserDocument(
                    identity.Uid, uniqueName, identity.Email, identity.PhotoUrl, newSessionId, "google.com");
                await targetDocRef.SetAsync(newUser);
                _logger.LogInformation("Created new Google user profile uid={Uid}", identity.Uid);
            }
        }
        else
        {
            isNewUser = true;
            string uniqueName = await UsernameReservation.ReserveUniqueFromSeedAsync(
                _firestoreDb, identity.Uid, !string.IsNullOrWhiteSpace(identity.DisplayName) ? identity.DisplayName : identity.Email);
            var newUser = AuthSecurityHelper.CreateDefaultUserDocument(
                identity.Uid, uniqueName, identity.Email, identity.PhotoUrl, newSessionId, "google.com");
            await targetDocRef.SetAsync(newUser);
        }

        string resolvedUid = targetDocRef.Id;
        _sessionCache.Set(resolvedUid, new UserSessionState(newSessionId, false));
        await _sessionConnections.KickAsync(
            resolvedUid,
            "session_mismatch",
            "Tài khoản của bạn đã được đăng nhập từ một thiết bị khác.");

        DocumentSnapshot finalSnap = await targetDocRef.GetSnapshotAsync();
        return await BuildUserProfileFromSnapshotAsync(finalSnap, identity.Uid, isNewUser, newSessionId);
    }

    public async Task<UserProfileDto?> GetProfileAsync(string uid)
    {
        if (string.IsNullOrWhiteSpace(uid)) return null;
        DocumentReference userRef = await UserIdentityResolver.ResolveUserDocRefAsync(_firestoreDb, uid);
        DocumentSnapshot snap = await userRef.GetSnapshotAsync();
        if (!snap.Exists) return null;

        string sessionId = snap.TryGetValue<string>("activeSessionId", out var sid) ? sid ?? "" : "";
        return await BuildUserProfileFromSnapshotAsync(snap, snap.Id, isNewUser: false, sessionId);
    }

    public async Task<(bool Success, int StatusCode, string Message, string? Username)> UpdateUsernameAsync(string uid, string? username)
    {
        var (valid, err) = AuthSecurityHelper.ValidateUsername(username, required: true);
        if (!valid) return (false, StatusCodes.Status400BadRequest, err, null);

        string normalized = AuthSecurityHelper.NormalizeUsername(username);
        DocumentReference userRef = await UserIdentityResolver.ResolveUserDocRefAsync(_firestoreDb, uid);
        DocumentSnapshot snap = await userRef.GetSnapshotAsync();
        if (!snap.Exists) return (false, StatusCodes.Status404NotFound, "Không tìm thấy tài khoản.", null);

        string oldUsername = snap.TryGetValue<string>("username", out var oldU) ? oldU ?? "" : "";
        if (!await UsernameReservation.TryReserveAsync(_firestoreDb, userRef.Id, normalized, oldUsername))
            return (false, StatusCodes.Status409Conflict, UsernameReservation.DuplicateMessage, null);

        await userRef.UpdateAsync(new Dictionary<string, object>
        {
            ["username"] = normalized,
            ["usernameLower"] = AuthSecurityHelper.ToUsernameKey(normalized),
            ["updatedAt"] = Timestamp.GetCurrentTimestamp()
        });

        try { await FirebaseAuth.DefaultInstance.UpdateUserAsync(new UserRecordArgs { Uid = userRef.Id, DisplayName = normalized }); }
        catch { }

        return (true, StatusCodes.Status200OK, "Cập nhật tên hiển thị thành công.", normalized);
    }

    private sealed record VerifiedIdentity(string Uid, string Email, string DisplayName, string PhotoUrl, bool EmailVerified);

    private static Dictionary<string, object> BuildSessionUpdate(string primaryUid, string sessionId, string photoUrl, string? linkedGoogleUid = null)
    {
        var updates = new Dictionary<string, object>
        {
            [UserIdentityResolver.UidField] = primaryUid,
            ["lastLoginAt"]                = Timestamp.GetCurrentTimestamp(),
            ["activeSessionId"]            = sessionId,
        };
        if (!string.IsNullOrEmpty(linkedGoogleUid) && !string.Equals(linkedGoogleUid, primaryUid, StringComparison.Ordinal))
            updates[UserIdentityResolver.LinkedGoogleUidField] = linkedGoogleUid;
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
        int coins = snap.TryGetValue<int>("coins", out var c) ? c : 0;
        List<int> unlockedMaps = snap.TryGetValue<List<int>>("unlockedMaps", out var um) && um != null
            ? um
            : new List<int> { 0 };

        var unlockedCharacters = new List<string> { "kane" };
        if (snap.TryGetValue<List<object>>("unlockedCharacters", out var rawChars) && rawChars != null)
        {
            foreach (var obj in rawChars)
            {
                string id = obj?.ToString()?.Trim().ToLowerInvariant() ?? string.Empty;
                if (!string.IsNullOrEmpty(id) && !unlockedCharacters.Contains(id))
                    unlockedCharacters.Add(id);
            }
        }

        string uid = UserIdentityResolver.ReadUid(snap);
        string email = snap.TryGetValue<string>("email", out var em) ? em ?? "" : "";
        string username = snap.TryGetValue<string>("username", out var un) && !string.IsNullOrWhiteSpace(un)
            ? un
            : AuthSecurityHelper.DeriveUsername(email);
        string avatarUrl = snap.TryGetValue<string>("avatarUrl", out var av) ? av ?? "" : "";
        await SyncRoleCustomClaimAsync(claimUid, role, email);

        return new UserProfileDto(
            uid,
            username,
            email,
            avatarUrl,
            isNewUser,
            sessionId,
            role,
            isBanned,
            coins,
            unlockedMaps,
            unlockedCharacters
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

    private static string ParseProvider(object firebaseClaim)
    {
        try
        {
            var json = JsonSerializer.Serialize(firebaseClaim);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("sign_in_provider", out var sip))
                return sip.GetString() ?? "password";
        }
        catch { }

        return "password";
    }
}
