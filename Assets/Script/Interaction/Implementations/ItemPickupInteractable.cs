using Fusion;
using Outbreak.Crafting;
using UnityEngine;
using Outbreak.Inventory;
using OUTBREAK.Game;

namespace Outbreak.Interaction
{
    /// <summary>
    /// Vật phẩm nằm ngoài thế giới 3D. Người chơi nhấn [E] để nhặt.
    /// Cũng được dùng khi Drop/Throw từ Inventory → tự khởi tạo bằng InitFromInventory().
    /// </summary>
    public class ItemPickupInteractable : NetworkInteractableObject
    {
        [Header("Item Data")]
        [SerializeField] private string itemId   = "item_medkit";
        [SerializeField] private string itemName = "Băng Gạc Y Tế";
        [SerializeField] private int    amount   = 1;

        [Header("World Pickup Physics")]
        [Tooltip("Bật cho object được tạo từ Drop/Throw. Object đặt sẵn trong map sẽ đứng yên.")]
        [SerializeField] private bool simulatePhysicsOnSpawn;

        [Networked] public NetworkString<_32> NetworkItemId { get; set; }
        [Networked] public NetworkString<_64> NetworkItemName { get; set; }
        [Networked] public int NetworkAmount { get; set; }
        [Networked] public float NetworkDurability { get; set; } // Lượng pin lưu trên mạng

        // Runtime reference (điền khi được spawn từ Drop/Throw)
        private ItemData _itemData;
        private string _currentItemId;
        private string _currentItemName;
        private int _currentAmount;

        public string ItemId => CurrentItemId;
        public string ItemName => CurrentItemName;
        private string CurrentItemId => !string.IsNullOrEmpty(_currentItemId) ? _currentItemId : itemId;
        private string CurrentItemName => !string.IsNullOrEmpty(_currentItemName) ? _currentItemName : itemName;
        private int CurrentAmount => _currentAmount > 0 ? _currentAmount : amount;

        /// <summary>
        /// Danh sách toàn bộ ItemPickupInteractable đang active trong scene (Zero-GC registry cho Radar/UI).
        /// </summary>
        public static readonly System.Collections.Generic.List<ItemPickupInteractable> AllPickups = new System.Collections.Generic.List<ItemPickupInteractable>();

        private void OnEnable()
        {
            if (!AllPickups.Contains(this))
                AllPickups.Add(this);
        }

        private void OnDisable()
        {
            AllPickups.Remove(this);
        }

        private void Awake()
        {
            interactionType = InteractType.Instant;
            _currentItemId = itemId;
            _currentItemName = itemName;
            _currentAmount = amount;
            if (GetComponent<InteractableOutline>() == null)
            {
                gameObject.AddComponent<InteractableOutline>();
            }
        }

        public override void Spawned()
        {
            base.Spawned();

            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                // Chỉ StateAuthority (Host) mới chạy vật lý mô phỏng trọng lực/va chạm.
                // Các client khác chuyển sang kinematic để NetworkTransform đồng bộ vị trí mượt mà, tránh rung giật.
                rb.isKinematic = !HasStateAuthority || !simulatePhysicsOnSpawn;
            }

            // Nếu đặt sẵn ngoài map (không qua Drop/Throw), khởi tạo Networked properties từ Inspector
            if (HasStateAuthority)
            {
                ClassifySeedBag();
                if (string.IsNullOrEmpty(NetworkItemId.ToString()))
                {
                    NetworkItemId = itemId;
                    NetworkItemName = itemName;
                    NetworkAmount = amount;
                    NetworkDurability = 100f;
                }
            }
            SyncRuntimeCache();
        }

        private void ClassifySeedBag()
        {
            if (itemId != PlantPotInteractable.SeedItemId && itemId != "item_seed") return;
            int kind = Mathf.Abs(Mathf.RoundToInt(transform.position.x + transform.position.z * 2f)) % 3;
            switch (kind)
            {
                case 0:
                    itemId = "item_seed_mint";
                    itemName = "Hạt bạc hà";
                    break;
                case 1:
                    itemId = "item_seed_aloe";
                    itemName = "Hạt nha đam";
                    break;
                default:
                    itemId = "item_seed_herb";
                    itemName = "Hạt thảo dược";
                    break;
            }
            _currentItemId = itemId;
            _currentItemName = itemName;
        }

        public override void Render()
        {
            // Render only runs for a valid spawned NetworkBehaviour, so this is the
            // only place UI-facing cache reads Networked properties.
            SyncRuntimeCache();
        }

        private void SyncRuntimeCache()
        {
            string networkId = NetworkItemId.ToString();
            string networkName = NetworkItemName.ToString();
            if (!string.IsNullOrEmpty(networkId)) _currentItemId = networkId;
            if (!string.IsNullOrEmpty(networkName)) _currentItemName = networkName;
            if (NetworkAmount > 0) _currentAmount = NetworkAmount;
        }

