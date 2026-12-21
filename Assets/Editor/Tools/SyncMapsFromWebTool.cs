using System;
using System.Collections.Generic;
using System.IO;
using OUTBREAK.Lobby;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace OUTBREAK.Editor
{
    public static class SyncMapsFromWebTool
    {
        private const string CatalogAssetPath = "Assets/Resources/MapCatalog.asset";
        private const string DefaultApiBaseUrl = "http://localhost:5155";

        [MenuItem("Outbreak/Tools/Sync Maps From Web", false, 23)]
        public static void SyncFromWeb()
        {
            if (!Directory.Exists("Assets/Resources"))
            {
                Directory.CreateDirectory("Assets/Resources");
            }

            var catalog = AssetDatabase.LoadAssetAtPath<MapCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<MapCatalog>();
                catalog.SetMaps(new List<MapInfo>(MapDatabase.DefaultMaps));
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            string baseUrl = ResolveApiBaseUrl();
            string url = $"{baseUrl.TrimEnd('/')}/api/shop/maps";

            using var req = UnityWebRequest.Get(url);
            req.timeout = 8;
            var op = req.SendWebRequest();
            while (!op.isDone) { }

            if (req.result != UnityWebRequest.Result.Success)
            {
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
                Selection.activeObject = catalog;
                Debug.LogWarning($"[SyncMaps] Created/loaded {CatalogAssetPath} with defaults (could not reach {url}: {req.error}).");
                return;
            }

            string wrapped = "{\"items\":" + req.downloadHandler.text + "}";
            var response = JsonUtility.FromJson<ServerMapListWrapper>(wrapped);
            if (response?.items == null) return;

            var existingList = new List<MapInfo>(catalog.GetAll());
            int added = 0;
            int updated = 0;

            foreach (var serverItem in response.items)
            {
                if (serverItem == null) continue;
                var match = existingList.Find(m => m != null && m.MapId == serverItem.mapId);
                if (match != null)
                {
                    match.MapName = string.IsNullOrWhiteSpace(serverItem.name) ? match.MapName : serverItem.name;
                    match.Price = serverItem.price;
                    match.UnlockedByDefault = serverItem.price <= 0;
                    if (!string.IsNullOrWhiteSpace(serverItem.thumbnailUrl)) match.ThumbnailUrl = serverItem.thumbnailUrl;
                    updated++;
                }
                else
                {
                    existingList.Add(new MapInfo
                    {
                        MapId = serverItem.mapId,
                        MapName = string.IsNullOrWhiteSpace(serverItem.name) ? $"Map {serverItem.mapId + 1}" : serverItem.name,
                        Price = serverItem.price,
                        UnlockedByDefault = serverItem.price <= 0,
                        ThumbnailUrl = serverItem.thumbnailUrl ?? string.Empty
                    });
                    added++;
                }
            }

            catalog.SetMaps(existingList);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Selection.activeObject = catalog;
            Debug.Log($"[SyncMaps] Synced {CatalogAssetPath} from {url}: {added} added, {updated} updated.");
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
        private class ServerMapListWrapper
        {
            public ServerMapItem[] items;
        }

        [Serializable]
        private class ServerMapItem
        {
            public int mapId;
            public string name;
            public int price;
            public bool isActive;
            public string thumbnailUrl;
        }
    }
}
