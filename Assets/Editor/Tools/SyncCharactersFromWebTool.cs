using System;
using System.Collections.Generic;
using OUTBREAK.Character;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace OUTBREAK.Editor
{
    public static class SyncCharactersFromWebTool
    {
        private const string CatalogAssetPath = "Assets/Resources/CharacterCatalog.asset";
        private const string DefaultApiBaseUrl = "http://localhost:5155";

        [MenuItem("Outbreak/Tools/Sync Characters From Web", false, 21)]
        public static void SyncFromWeb()
        {
            string baseUrl = ResolveApiBaseUrl();
            string url = $"{baseUrl.TrimEnd('/')}/api/shop/characters";

            using var req = UnityWebRequest.Get(url);
            req.timeout = 8;
            var op = req.SendWebRequest();
            while (!op.isDone) { }

            if (req.result != UnityWebRequest.Result.Success)
            {
                EditorUtility.DisplayDialog(
                    "Sync Characters Failed",
                    $"Could not reach {url}\nError: {req.error}\n\nMake sure Outbreak.Api is running.",
                    "OK");
                return;
            }

            string wrapped = "{\"items\":" + req.downloadHandler.text + "}";
            var response = JsonUtility.FromJson<ServerCharacterListWrapper>(wrapped);
            if (response?.items == null || response.items.Length == 0)
            {
                Debug.LogWarning("[SyncCharacters] Server returned 0 characters.");
                return;
            }

            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                Debug.LogError($"[SyncCharacters] Could not find {CatalogAssetPath}.");
                return;
            }

            var existingList = new List<CharacterDefinition>(catalog.GetAll());
            int added = 0;
            int updated = 0;

            foreach (var serverItem in response.items)
            {
                if (serverItem == null || string.IsNullOrWhiteSpace(serverItem.characterId)) continue;
                string normalizedId = serverItem.characterId.Trim().ToLowerInvariant();

                CharacterDefinition match = existingList.Find(c =>
                    c != null && string.Equals(c.characterId, normalizedId, StringComparison.OrdinalIgnoreCase));

                if (match != null)
                {
                    match.displayName = string.IsNullOrWhiteSpace(serverItem.name) ? match.displayName : serverItem.name;
                    match.price = serverItem.price;
                    match.unlockedByDefault = serverItem.price <= 0;
                    updated++;
                }
                else
                {
                    existingList.Add(new CharacterDefinition
                    {
                        characterId = normalizedId,
                        displayName = string.IsNullOrWhiteSpace(serverItem.name) ? normalizedId.ToUpperInvariant() : serverItem.name,
                        description = $"Unlock {serverItem.name} in the Shop or Wardrobe.",
                        price = serverItem.price,
                        unlockedByDefault = serverItem.price <= 0
                    });
                    added++;
                }
            }

            catalog.SetCharacters(existingList);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Selection.activeObject = catalog;

            Debug.Log($"[SyncCharacters] Synced from {url}: {added} added, {updated} updated. Assign Thumbnail & 3D Prefabs in CharacterCatalog.asset!");
        }

        private static string ResolveApiBaseUrl()
        {
            var apiMgr = UnityEngine.Object.FindAnyObjectByType<ApiManager>();
            if (apiMgr != null)
            {
                string url = apiMgr.GetBaseUrl();
                if (!string.IsNullOrWhiteSpace(url)) return url;
            }
            return DefaultApiBaseUrl;
        }

        [Serializable]
        private class ServerCharacterListWrapper
        {
            public ServerCharacterItem[] items;
        }

        [Serializable]
        private class ServerCharacterItem
        {
            public string characterId;
            public string name;
            public int price;
            public bool isActive;
        }
    }
}
