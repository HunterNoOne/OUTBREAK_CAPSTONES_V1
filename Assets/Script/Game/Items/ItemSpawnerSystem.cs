using UnityEngine;
using Fusion;
using Outbreak.Inventory;
using System.Collections.Generic;
using System.Linq;

namespace Outbreak.Game.Items
{
    public class ItemSpawnerSystem : NetworkBehaviour
    {
        public static ItemSpawnerSystem Instance { get; private set; }

        [Header("Item Database")]
        [Tooltip("Database chứa tất cả item trong game. Tự động tra cứu item theo ID mà không làm phình to list allItems.")]
        public ItemDatabase itemDatabase;

        [Tooltip("Kéo thả các ItemData cụ thể nếu bạn muốn chỉ định thủ công (ưu tiên trước ItemDatabase).")]
        public List<ItemData> allItems = new List<ItemData>();

        [Header("Fill Settings")]
        [Tooltip("Nếu còn điểm spawn trống sau khi duyệt tỉ lệ, tự động lấp đầy các điểm còn lại để map không bị trống.")]
        public bool fillRemainingEmptyPoints = true;
        
        private void Awake()
        {
            Instance = this;
            EnsureItemDatabaseReference();
        }

        private void EnsureItemDatabaseReference()
        {
            if (itemDatabase == null)
            {
#if UNITY_EDITOR
                itemDatabase = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Prefab/Invertory/ItemDatabase.asset");
#endif
                if (itemDatabase == null)
                {
                    itemDatabase = Resources.Load<ItemDatabase>("ItemDatabase");
                }
            }
        }

        /// <summary>
        /// Tìm ItemData theo ID: Ưu tiên tìm trong allItems trước, nếu không có sẽ tự tra cứu trong ItemDatabase.
        /// Giữ cho Inspector gọn gàng mà không bị lỗi thiếu ItemData.
        /// </summary>
        public ItemData GetItemData(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            string cleanId = id.Trim();

            // 1. Tìm trong allItems gán tay
            if (allItems != null)
            {
                var found = allItems.FirstOrDefault(i => i != null && string.Equals(i.itemId?.Trim(), cleanId, System.StringComparison.OrdinalIgnoreCase));
                if (found != null) return found;
            }

            // 2. Tra cứu từ ItemDatabase
            EnsureItemDatabaseReference();
            if (itemDatabase != null)
            {
                return itemDatabase.GetById(cleanId);
            }

            return null;
        }

        /// <summary>
        /// Nạp toàn bộ item từ ItemDatabase vào allItems (Chỉ chạy khi bạn click chuột phải vào component chọn chức năng này).
        /// </summary>
        [ContextMenu("Nạp toàn bộ ItemDatabase (Thủ công)")]
        public void LoadAllDatabaseItemsManual()
        {
            ItemDatabase db = null;
#if UNITY_EDITOR
            db = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Prefab/Invertory/ItemDatabase.asset");
#endif
            if (db == null)
            {
                db = Resources.Load<ItemDatabase>("ItemDatabase");
            }

            if (db != null && db.AllItems != null)
            {
                foreach (var item in db.AllItems)
                {
                    if (item != null && !allItems.Any(x => x != null && x.itemId == item.itemId))
                    {
                        allItems.Add(item);
                    }
                }
                Debug.Log($"[ItemSpawnerSystem] Đã nạp thủ công {allItems.Count} items từ Database.");
            }
        }

        private void Update()
        {
            // Phím tắt F9 cho Host/Editor: Spawn ngay 3 phế phẩm trước mặt để test nhanh
            if (HasStateAuthority && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f9Key.wasPressedThisFrame)
            {
                SpawnTestScrapItemsInFrontOfPlayer();
            }
        }

        public void SpawnTestScrapItemsInFrontOfPlayer()
        {
            var player = FindFirstObjectByType<PlayerController>();
            Vector3 origin;
            if (player != null)
            {
                origin = player.transform.position + player.transform.forward * 1.5f + Vector3.up * 0.3f;
            }
            else
            {
                origin = transform.position + Vector3.up * 0.5f;
            }

            string[] scrapIds = new string[] { "item_gold_coin", "item_scrap_battery", "item_scrap_wires" };
            for (int i = 0; i < scrapIds.Length; i++)
            {
                string id = scrapIds[i];
                var data = GetItemData(id);
                if (data != null && data.dropPrefab != null)
                {
                    Vector3 pos = origin + new Vector3((i - 1) * 0.7f, 0f, 0f);
                    Runner.Spawn(data.dropPrefab, pos, Quaternion.identity, null, (runner, obj) => {
                        var interactable = obj.GetComponent<Outbreak.Interaction.ItemPickupInteractable>();
                        if (interactable != null)
                        {
                            interactable.InitFromInventory(data.itemId, 1, data);
                        }
                    });
                    Debug.Log($"[ItemSpawnerSystem] Đã spawn phế phẩm test '{data.itemName}' tại {pos}");
                }
                else
                {
                    Debug.LogWarning($"[ItemSpawnerSystem] Không thể spawn phế phẩm '{id}'. data null? {data == null}, dropPrefab null? {data?.dropPrefab == null}");
                }
            }
        }

