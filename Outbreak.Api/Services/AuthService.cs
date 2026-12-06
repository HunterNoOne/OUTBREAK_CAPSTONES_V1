using System.Net.Http.Json;
using System.Text.Json;
using FirebaseAdmin.Auth;
using Google.Cloud.Firestore;
using Outbreak.Api.DTOs.Auth;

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
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        FirestoreDb firestoreDb,
        IHttpClientFactory httpClientFactory,
        IConfiguration config,
        ILogger<AuthService> logger)
    {
        _firestoreDb       = firestoreDb;
        _httpClientFactory = httpClientFactory;
        _config            = config;
        _logger            = logger;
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
