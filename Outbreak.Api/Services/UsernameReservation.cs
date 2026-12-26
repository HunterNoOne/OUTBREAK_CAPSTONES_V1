using System.Security.Cryptography;
using Google.Cloud.Firestore;

namespace Outbreak.Api.Services;

/// <summary>
/// Atomic username reservation backed by Firestore collection `usernames/{usernameLower}`.
/// Also checks legacy `users` docs that predate the `usernameLower` field.
/// </summary>
public static class UsernameReservation
{
    public const string Collection = "usernames";
    public const string DuplicateMessage = "Tên hiển thị đã được sử dụng. Vui lòng chọn tên khác.";

    public static async Task<bool> IsAvailableAsync(
        FirestoreDb db,
        string username,
        string? excludeUid = null,
        CancellationToken ct = default)
    {
        string normalized = AuthSecurityHelper.NormalizeUsername(username);
        string key = AuthSecurityHelper.ToUsernameKey(normalized);
        if (string.IsNullOrEmpty(key)) return false;

        DocumentSnapshot lockSnap = await db.Collection(Collection).Document(key).GetSnapshotAsync(ct);
        if (lockSnap.Exists)
        {
            string owner = lockSnap.TryGetValue<string>("uid", out var u) ? u ?? "" : "";
            return !string.IsNullOrEmpty(excludeUid) && string.Equals(owner, excludeUid, StringComparison.Ordinal);
        }

        // Legacy fallback for user docs created before `usernames` collection / `usernameLower` field.
        if (await HasOtherUserAsync(db, "usernameLower", key, excludeUid, ct)) return false;
        if (await HasOtherUserAsync(db, "username", normalized, excludeUid, ct)) return false;
        return true;
    }

    public static async Task<bool> TryReserveAsync(
        FirestoreDb db,
        string uid,
        string newUsername,
        string? oldUsername = null,
        CancellationToken ct = default)
    {
        string normalized = AuthSecurityHelper.NormalizeUsername(newUsername);
        string newKey = AuthSecurityHelper.ToUsernameKey(normalized);
        string oldKey = AuthSecurityHelper.ToUsernameKey(oldUsername);
        if (string.IsNullOrEmpty(uid) || string.IsNullOrEmpty(newKey)) return false;

        // Firestore transactions cannot run queries, so verify legacy user docs before entering the transaction.
        if (await HasOtherUserAsync(db, "usernameLower", newKey, uid, ct)) return false;
        if (await HasOtherUserAsync(db, "username", normalized, uid, ct)) return false;

        CollectionReference locks = db.Collection(Collection);
        DocumentReference newRef = locks.Document(newKey);
        DocumentReference? oldRef = !string.IsNullOrEmpty(oldKey) && oldKey != newKey ? locks.Document(oldKey) : null;

        return await db.RunTransactionAsync(async tx =>
        {
            DocumentSnapshot newSnap = await tx.GetSnapshotAsync(newRef, ct);
            if (newSnap.Exists)
            {
                string owner = newSnap.TryGetValue<string>("uid", out var u) ? u ?? "" : "";
                if (!string.Equals(owner, uid, StringComparison.Ordinal))
                    return false;
            }

            if (oldRef != null)
            {
                DocumentSnapshot oldSnap = await tx.GetSnapshotAsync(oldRef, ct);
                if (oldSnap.Exists && oldSnap.TryGetValue<string>("uid", out var oldOwner) && oldOwner == uid)
                    tx.Delete(oldRef);
            }

            tx.Set(newRef, new Dictionary<string, object>
            {
                ["uid"] = uid,
                ["username"] = normalized,
                ["updatedAt"] = Timestamp.GetCurrentTimestamp()
            });
            return true;
        }, cancellationToken: ct);
    }

    public static async Task ReleaseAsync(FirestoreDb db, string uid, string? username, CancellationToken ct = default)
    {
        string key = AuthSecurityHelper.ToUsernameKey(username);
        if (string.IsNullOrEmpty(key)) return;

        DocumentReference docRef = db.Collection(Collection).Document(key);
        DocumentSnapshot snap = await docRef.GetSnapshotAsync(ct);
        if (snap.Exists && snap.TryGetValue<string>("uid", out var owner) && owner == uid)
            await docRef.DeleteAsync(cancellationToken: ct);
    }

    public static async Task<string> ReserveUniqueFromSeedAsync(
        FirestoreDb db,
        string uid,
        string? rawSeed,
        CancellationToken ct = default)
    {
        string baseName = AuthSecurityHelper.SanitizeUsernameSeed(rawSeed);
        if (await TryReserveAsync(db, uid, baseName, ct: ct))
            return baseName;

        for (int i = 0; i < 8; i++)
        {
            string suffix = "_" + RandomNumberGenerator.GetInt32(1000, 9999);
            int maxBase = Math.Max(1, AuthSecurityHelper.MaxUsernameLength - suffix.Length);
            string candidate = (baseName.Length > maxBase ? baseName[..maxBase].TrimEnd() : baseName) + suffix;
            if (AuthSecurityHelper.ValidateUsername(candidate).IsValid
                && await TryReserveAsync(db, uid, candidate, ct: ct))
            {
                return candidate;
            }
        }

        string fallback = "player_" + Guid.NewGuid().ToString("N")[..8];
        await TryReserveAsync(db, uid, fallback, ct: ct);
        return fallback;
    }

    private static async Task<bool> HasOtherUserAsync(
        FirestoreDb db,
        string field,
        string value,
        string? excludeUid,
        CancellationToken ct)
    {
        QuerySnapshot query = await db.Collection(UserIdentityResolver.UsersCollection)
            .WhereEqualTo(field, value)
            .Limit(2)
            .GetSnapshotAsync(ct);

        return query.Documents.Any(d => string.IsNullOrEmpty(excludeUid) || d.Id != excludeUid);
    }
}