        public override void Spawned()
        {
            // Tự động gọi API lấy đồ khi trận đấu bắt đầu (Chỉ Host mới chạy)
            if (HasStateAuthority)
            {
                var fetcher = GetComponent<SpawnConfigFetcher>();
                if (fetcher != null)
                {
                    fetcher.FetchAndSpawn();
                }
                else
                {
                    Debug.LogWarning("[ItemSpawnerSystem] Không tìm thấy SpawnConfigFetcher để lấy dữ liệu.");
                }

                // Tự động spawn test phế phẩm đã tắt (Có thể bấm F9 trong game để test thủ công nếu cần)
                // StartCoroutine(AutoSpawnScrapTestRoutine());
            }
        }

        private System.Collections.IEnumerator AutoSpawnScrapTestRoutine()
        {
            yield return new WaitForSeconds(1.5f);
            SpawnTestScrapItemsInFrontOfPlayer();
        }

        // Hàm này sẽ được gọi khi Game/Match bắt đầu (VD: từ GameManager hoặc SpawnConfigFetcher)
        public void StartSpawning(List<ItemSpawnConfig> spawnConfigs)
        {
            // Chỉ Host/Server mới có quyền đẻ vật phẩm
            if (!HasStateAuthority) return; 
            
            Debug.Log("[ItemSpawnerSystem] Bắt đầu quá trình sinh vật phẩm...");

            // 1. Thu thập tất cả các điểm Spawn trên Map
            var spawnPoints = FindObjectsByType<PropSpawnPoint>(FindObjectsSortMode.None).ToList();
            if (spawnPoints.Count == 0)
            {
                Debug.LogWarning("[ItemSpawnerSystem] Không tìm thấy điểm PropSpawnPoint nào trên Map!");
                return;
            }
            
            // Đảo lộn ngẫu nhiên danh sách điểm để đồ không bao giờ ra cùng một chỗ
            Shuffle(spawnPoints);

            // Bảng đếm số lượng item đã spawn để cân bằng khi lấp điểm trống
            Dictionary<string, int> itemSpawnCounts = new Dictionary<string, int>();

            // 2. Lặp qua từng loại cấu hình từ Dashboard / Fallback
            if (spawnConfigs != null)
            {
                foreach (var config in spawnConfigs)
                {
                    // Tìm ItemData tương ứng với ID (tìm trong allItems hoặc ItemDatabase)
                    ItemData itemData = GetItemData(config.itemID);
                    if (itemData == null || itemData.dropPrefab == null)
                    {
                        Debug.LogWarning($"[ItemSpawner] Không tìm thấy ItemData hoặc dropPrefab cho ID: '{config.itemID}' (Hãy kiểm tra ID trong ItemDatabase)");
                        continue;
                    }
                    
                    int spawnedCount = 0;
                    
                    // Lặp qua các điểm spawn để tìm chỗ đặt item
                    foreach (var point in spawnPoints)
                    {
                        // Đã đủ số lượng tối đa trên bản đồ thì ngừng spawn loại này
                        if (spawnedCount >= config.maxCount) break; 
                        
                        // Nếu điểm này đã có đồ khác chiếm rồi thì bỏ qua
                        if (point.IsOccupied) continue; 
                        
                        // Kiểm tra xem điểm này có cho phép spawn loại đồ này không (nếu list trống thì cho phép tất)
                        if (point.allowedTypes.Count > 0 && !point.allowedTypes.Contains(itemData.itemType))
                        {
                            continue;
                        }

                        // Roll xúc xắc xem có ra đồ hay không dựa vào tỉ lệ
                        if (Random.Range(0f, 100f) <= config.spawnRate)
                        {
                            SpawnItemAtPoint(point, itemData);
                            spawnedCount++;
                            itemSpawnCounts[itemData.itemId] = itemSpawnCounts.GetValueOrDefault(itemData.itemId, 0) + 1;
                        }
                    }
                }
            }

            // 3. Kiểm tra còn bao nhiêu điểm spawn trống và lấp đầy
            if (fillRemainingEmptyPoints)
            {
                FillEmptySpawnPoints(spawnPoints, spawnConfigs, itemSpawnCounts);
            }
            
            int totalOccupied = spawnPoints.Count(p => p.IsOccupied);
            Debug.Log($"[ItemSpawnerSystem] Quá trình sinh vật phẩm hoàn tất. Đã lấp {totalOccupied}/{spawnPoints.Count} điểm spawn.");
        }

