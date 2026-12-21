using System.Runtime.CompilerServices;
using Google.Cloud.Firestore;
using Microsoft.Extensions.Caching.Memory;

[assembly: InternalsVisibleTo("Outbreak.Api.Tests")]

namespace Outbreak.Api.Services.Session;

public sealed class MemorySessionCache : ISessionCache
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(60);

    private readonly IMemoryCache _cache;
    private readonly Func<string, CancellationToken, Task<UserSessionState?>> _loader;

    public MemorySessionCache(IMemoryCache cache, FirestoreDb db)
        : this(cache, (uid, ct) => LoadFromFirestoreAsync(db, uid, ct))
    {
    }

    internal MemorySessionCache(
        IMemoryCache cache,
        Func<string, CancellationToken, Task<UserSessionState?>> loader)
    {
        _cache = cache;
        _loader = loader;
    }

    public async Task<UserSessionState?> GetAsync(string uid, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(uid))
            return null;

        string key = BuildKey(uid);
        if (_cache.TryGetValue(key, out UserSessionState? cached))
            return cached;

        UserSessionState? loaded = await _loader(uid, ct);
        if (loaded is not null)
        {
            _cache.Set(key, loaded, CacheDuration);
        }

        return loaded;
    }

    public void Set(string uid, UserSessionState state)
    {
        if (string.IsNullOrWhiteSpace(uid))
            return;

        _cache.Set(BuildKey(uid), state, CacheDuration);
    }

    public void Invalidate(string uid)
    {
        if (string.IsNullOrWhiteSpace(uid))
            return;

        _cache.Remove(BuildKey(uid));
    }

    private static string BuildKey(string uid) => $"session:{uid}";

    private static async Task<UserSessionState?> LoadFromFirestoreAsync(
        FirestoreDb db,
        string uid,
        CancellationToken ct)
    {
        DocumentSnapshot snap = await db.Collection("users").Document(uid).GetSnapshotAsync(ct);
        if (!snap.Exists)
        {
            var linkedSnap = await db.Collection("users")
                .WhereEqualTo("linkedGoogleUid", uid)
                .Limit(1)
                .GetSnapshotAsync(ct);
            if (linkedSnap.Count == 0)
                return null;
            snap = linkedSnap.Documents[0];
        }

        string activeSessionId = snap.TryGetValue<string>("activeSessionId", out var sid) && sid is not null
            ? sid
            : string.Empty;
        bool isBanned = snap.TryGetValue<bool>("isBanned", out var banned) && banned;

        return new UserSessionState(activeSessionId, isBanned);
    }
}
