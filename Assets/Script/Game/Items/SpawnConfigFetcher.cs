using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Outbreak.Game.Items
{
    public class SpawnConfigFetcher : MonoBehaviour
    {
        [Header("API Settings")]
        [Tooltip("Đường dẫn API để lấy thông tin spawn từ Dashboard. VD: http://localhost:5126/api/admin/game/items")]
        public string apiUrl = "http://localhost:5126/api/admin/game/items";

        [Header("Fallback Settings (Dùng khi Backend Offline)")]
        [Tooltip("Tỉ lệ rớt mặc định nếu gọi API thất bại, rớt mạng hoặc backend sập.")]
        public List<ItemSpawnConfig> defaultFallbackConfigs = new List<ItemSpawnConfig>();

        private void Awake()
        {
            EnsureScrapFallbackConfigs();
        }

        private void EnsureScrapFallbackConfigs()
        {
            if (defaultFallbackConfigs == null)
            {
                defaultFallbackConfigs = new List<ItemSpawnConfig>();
            }

            AddFallbackIfMissing("item_gold_coin", 5, 100f);
            AddFallbackIfMissing("item_scrap_battery", 5, 100f);
            AddFallbackIfMissing("item_scrap_wires", 5, 100f);
        }

        private void AddFallbackIfMissing(string id, int maxCount, float rate)
        {
            if (!defaultFallbackConfigs.Any(c => c != null && c.itemID == id))
            {
                defaultFallbackConfigs.Add(new ItemSpawnConfig
                {
                    itemID = id,
                    maxCount = maxCount,
                    spawnRate = rate
                });
            }
        }

        // Hàm này có thể được gọi từ Game Manager khi Host/Server bắt đầu map
        public void FetchAndSpawn()
        {
            // Chỉ Host/Server mới đi tải cấu hình để đẻ đồ
            if (ItemSpawnerSystem.Instance == null || !ItemSpawnerSystem.Instance.HasStateAuthority)
            {
                return; 
            }

            StartCoroutine(FetchConfigRoutine());
        }

        private IEnumerator FetchConfigRoutine()
        {
            Debug.Log($"[SpawnConfigFetcher] Đang gọi API tải cấu hình rớt đồ từ: {apiUrl}");
            
            using (UnityWebRequest webRequest = UnityWebRequest.Get(apiUrl))
            {
                webRequest.timeout = 5; // Timeout 5 giây để tránh treo game nếu mạng chậm
                
                yield return webRequest.SendWebRequest();

                // Nếu có lỗi (Không có mạng, Server sập, 404, 500...)
                if (webRequest.result == UnityWebRequest.Result.ConnectionError || 
                    webRequest.result == UnityWebRequest.Result.ProtocolError)
                {
                    Debug.LogWarning($"[SpawnConfigFetcher] Lỗi kết nối Backend: {webRequest.error}. Đang kích hoạt Fallback Data!");
                    UseFallbackData();
                }
                else
                {
                    try
                    {
                        string jsonResponse = webRequest.downloadHandler.text;
                        Debug.Log($"[SpawnConfigFetcher] Nhận được dữ liệu JSON: {jsonResponse}");
                        
                        // Parse JSON bằng Unity's built-in JsonUtility
                        SpawnConfigResponse response = JsonUtility.FromJson<SpawnConfigResponse>(jsonResponse);
                        
                        if (response != null && response.items != null && response.items.Length > 0)
                        {
                            // Nạp đồ từ API, nếu item nào backend thiếu thì lấy từ Fallback đắp vào
                            var finalConfigs = MergeWithFallback(response.items.ToList());
                            ItemSpawnerSystem.Instance.StartSpawning(finalConfigs);
                        }
                        else
                        {
                            Debug.LogWarning("[SpawnConfigFetcher] JSON trống hoặc sai định dạng. Dùng hoàn toàn Fallback Data!");
                            UseFallbackData();
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[SpawnConfigFetcher] Lỗi Parse JSON: {ex.Message}. Dùng hoàn toàn Fallback Data!");
                        UseFallbackData();
                    }
                }
            }
        }

        // Trộn dữ liệu API với Fallback (Bù đắp những item thiếu trên Dashboard)
        private List<ItemSpawnConfig> MergeWithFallback(List<ItemSpawnConfig> apiConfigs)
        {
            var finalConfigs = new List<ItemSpawnConfig>();
            var apiItemIds = new HashSet<string>();

            // 1. Ưu tiên lấy cấu hình từ API
            foreach (var apiConfig in apiConfigs)
            {
                finalConfigs.Add(apiConfig);
                apiItemIds.Add(apiConfig.itemID);
            }

            // 2. Tìm những món có trong Fallback nhưng Backend KHÔNG trả về (do backend chưa update kịp hoặc thiếu)
            if (defaultFallbackConfigs != null)
            {
                foreach (var fallbackConfig in defaultFallbackConfigs)
                {
                    if (!apiItemIds.Contains(fallbackConfig.itemID))
                    {
                        finalConfigs.Add(fallbackConfig);
                        Debug.Log($"[SpawnConfigFetcher] Item '{fallbackConfig.itemID}' không có trên API, lấy từ Fallback nạp tay bù vào.");
                    }
                }
            }

            return finalConfigs;
        }

        private void UseFallbackData()
        {
            if (defaultFallbackConfigs == null || defaultFallbackConfigs.Count == 0)
            {
                Debug.LogError("[SpawnConfigFetcher] KHÔNG CÓ FALLBACK DATA! Map sẽ không có đồ.");
                return;
            }
            
            Debug.Log("[SpawnConfigFetcher] Đang sử dụng Fallback Data (Cấu hình ngoại tuyến).");
            ItemSpawnerSystem.Instance.StartSpawning(defaultFallbackConfigs);
        }
    }
}