        /// <summary>
        /// Quét tất cả các điểm spawn chưa có đồ và tự động lấp đầy bằng các item có sẵn, ưu tiên phân bổ đều.
        /// </summary>
        private void FillEmptySpawnPoints(List<PropSpawnPoint> spawnPoints, List<ItemSpawnConfig> spawnConfigs, Dictionary<string, int> itemSpawnCounts)
        {
            var emptyPoints = spawnPoints.Where(p => !p.IsOccupied).ToList();
            if (emptyPoints.Count == 0) return;

            Debug.Log($"[ItemSpawnerSystem] Phát hiện còn {emptyPoints.Count} điểm spawn trống. Bắt đầu lấp đầy...");

            // Lấy danh sách item hợp lệ có dropPrefab
            // Ưu tiên các item có trong spawnConfigs, nếu không có thì lấy toàn bộ allItems
            List<ItemData> candidates = new List<ItemData>();
            if (spawnConfigs != null)
            {
                foreach (var cfg in spawnConfigs)
                {
                    var data = GetItemData(cfg.itemID);
                    if (data != null && data.dropPrefab != null && !candidates.Contains(data))
                    {
                        candidates.Add(data);
                    }
                }
            }

            if (candidates.Count == 0)
            {
                if (allItems != null && allItems.Count > 0)
                {
                    candidates = allItems.Where(i => i != null && i.dropPrefab != null).ToList();
                }
                else if (itemDatabase != null && itemDatabase.AllItems != null)
                {
                    candidates = itemDatabase.AllItems.Where(i => i != null && i.dropPrefab != null).ToList();
                }
            }

            if (candidates.Count == 0)
            {
                Debug.LogWarning("[ItemSpawnerSystem] Không có item nào có dropPrefab hợp lệ để lấp điểm trống!");
                return;
            }

            foreach (var point in emptyPoints)
            {
                // Ưu tiên chọn các item thỏa mãn allowedTypes của điểm spawn (nếu điểm đó có cấu hình)
                var validItems = candidates;
                if (point.allowedTypes.Count > 0)
                {
                    var matched = candidates.Where(i => point.allowedTypes.Contains(i.itemType)).ToList();
                    if (matched.Count > 0)
                    {
                        validItems = matched;
                    }
                }

                // Chọn item đang có số lượng ít nhất trên map để phân bổ đa dạng, không bị dồn 1 món
                ItemData chosenItem = validItems
                    .OrderBy(i => itemSpawnCounts.GetValueOrDefault(i.itemId, 0))
                    .ThenBy(_ => Random.value)
                    .FirstOrDefault();

                if (chosenItem != null)
                {
                    SpawnItemAtPoint(point, chosenItem);
                    itemSpawnCounts[chosenItem.itemId] = itemSpawnCounts.GetValueOrDefault(chosenItem.itemId, 0) + 1;
                    Debug.Log($"[ItemSpawnerSystem] Đã lấp điểm trống '{point.name}' bằng '{chosenItem.itemName}' ({chosenItem.itemId})");
                }
            }
        }

        private void SpawnItemAtPoint(PropSpawnPoint point, ItemData itemData)
        {
            Runner.Spawn(itemData.dropPrefab, point.transform.position, point.transform.rotation, null, (runner, obj) => {
                var interactable = obj.GetComponent<Outbreak.Interaction.ItemPickupInteractable>();
                if (interactable != null)
                {
                    interactable.InitFromInventory(itemData.itemId, 1, itemData);
                }
            });
            point.IsOccupied = true;
        }
        
        // Thuật toán đảo mảng Fisher-Yates
        private void Shuffle<T>(IList<T> list)  
        {  
            int n = list.Count;  
            while (n > 1) {  
                n--;  
                int k = Random.Range(0, n + 1);  
                T value = list[k];  
                list[k] = list[n];  
                list[n] = value;  
            }  
        }

        // DÀNH CHO TEST TRONG EDITOR
        [ContextMenu("Test Spawn Fake Data")]
        public void TestSpawnWithFakeData()
        {
            if (allItems.Count == 0)
            {
                Debug.LogWarning("[ItemSpawnerSystem] Database All Items đang trống! Hãy thêm ItemData vào.");
                return;
            }

            var fakeConfigs = new List<ItemSpawnConfig>();
            
            // Lấy 2 item đầu tiên trong database để test (hoặc 1 nếu chỉ có 1)
            for (int i = 0; i < Mathf.Min(2, allItems.Count); i++)
            {
                fakeConfigs.Add(new ItemSpawnConfig 
                { 
                    itemID = allItems[i].itemId, 
                    maxCount = 2, 
                    spawnRate = 100f 
                });
            }
            
            StartSpawning(fakeConfigs);
        }
    }
}
