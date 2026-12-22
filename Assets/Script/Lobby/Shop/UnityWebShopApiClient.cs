using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace OUTBREAK.Lobby.Shop
{
    /// <summary>
    /// UnityWebRequest + ApiManager implementation of IShopApiClient.
    /// Centralizes auth headers (Bearer + X-User-Uid + X-Session-Id) for all Shop endpoints.
    /// </summary>
    public sealed class UnityWebShopApiClient : IShopApiClient
    {
        public bool HasServerAuth =>
            ApiManager.Instance != null &&
            (!string.IsNullOrWhiteSpace(GameSession.FirebaseIdToken) ||
             (GameSession.CurrentUser != null &&
              !string.IsNullOrWhiteSpace(GameSession.CurrentUser.uid) &&
              !string.IsNullOrWhiteSpace(GameSession.CurrentUser.sessionId)));

        public IEnumerator FetchActiveMaps(Action<ShopMapServerItem[]> onSuccess)
        {
            if (ApiManager.Instance == null) yield break;

            string url = $"{ApiManager.Instance.GetBaseUrl()}/api/shop/maps";
            using var req = UnityWebRequest.Get(url);
            req.timeout = 8;
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success) yield break;

            string wrapped = "{\"items\":" + req.downloadHandler.text + "}";
            var catalog = JsonUtility.FromJson<ShopMapListWrapper>(wrapped);
            if (catalog?.items != null)
                onSuccess?.Invoke(catalog.items);
        }

        public IEnumerator FetchActiveCharacters(Action<ShopCharacterServerItem[]> onSuccess)
        {
            if (ApiManager.Instance == null) yield break;

            string url = $"{ApiManager.Instance.GetBaseUrl()}/api/shop/characters";
            using var req = UnityWebRequest.Get(url);
            req.timeout = 8;
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success) yield break;

            string wrapped = "{\"items\":" + req.downloadHandler.text + "}";
            var catalog = JsonUtility.FromJson<ShopCharacterListWrapper>(wrapped);
            if (catalog?.items != null)
                onSuccess?.Invoke(catalog.items);
        }

        public IEnumerator LoadThumbnailSprite(string rawUrl, Action<Sprite> onLoaded)
        {
            if (string.IsNullOrWhiteSpace(rawUrl) || ApiManager.Instance == null) yield break;

            string fullUrl = rawUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? rawUrl
                : $"{ApiManager.Instance.GetBaseUrl().TrimEnd('/')}/{rawUrl.TrimStart('/')}";

            using var req = UnityWebRequestTexture.GetTexture(fullUrl);
            req.timeout = 8;
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[UnityWebShopApiClient] Failed to load thumbnail '{fullUrl}': {req.error}");
                yield break;
            }

            var tex = DownloadHandlerTexture.GetContent(req);
            if (tex == null) yield break;

            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            onLoaded?.Invoke(sprite);
        }

        public IEnumerator PurchaseCharacter(string characterId, Action<ShopPurchaseResult> onComplete)
        {
            if (ApiManager.Instance == null)
            {
                onComplete?.Invoke(new ShopPurchaseResult(false, "API unavailable.", 0));
                yield break;
            }

            string url = $"{ApiManager.Instance.GetBaseUrl()}/api/shop/purchase-character";
            string json = $"{{\"characterId\":\"{characterId}\"}}";
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

            using var req = new UnityWebRequest(url, "POST");
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            AttachAuthHeaders(req);
            req.timeout = 10;

            yield return req.SendWebRequest();

            string serverBody = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;
            if (req.result == UnityWebRequest.Result.Success)
            {
                var res = JsonUtility.FromJson<PurchaseCharacterServerResponse>(serverBody);
                if (res != null && res.success)
                {
                    SyncServerCharacterState(res);
                    onComplete?.Invoke(new ShopPurchaseResult(true, "Purchase successful.", res.coins));
                    yield break;
                }
            }

            // Reconcile stale local state when server reports the character is already owned in unlockedCharacters
            if (!string.IsNullOrWhiteSpace(serverBody))
            {
                try
                {
                    var errRes = JsonUtility.FromJson<PurchaseCharacterServerResponse>(serverBody);
                    if (errRes != null && errRes.unlockedCharacters != null && errRes.unlockedCharacters.Length > 0)
                    {
                        SyncServerCharacterState(errRes);
                        for (int i = 0; i < errRes.unlockedCharacters.Length; i++)
                        {
                            if (string.Equals(errRes.unlockedCharacters[i]?.Trim(), characterId?.Trim(), StringComparison.OrdinalIgnoreCase))
                            {
                                Debug.Log($"[UnityWebShopApiClient] Character '{characterId}' was already owned on server; synced local ownership & coins ({errRes.coins}).");
                                onComplete?.Invoke(new ShopPurchaseResult(true, "Character already owned — synced with server.", errRes.coins));
                                yield break;
                            }
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(errRes?.error))
                    {
                        Debug.LogWarning($"[UnityWebShopApiClient] Failed to purchase character '{characterId}' (HTTP {req.responseCode}): {errRes.error}");
                        onComplete?.Invoke(new ShopPurchaseResult(false, errRes.error, 0));
                        yield break;
                    }
                }
                catch
                {
                    // Fall back to raw error message below
                }
            }

            string err = !string.IsNullOrWhiteSpace(serverBody)
                ? serverBody
                : (!string.IsNullOrWhiteSpace(req.error) ? req.error : "Transaction failed.");

            Debug.LogWarning($"[UnityWebShopApiClient] Failed to purchase character '{characterId}' (HTTP {req.responseCode}): {err}");
            onComplete?.Invoke(new ShopPurchaseResult(false, err, 0));
        }

        private static void SyncServerCharacterState(PurchaseCharacterServerResponse res)
        {
            if (res == null) return;
            if (GameSession.CurrentUser != null)
            {
                if (res.coins >= 0)
                    GameSession.CurrentUser.coins = res.coins;

                if (res.unlockedCharacters != null && res.unlockedCharacters.Length > 0)
                {
                    if (GameSession.CurrentUser.unlockedCharacters == null)
                        GameSession.CurrentUser.unlockedCharacters = new System.Collections.Generic.List<string>();

                    for (int i = 0; i < res.unlockedCharacters.Length; i++)
                    {
                        string id = res.unlockedCharacters[i]?.Trim().ToLowerInvariant();
                        if (!string.IsNullOrEmpty(id) && !GameSession.CurrentUser.unlockedCharacters.Contains(id))
                            GameSession.CurrentUser.unlockedCharacters.Add(id);
                    }
                }
            }

            if (res.unlockedCharacters != null)
            {
                for (int i = 0; i < res.unlockedCharacters.Length; i++)
                {
                    string id = res.unlockedCharacters[i]?.Trim().ToLowerInvariant();
                    if (!string.IsNullOrEmpty(id))
                        LobbyShopManager.SetCharacterOwnedLocal(id);
                }
            }
        }

        public async void PurchaseMap(int mapIndex, Action<ShopPurchaseResult> onComplete)
        {
            if (ApiManager.Instance == null)
            {
                onComplete?.Invoke(new ShopPurchaseResult(false, "API unavailable.", 0));
                return;
            }

            var res = await ApiManager.Instance.PurchaseMapAsync(mapIndex);
            if (res != null && res.success)
            {
                onComplete?.Invoke(new ShopPurchaseResult(true, "Map Unlocked Successfully", res.coins));
            }
            else
            {
                string err = string.IsNullOrEmpty(res?.error) ? "Transaction Unsuccessfully" : res.error;
                Debug.LogWarning($"[UnityWebShopApiClient] Failed to purchase map {mapIndex}: {err}");
                onComplete?.Invoke(new ShopPurchaseResult(false, err, 0));
            }
        }

        private static void AttachAuthHeaders(UnityWebRequest req)
        {
            if (!string.IsNullOrWhiteSpace(GameSession.FirebaseIdToken))
                req.SetRequestHeader("Authorization", "Bearer " + GameSession.FirebaseIdToken);

            if (GameSession.CurrentUser != null)
            {
                if (!string.IsNullOrWhiteSpace(GameSession.CurrentUser.uid))
                    req.SetRequestHeader("X-User-Uid", GameSession.CurrentUser.uid);
                if (!string.IsNullOrWhiteSpace(GameSession.CurrentUser.sessionId))
                    req.SetRequestHeader("X-Session-Id", GameSession.CurrentUser.sessionId);
            }
        }
    }
}
