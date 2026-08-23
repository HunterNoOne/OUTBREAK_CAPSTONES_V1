using FirebaseAdmin.Auth;
using Google.Cloud.Firestore;
using Outbreak.Api.DTOs.Auth;

namespace Outbreak.Api.Services;

/// <summary>
/// Handles Firebase ID Token verification and Firestore user profile upsert.
/// </summary>
public class AuthService : IAuthService
{
    private readonly FirestoreDb _firestoreDb;
    private readonly ILogger<AuthService> _logger;

    public AuthService(FirestoreDb firestoreDb, ILogger<AuthService> logger)
    {
        _firestoreDb = firestoreDb;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<UserProfileDto> VerifyAndUpsertAsync(string idToken)
    {
        // ── Step 1: Verify Firebase ID Token ──────────────────────────────────
        FirebaseToken decoded = await FirebaseAuth.DefaultInstance
            .VerifyIdTokenAsync(idToken);

        string uid         = decoded.Uid;
        string email       = decoded.Claims.TryGetValue("email",        out var e) ? e.ToString()! : "";
        string displayName = decoded.Claims.TryGetValue("name",         out var n) ? n.ToString()! : DeriveUsername(email);
        string photoUrl    = decoded.Claims.TryGetValue("picture",      out var p) ? p.ToString()! : "";
        string provider    = decoded.Claims.TryGetValue("firebase",     out var fb)
                                ? ParseProvider(fb)
                                : "password";

        _logger.LogInformation("Token verified for uid={Uid}, provider={Provider}", uid, provider);

        // ── Step 2: Upsert Firestore users/{uid} ──────────────────────────────
        DocumentReference docRef = _firestoreDb.Collection("users").Document(uid);
        DocumentSnapshot  snap   = await docRef.GetSnapshotAsync();

        bool isNewUser;

        if (!snap.Exists)
        {
            // ── New user: create full profile ──────────────────────────────
            isNewUser = true;

            var newUser = new Dictionary<string, object>
            {
                ["uid"]         = uid,
                ["username"]    = displayName,
                ["email"]       = email,
                ["avatarUrl"]   = photoUrl,
                ["eloRating"]   = 1000.0,
                ["createdAt"]   = Timestamp.GetCurrentTimestamp(),
                ["lastLoginAt"] = Timestamp.GetCurrentTimestamp(),
                ["provider"]    = provider,
            };

            await docRef.SetAsync(newUser);
            _logger.LogInformation("Created new user profile uid={Uid}", uid);
        }
        else
        {
            // ── Existing user: update mutable fields only ──────────────────
            isNewUser = false;

            var updates = new Dictionary<string, object>
            {
                ["lastLoginAt"] = Timestamp.GetCurrentTimestamp(),
                ["avatarUrl"]   = photoUrl,   // keep in sync with provider
            };

            await docRef.UpdateAsync(updates);
            _logger.LogInformation("Updated existing user uid={Uid}", uid);
        }

        // ── Step 3: Read final state from Firestore ────────────────────────────
        DocumentSnapshot finalSnap = await docRef.GetSnapshotAsync();

        string  username  = finalSnap.GetValue<string>("username");
        string  avatar    = finalSnap.GetValue<string>("avatarUrl");
        double  elo       = finalSnap.GetValue<double>("eloRating");

        return new UserProfileDto(uid, username, email, avatar, elo, isNewUser);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>Derive a display name from the email address prefix.</summary>
    private static string DeriveUsername(string email)
        => email.Contains('@') ? email[..email.IndexOf('@')] : email;

    /// <summary>
    /// Extract sign_in_provider from the nested "firebase" claim object.
    /// Firebase packs the claim as: { "sign_in_provider": "password", "identities": {...} }
    /// </summary>
    private static string ParseProvider(object firebaseClaim)
    {
        try
        {
            // The claim arrives as a System.Text.Json.JsonElement or Dictionary
            var json = System.Text.Json.JsonSerializer.Serialize(firebaseClaim);
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("sign_in_provider", out var sip))
                return sip.GetString() ?? "password";
        }
        catch { /* ignore parse errors, fall back to default */ }

        return "password";
    }
}
