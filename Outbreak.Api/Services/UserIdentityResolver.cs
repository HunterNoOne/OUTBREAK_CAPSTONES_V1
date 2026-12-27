using System.Collections.Concurrent;
using Google.Cloud.Firestore;

namespace Outbreak.Api.Services;

/// <summary>
/// Single source of truth for canonical user UID and linkedGoogleUid resolution.
/// Rule:
///   - Document ID in `users/{primaryUid}` is always the canonical `uid`.
///   - `linkedGoogleUid` is only set when a Google identity (googleUid != primaryUid)
///     is linked to an existing `users/{primaryUid}` document.
/// </summary>
public static class UserIdentityResolver
{
    public const string UsersCollection = "users";
    public const string UidField = "uid";
    public const string LinkedGoogleUidField = "linkedGoogleUid";

    private static readonly ConcurrentDictionary<string, string> LinkedUidCache = new();

    public static void CacheLink(string googleUid, string primaryUid)
    {
        if (!string.IsNullOrEmpty(googleUid)
            && !string.IsNullOrEmpty(primaryUid)
            && !string.Equals(googleUid, primaryUid, StringComparison.Ordinal))
        {
            LinkedUidCache[googleUid] = primaryUid;
        }
    }

    public static string ReadUid(DocumentSnapshot snap)
        => snap.TryGetValue<string>(UidField, out var uid) && !string.IsNullOrWhiteSpace(uid)
            ? uid
            : snap.Id;

    public static async Task<DocumentSnapshot?> FindLinkedUserSnapshotAsync(
        FirestoreDb db,
        string googleUid,
        CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(googleUid)) return null;

        if (LinkedUidCache.TryGetValue(googleUid, out string? cachedPrimary))
        {
            DocumentSnapshot cachedSnap = await db.Collection(UsersCollection).Document(cachedPrimary).GetSnapshotAsync(ct);
            if (cachedSnap.Exists) return cachedSnap;
            LinkedUidCache.TryRemove(googleUid, out _);
        }

        QuerySnapshot query = await db.Collection(UsersCollection)
            .WhereEqualTo(LinkedGoogleUidField, googleUid)
            .Limit(1)
            .GetSnapshotAsync(ct);

        if (query.Count == 0) return null;

        DocumentSnapshot found = query.Documents[0];
        CacheLink(googleUid, found.Id);
        return found;
    }

    public static async Task<string> ResolvePrimaryUidAsync(
        FirestoreDb db,
        string uid,
        CancellationToken ct = default)
    {
        if (LinkedUidCache.TryGetValue(uid, out string? cached)) return cached;

        DocumentSnapshot direct = await db.Collection(UsersCollection).Document(uid).GetSnapshotAsync(ct);
        if (direct.Exists) return uid;

        DocumentSnapshot? linked = await FindLinkedUserSnapshotAsync(db, uid, ct);
        return linked?.Id ?? uid;
    }

    public static async Task<DocumentReference> ResolveUserDocRefAsync(
        FirestoreDb db,
        string uid,
        CancellationToken ct = default)
    {
        string primaryUid = await ResolvePrimaryUidAsync(db, uid, ct);
        return db.Collection(UsersCollection).Document(primaryUid);
    }
}