        /// <summary>
        /// Gọi sau khi Spawn() để gán dữ liệu từ ô Inventory khi người chơi Drop/Throw.
        /// </summary>
        public void InitFromInventory(string id, int qty, ItemData data, float durability = 100f)
        {
            itemId    = id;
            amount    = qty;
            _itemData = data;
            itemName  = data != null ? data.itemName : id;
            simulatePhysicsOnSpawn = true;
            _currentItemId = id;
            _currentItemName = itemName;
            _currentAmount = qty;

            Rigidbody body = GetComponent<Rigidbody>();
            if (body != null && HasStateAuthority)
            {
                body.isKinematic = false;
                body.WakeUp();
            }
            
            if (Object != null && Object.IsValid && HasStateAuthority)
            {
                NetworkItemId = id;
                NetworkAmount = qty;
                NetworkItemName = itemName;
                NetworkDurability = durability;
            }
        }

        public override bool CanInteract(PlayerController player)
        {
            if (!CanPickUpItems(player)) return false;

            Vector3 playerPos = player.transform.position;
            if (Vector3.Distance(transform.position, playerPos) > Mathf.Max(maxInteractionDistance, 3.5f))
                return false;

            var inv = player.GetComponent<InventoryManager>();
            if (inv != null)
            {
                string currentId = CurrentItemId;
                int currentAmt = CurrentAmount;
                if (!inv.CanAddItem(currentId, currentAmt))
                {
                    return false;
                }
            }

            return true;
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (!CanPickUpItems(player)) return string.Empty;

            string dName = CurrentItemName;
            int dAmt = CurrentAmount;

            var inv = player != null ? player.GetComponent<InventoryManager>() : null;
            if (inv != null)
            {
                string currentId = CurrentItemId;
                if (!inv.CanAddItem(currentId, dAmt))
                {
                    if (inv.IsFull())
                    {
                        return $"[Túi đồ đầy] Không thể nhặt thêm {dName}";
                    }
                    return $"[Không thể nhặt] {dName}";
                }
            }

            return $"[E] Nhặt {dName} x{dAmt}";
        }

        public override void OnInteract(PlayerController player)
        {
            if (!CanPickUpItems(player)) return;

            string currentId = CurrentItemId;
            int currentAmt = CurrentAmount;
            string currentName = CurrentItemName;

            var inventory = player != null ? player.GetComponent<InventoryManager>() : null;
            if (inventory == null) return;

            if (!inventory.CanAddItem(currentId, currentAmt))
            {
                Debug.LogWarning($"[ItemPickup] Túi đồ {player.name} đã đầy hoặc không thể thêm {currentName}!");
                return;
            }

            // 1. Chạy trên mạng Photon Fusion (Host/Server giữ StateAuthority)
            if (Runner != null && Object != null && Object.IsValid)
            {
                if (HasStateAuthority)
                {
                    ExecutePickup(player, inventory);
                }
                else
                {
                    var netObj = player.GetComponent<NetworkObject>();
                    if (netObj != null && netObj.IsValid)
                    {
                        RPC_RequestPickup(netObj);
                    }
                }
            }
            else
            {
                // 2. Chạy Offline / Singleplayer / Test scene trong Editor
                bool added = inventory.AddItem(currentId, currentAmt, 100f);
                if (added)
                {
                    Debug.Log($"[ItemPickup] {player.name} nhặt thành công {currentName} (ID: {currentId}, x{currentAmt}) [Offline Mode]");
                    Destroy(gameObject);
                }
                else
                {
                    Debug.LogWarning("[ItemPickup] Không thể thêm vào kho đồ (Offline)!");
                }
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestPickup(NetworkObject playerNetObj, RpcInfo info = default)
        {
            if (playerNetObj == null || !playerNetObj.IsValid) return;
            PlayerController player = playerNetObj.GetComponent<PlayerController>();
            if (player == null) return;
            var inventory = player.GetComponent<InventoryManager>();
            if (inventory == null) return;

            string currentId = CurrentItemId;
            int currentAmt = CurrentAmount;
            if (!inventory.CanAddItem(currentId, currentAmt)) return;

            ExecutePickup(player, inventory);
        }

        private void ExecutePickup(PlayerController player, InventoryManager inventory)
        {
            string currentId = CurrentItemId;
            int currentAmt = CurrentAmount;
            string currentName = CurrentItemName;

            bool added = inventory.AddItem(currentId, currentAmt, NetworkDurability);
            if (added)
            {
                Debug.Log($"[ItemPickup] {player.name} nhặt thành công {currentName} (ID: {currentId}, x{currentAmt}, Pin: {NetworkDurability})");
                Runner.Despawn(Object);
            }
            else
            {
                Debug.LogWarning("[ItemPickup] Không thể thêm vào kho đồ!");
            }
        }

        private static bool CanPickUpItems(PlayerController player)
        {
            if (player == null) return false;
            PlayerState state = player.GetComponent<PlayerState>();
            // Chỉ chặn nhặt nếu người chơi đã bị biến đổi thành quái vật Infected
            if (state != null && state.IsInfected) return false;
            return true;
        }

        public override void FixedUpdateNetwork()
        {
            base.FixedUpdateNetwork();

            if (!HasStateAuthority) return;

            // Bảo vệ chống rơi xuyên map vào void (Void recovery an toàn)
            if (transform.position.y < -15f)
            {
                Vector3 rayOrigin = new Vector3(transform.position.x, 15f, transform.position.z);
                if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 50f, ~0, QueryTriggerInteraction.Ignore))
                {
                    transform.position = hit.point + Vector3.up * 0.2f;
                }
                else
                {
                    transform.position = new Vector3(transform.position.x, 0.5f, transform.position.z);
                }

                var rb = GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }
        }
    }
}
