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
        [Tooltip("Kéo thả tất cả các ScriptableObject ItemData vào đây để hệ thống biết Prefab nào ứng với ID nào.")]
        public List<ItemData> allItems = new List<ItemData>();
        
        private void Awake()
        {
            Instance = this;
            EnsureDatabaseItems();
        }

        private void EnsureDatabaseItems()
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
                var data = allItems.FirstOrDefault(x => x != null && x.itemId == id);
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

                // Tự động spawn 1 cụm 3 phế phẩm ngay gần vị trí ban đầu sau 1s để test thuận tiện
                StartCoroutine(AutoSpawnScrapTestRoutine());
            }
        }

        private System.Collections.IEnumerator AutoSpawnScrapTestRoutine()
        {
            yield return new WaitForSeconds(1.5f);
            SpawnTestScrapItemsInFrontOfPlayer();
        }

        // Hàm này sẽ được gọi khi Game/Match bắt đầu (VD: từ GameManager)
        public void StartSpawning(List<ItemSpawnConfig> spawnConfigs)
        {
            // Chỉ Host/Server mới có quyền đẻ vật phẩm
            if (!HasStateAuthority) return; 
            
            Debug.Log("[ItemSpawnerSystem] Bắt đầu quá trình sinh vật phẩm...");

            // 1. Thu thập tất cả các điểm Spawn trên Map
            var spawnPoints = FindObjectsByType<PropSpawnPoint>(FindObjectsSortMode.None).ToList();
            
            // Đảo lộn ngẫu nhiên danh sách điểm để đồ không bao giờ ra cùng một chỗ
            Shuffle(spawnPoints);

            // 2. Lặp qua từng loại cấu hình từ Dashboard
            foreach (var config in spawnConfigs)
            {
                // Tìm ItemData tương ứng với ID
                ItemData itemData = allItems.FirstOrDefault(i => i.itemId == config.itemID);
                if (itemData == null || itemData.dropPrefab == null)
                {
                    Debug.LogWarning($"[ItemSpawner] Không tìm thấy ItemData hoặc dropPrefab cho ID: {config.itemID}");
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
                        // Sinh vật phẩm ra Map (chú ý: phải có NetworkObject)
                        Runner.Spawn(itemData.dropPrefab, point.transform.position, point.transform.rotation, null, (runner, obj) => {
                            var interactable = obj.GetComponent<Outbreak.Interaction.ItemPickupInteractable>();
                            if (interactable != null)
                            {
                                // Gọi hàm này để báo cho script biết là Item này vừa được sinh ra động (cần rớt xuống đất)
                                // và truyền ItemID chuẩn xác vào luôn.
                                interactable.InitFromInventory(itemData.itemId, 1, itemData);
                            }
                        });
                        
                        point.IsOccupied = true;
                        spawnedCount++;
                    }
                }
            }
            
            Debug.Log("[ItemSpawnerSystem] Quá trình sinh vật phẩm hoàn tất.");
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
