using System.Collections.Concurrent;
using FirebaseAdmin.Auth;
using Google.Cloud.Firestore;
using Outbreak.Api.Services.Session;

namespace Outbreak.Api.Services;

public class FirebaseRequestAuthenticator : IRequestAuthenticator
{
    private const string BearerPrefix = "Bearer ";
    private const string UserCollection = "users";

    // linkedGoogleUid -> primary uid (immutable once linked)
    private static readonly ConcurrentDictionary<string, string> LinkedUidCache = new();

    private readonly ISessionCache _sessionCache;
    private readonly FirestoreDb _db;
    private readonly ILogger<FirebaseRequestAuthenticator> _logger;

    public FirebaseRequestAuthenticator(
        ISessionCache sessionCache,
        FirestoreDb db,
        ILogger<FirebaseRequestAuthenticator> logger)
    {
        _sessionCache = sessionCache;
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

        UserSessionState? state = await _sessionCache.GetAsync(uid, request.HttpContext.RequestAborted);
        if (state is null) return null;

        if (state.IsBanned)
        {
            _logger.LogWarning("Rejected session auth for banned user uid={Uid}", uid);
            return null;
        }

        bool valid = !string.IsNullOrEmpty(state.ActiveSessionId)
            && string.Equals(state.ActiveSessionId, sessionId, StringComparison.Ordinal);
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
            string uid = await ResolvePrimaryUidAsync(decoded.Uid);
            UserSessionState? state = await _sessionCache.GetAsync(uid, request.HttpContext.RequestAborted);
            if (state is { IsBanned: true })
            {
                _logger.LogWarning("Rejected bearer auth for banned user uid={Uid}", uid);
                return null;
            }

            return uid;
        }
        catch (Exception ex)
        {
            _logger.LogDebug("Firebase token verify failed: {Message}", ex.Message);
            return null;
        }
    }

    private async Task<string> ResolvePrimaryUidAsync(string uid)
    {
        if (LinkedUidCache.TryGetValue(uid, out string? cached)) return cached;

        CollectionReference users = _db.Collection(UserCollection);
        if ((await users.Document(uid).GetSnapshotAsync()).Exists) return uid;

        QuerySnapshot linked = await users.WhereEqualTo("linkedGoogleUid", uid).Limit(1).GetSnapshotAsync();
        if (linked.Count == 0) return uid;

        return LinkedUidCache[uid] = linked.Documents[0].Id;
    }
}
