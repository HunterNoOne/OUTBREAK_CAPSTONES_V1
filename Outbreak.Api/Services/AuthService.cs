using System.Net.Http.Json;
using System.Text.Json;
using FirebaseAdmin.Auth;
using Google.Cloud.Firestore;
using Outbreak.Api.DTOs.Auth;

namespace Outbreak.Api.Services;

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
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        FirestoreDb firestoreDb,
        IEmailService emailService,
        IHttpClientFactory httpClientFactory,
        IConfiguration config,
        ILogger<AuthService> logger)
    {
        _firestoreDb         = firestoreDb;
        _emailService        = emailService;
        _httpClientFactory   = httpClientFactory;
        _config              = config;
        _logger              = logger;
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
        string email       = decoded.Claims.TryGetValue("email",        out var e) ? e.ToString()! : "";
        string displayName = decoded.Claims.TryGetValue("name",         out var n) ? n.ToString()! : DeriveUsername(email);
        string photoUrl    = decoded.Claims.TryGetValue("picture",      out var p) ? p.ToString()! : "";
        string provider    = decoded.Claims.TryGetValue("firebase",     out var fb) ? ParseProvider(fb) : "password";

        _logger.LogInformation("VerifyAndUpsert: uid={Uid}, email={Email}, provider={Provider}", uid, email, provider);

        string newSessionId = Guid.NewGuid().ToString("N");
        DocumentReference docRef = _firestoreDb.Collection("users").Document(uid);
        DocumentSnapshot  snap   = await docRef.GetSnapshotAsync();

        bool isNewUser;

        if (!snap.Exists)
        {
            isNewUser = true;
            var newUser = new Dictionary<string, object>
            {
                ["uid"]             = uid,
                ["username"]        = displayName,
                ["email"]           = email,
                ["avatarUrl"]       = string.IsNullOrEmpty(photoUrl) ? $"https://api.dicebear.com/7.x/pixel-art/svg?seed={Uri.EscapeDataString(displayName)}" : photoUrl,
                ["coins"]           = 1000,
                ["unlockedMaps"]    = new List<int> { 0 },
                ["role"]            = "Player",
                ["isBanned"]        = false,
                ["createdAt"]       = Timestamp.GetCurrentTimestamp(),
                ["lastLoginAt"]     = Timestamp.GetCurrentTimestamp(),
                ["activeSessionId"] = newSessionId,
                ["provider"]        = provider,
            };

            await docRef.SetAsync(newUser);
            _logger.LogInformation("Created new user profile uid={Uid} with sessionId={SessionId}", uid, newSessionId);
        }
        else
        {
            isNewUser = false;
            var updates = new Dictionary<string, object>
            {
                ["lastLoginAt"]     = Timestamp.GetCurrentTimestamp(),
                ["activeSessionId"] = newSessionId,
            };
            if (!string.IsNullOrEmpty(photoUrl))
                updates["avatarUrl"] = photoUrl;

            await docRef.UpdateAsync(updates);
            _logger.LogInformation("Updated user uid={Uid} with new activeSessionId={SessionId}", uid, newSessionId);
        }

        DocumentSnapshot finalSnap = await docRef.GetSnapshotAsync();
        string role = finalSnap.TryGetValue<string>("role", out var r) ? r : "Player";
        bool isBanned = finalSnap.TryGetValue<bool>("isBanned", out var b) && b;
        int coins = finalSnap.TryGetValue<int>("coins", out var c) ? c : 1000;
        List<int> unlockedMaps = finalSnap.TryGetValue<List<int>>("unlockedMaps", out var um) && um != null
            ? um
            : new List<int> { 0 };

        double eloRating = finalSnap.TryGetValue<double>("eloRating", out var elo) ? elo : 1000.0;

        // Auto-sync Custom Claim to Firebase Auth
        try {
            var claims = new Dictionary<string, object> { { "role", role.ToLower() } };
            await FirebaseAuth.DefaultInstance.SetCustomUserClaimsAsync(uid, claims);
        } catch { /* ignore */ }

        return new UserProfileDto(
            finalSnap.GetValue<string>("uid"),
            finalSnap.GetValue<string>("username"),
            finalSnap.GetValue<string>("email"),
            finalSnap.GetValue<string>("avatarUrl"),
            isNewUser,
            newSessionId,
            role,
            isBanned,
            coins,
            unlockedMaps
        );
    }

    // ══════════════════════════════════════════════════════════════════════
    // 3. GOOGLE SIGN-IN WITH ACCOUNT LINKING
    // ══════════════════════════════════════════════════════════════════════

    /// <inheritdoc/>
    public async Task<UserProfileDto> LoginWithGoogleAsync(string idToken)
    {
        string uid         = "";
        string email       = "";
        string displayName = "";
        string photoUrl    = "";

        try
        {
            // ── Primary: Validate Google OpenID Connect Token (from browser OAuth) ──
            var payload = await Google.Apis.Auth.GoogleJsonWebSignature.ValidateAsync(idToken);
            uid         = payload.Subject;
            email       = payload.Email ?? "";
            displayName = payload.Name ?? DeriveUsername(email);
            photoUrl    = payload.Picture ?? "";
            _logger.LogInformation("Validated Google OpenID Connect Token: email={Email}, name={Name}", email, displayName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("GoogleJsonWebSignature failed ({Msg}), attempting Firebase Token verification...", ex.Message);
            // ── Fallback: Validate Firebase ID Token ──
            FirebaseToken decoded = await FirebaseAuth.DefaultInstance.VerifyIdTokenAsync(idToken);
            uid         = decoded.Uid;
            email       = decoded.Claims.TryGetValue("email",   out var e) ? e.ToString()! : "";
            displayName = decoded.Claims.TryGetValue("name",    out var n) ? n.ToString()! : DeriveUsername(email);
            photoUrl    = decoded.Claims.TryGetValue("picture", out var p) ? p.ToString()! : "";
        }

        _logger.LogInformation("LoginWithGoogle: uid={Uid}, email={Email}", uid, email);

        string newSessionId = Guid.NewGuid().ToString("N");
        DocumentReference targetDocRef = _firestoreDb.Collection("users").Document(uid);
        DocumentSnapshot  directSnap   = await targetDocRef.GetSnapshotAsync();

        bool isNewUser = false;

        if (directSnap.Exists)
        {
            var updates = new Dictionary<string, object>
            {
                ["lastLoginAt"]     = Timestamp.GetCurrentTimestamp(),
                ["activeSessionId"] = newSessionId,
            };
            if (!string.IsNullOrEmpty(photoUrl))
                updates["avatarUrl"] = photoUrl;

            await targetDocRef.UpdateAsync(updates);
        }
        else if (!string.IsNullOrEmpty(email))
        {
            QuerySnapshot emailQuery = await _firestoreDb.Collection("users")
                .WhereEqualTo("email", email)
                .Limit(1)
                .GetSnapshotAsync();

            if (emailQuery.Count > 0)
            {
                DocumentSnapshot existingDoc = emailQuery.Documents[0];
                targetDocRef = existingDoc.Reference;

                var linkUpdates = new Dictionary<string, object>
                {
                    ["lastLoginAt"]     = Timestamp.GetCurrentTimestamp(),
                    ["linkedGoogleUid"] = uid,
                    ["activeSessionId"] = newSessionId,
                };
                if (!string.IsNullOrEmpty(photoUrl))
                    linkUpdates["avatarUrl"] = photoUrl;

                await targetDocRef.UpdateAsync(linkUpdates);
                _logger.LogInformation("Linked Google login for email={Email} to existing doc={DocId}", email, existingDoc.Id);
            }
            else
            {
                isNewUser = true;
                var newUser = new Dictionary<string, object>
                {
                    ["uid"]             = uid,
                    ["username"]        = displayName,
                    ["email"]           = email,
                    ["avatarUrl"]       = string.IsNullOrEmpty(photoUrl) ? $"https://api.dicebear.com/7.x/pixel-art/svg?seed={Uri.EscapeDataString(displayName)}" : photoUrl,
                    ["coins"]           = 1000,
                    ["unlockedMaps"]    = new List<int> { 0 },
                    ["createdAt"]       = Timestamp.GetCurrentTimestamp(),
                    ["lastLoginAt"]     = Timestamp.GetCurrentTimestamp(),
                    ["activeSessionId"] = newSessionId,
                    ["provider"]        = "google.com",
                };
                await targetDocRef.SetAsync(newUser);
                _logger.LogInformation("Created new Google user profile uid={Uid}", uid);
            }
        }
        else
        {
            isNewUser = true;
            var newUser = new Dictionary<string, object>
            {
                ["uid"]             = uid,
                ["username"]        = displayName,
                ["email"]           = email,
                ["avatarUrl"]       = photoUrl,
                ["eloRating"]       = 1000.0,
                ["createdAt"]       = Timestamp.GetCurrentTimestamp(),
                ["lastLoginAt"]     = Timestamp.GetCurrentTimestamp(),
                ["activeSessionId"] = newSessionId,
                ["provider"]        = "google.com",
            };
            await targetDocRef.SetAsync(newUser);
        }

        DocumentSnapshot finalSnap = await targetDocRef.GetSnapshotAsync();
        string role = finalSnap.TryGetValue<string>("role", out var r) ? r : "Player";
        bool isBanned = finalSnap.TryGetValue<bool>("isBanned", out var b) && b;
        int coins = finalSnap.TryGetValue<int>("coins", out var c) ? c : 1000;
        List<int> unlockedMaps = finalSnap.TryGetValue<List<int>>("unlockedMaps", out var um) && um != null
            ? um
            : new List<int> { 0 };

        double eloRating = finalSnap.TryGetValue<double>("eloRating", out var elo) ? elo : 1000.0;

        // Auto-sync Custom Claim to Firebase Auth
        try {
            var claims = new Dictionary<string, object> { { "role", role.ToLower() } };
            await FirebaseAuth.DefaultInstance.SetCustomUserClaimsAsync(uid, claims);
        } catch { /* ignore */ }

        return new UserProfileDto(
            finalSnap.GetValue<string>("uid"),
            finalSnap.GetValue<string>("username"),
            finalSnap.GetValue<string>("email"),
            finalSnap.GetValue<string>("avatarUrl"),
            isNewUser,
            newSessionId,
            role,
            isBanned,
            coins,
            unlockedMaps
        );
    }

    // ══════════════════════════════════════════════════════════════════════
    // 4. SEND REGISTRATION OTP (With Duplicate Email Checking)
    // ══════════════════════════════════════════════════════════════════════

    /// <inheritdoc/>
    public async Task<(bool Success, string Message)> SendRegistrationOtpAsync(string email, string? username)
    {
        email = email.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            return (false, "Địa chỉ email không hợp lệ.");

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

        string docId = email.Replace("/", "_");
        DocumentReference otpDocRef = _firestoreDb.Collection("email_otps").Document(docId);
        DocumentSnapshot existingSnap = await otpDocRef.GetSnapshotAsync();
        if (existingSnap.Exists && existingSnap.TryGetValue<Timestamp>("createdAt", out var lastCreated))
        {
            var diff = DateTime.UtcNow - lastCreated.ToDateTime();
            if (diff < TimeSpan.FromSeconds(60))
            {
                int waitSec = (int)Math.Ceiling(60 - diff.TotalSeconds);
                return (false, $"Vui lòng đợi thêm {waitSec} giây trước khi yêu cầu mã OTP mới.");
            }
        }

        string otpCode = Random.Shared.Next(100000, 999999).ToString();

        var otpData = new Dictionary<string, object>
        {
            ["email"]     = email,
            ["otp"]       = otpCode,
            ["username"]  = username ?? DeriveUsername(email),
            ["createdAt"] = Timestamp.GetCurrentTimestamp(),
            ["expiresAt"] = Timestamp.FromDateTime(DateTime.UtcNow.AddMinutes(5)),
            ["isUsed"]    = false
        };

        await _firestoreDb.Collection("email_otps").Document(docId).SetAsync(otpData);

        await _emailService.SendOtpEmailAsync(email, otpCode, username);

        return (true, "Mã xác thực OTP đã được gửi đến email của bạn. Vui lòng kiểm tra hộp thư (hoặc console).");
    }

    // ══════════════════════════════════════════════════════════════════════
    // 5. CONFIRM REGISTRATION WITH OTP
    // ══════════════════════════════════════════════════════════════════════

    /// <inheritdoc/>
    public async Task<(bool Success, string Message, UserProfileDto? Profile)> ConfirmRegistrationAsync(RegisterConfirmRequest request)
    {
        string email = request.Email.Trim().ToLowerInvariant();
        string otp   = request.Otp.Trim();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(request.Password))
            return (false, "Email và mật khẩu không được để trống.", null);

        if (request.Password.Length < 6)
            return (false, "Mật khẩu phải có ít nhất 6 ký tự.", null);

        if (string.IsNullOrWhiteSpace(otp) || otp.Length != 6)
            return (false, "Mã OTP phải gồm 6 chữ số.", null);

        string docId = email.Replace("/", "_");
        DocumentReference otpRef = _firestoreDb.Collection("email_otps").Document(docId);
        DocumentSnapshot  otpSnap = await otpRef.GetSnapshotAsync();

        if (!otpSnap.Exists)
            return (false, "Không tìm thấy yêu cầu OTP cho email này. Vui lòng bấm 'Gửi mã OTP' trước.", null);

        bool isUsed = otpSnap.GetValue<bool>("isUsed");
        if (isUsed)
            return (false, "Mã OTP này đã được sử dụng. Vui lòng yêu cầu mã mới.", null);

        Timestamp expiresAt = otpSnap.GetValue<Timestamp>("expiresAt");
        if (DateTime.UtcNow > expiresAt.ToDateTime())
            return (false, "Mã OTP đã hết hạn (quá 5 phút). Vui lòng gửi lại mã OTP mới.", null);

        string savedOtp = otpSnap.GetValue<string>("otp");
        if (savedOtp != otp)
            return (false, "Mã OTP không chính xác. Vui lòng kiểm tra lại.", null);

        await otpRef.UpdateAsync(new Dictionary<string, object> { ["isUsed"] = true });

        string displayName = string.IsNullOrWhiteSpace(request.Username) ? DeriveUsername(email) : request.Username.Trim();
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
            _logger.LogError(ex, "Failed to create Firebase Auth user for {Email}", email);
            return (false, $"Đăng ký thất bại trên Firebase: {ex.Message}", null);
        }

        string newSessionId = Guid.NewGuid().ToString("N");
        string avatarUrl = $"https://api.dicebear.com/7.x/pixel-art/svg?seed={Uri.EscapeDataString(displayName)}";
        var newUser = new Dictionary<string, object>
        {
            ["uid"]             = userRecord.Uid,
            ["username"]        = displayName,
            ["email"]           = email,
            ["avatarUrl"]       = avatarUrl,
            ["coins"]           = 1000,
            ["unlockedMaps"]    = new List<int> { 0 },
            ["createdAt"]       = Timestamp.GetCurrentTimestamp(),
            ["lastLoginAt"]     = Timestamp.GetCurrentTimestamp(),
            ["activeSessionId"] = newSessionId,
            ["provider"]        = "password",
        };

        await _firestoreDb.Collection("users").Document(userRecord.Uid).SetAsync(newUser);
        _logger.LogInformation("Created Firestore user profile uid={Uid}", userRecord.Uid);

        var profile = new UserProfileDto(
            userRecord.Uid,
            displayName,
            email,
            avatarUrl,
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
            return new ValidateSessionResponse(false, "Tài khoản của bạn đã được đăng nhập từ một thiết bị khác.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating session for uid={Uid}", request.Uid);
            return new ValidateSessionResponse(false, "Lỗi kiểm tra phiên đăng nhập.");
        }
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private static string DeriveUsername(string email)
        => email.Contains('@') ? email[..email.IndexOf('@')] : email;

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
