using FirebaseAdmin.Auth;
using Google.Cloud.Firestore;

namespace Outbreak.Api.Services;

public class FirebaseRequestAuthenticator : IRequestAuthenticator
{
    private const string BearerPrefix = "Bearer ";

    private readonly FirestoreDb _db;
    private readonly ILogger<FirebaseRequestAuthenticator> _logger;

    public FirebaseRequestAuthenticator(FirestoreDb db, ILogger<FirebaseRequestAuthenticator> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<string?> AuthenticateAsync(HttpRequest request)
    {
        string? uid = await TryAuthenticateBySessionAsync(request);
        return uid ?? await TryAuthenticateByBearerAsync(request);
    }

    private async Task<string?> TryAuthenticateBySessionAsync(HttpRequest request)
    {
        string? uid = request.Headers["X-User-Uid"].FirstOrDefault();
        string? sessionId = request.Headers["X-Session-Id"].FirstOrDefault();
        if (string.IsNullOrEmpty(uid) || string.IsNullOrEmpty(sessionId)) return null;

        DocumentSnapshot snap = await _db.Collection("users").Document(uid).GetSnapshotAsync();
        bool isBanned = snap.Exists && snap.TryGetValue<bool>("isBanned", out var banned) && banned;
        if (isBanned)
        {
            _logger.LogWarning("Rejected session auth for banned user uid={Uid}", uid);
            return null;
        }

        bool valid = snap.Exists
            && snap.TryGetValue<string>("activeSessionId", out var activeSessionId)
            && !string.IsNullOrEmpty(activeSessionId)
            && activeSessionId == sessionId;
        return valid ? uid : null;
    }

    private async Task<string?> TryAuthenticateByBearerAsync(HttpRequest request)
    {
        string? header = request.Headers.Authorization.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(header) || !header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
            return null;

        try
        {
            FirebaseToken decoded = await FirebaseAuth.DefaultInstance.VerifyIdTokenAsync(header[BearerPrefix.Length..].Trim());
            DocumentSnapshot snap = await _db.Collection("users").Document(decoded.Uid).GetSnapshotAsync();
            if (snap.Exists && snap.TryGetValue<bool>("isBanned", out var isBanned) && isBanned)
            {
                _logger.LogWarning("Rejected bearer auth for banned user uid={Uid}", decoded.Uid);
                return null;
            }

            return decoded.Uid;
        }
        catch (Exception ex)
        {
            _logger.LogDebug("Firebase token verify failed: {Message}", ex.Message);
            return null;
        }
    }
}
