using Fusion;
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

        [Networked] public NetworkString<_32> NetworkItemId { get; set; }
        [Networked] public NetworkString<_64> NetworkItemName { get; set; }
        [Networked] public int NetworkAmount { get; set; }

        // Runtime reference (điền khi được spawn từ Drop/Throw)
        private ItemData _itemData;

        private void Awake()
        {
            interactionType = InteractType.Instant;
        }

        public override void Spawned()
        {
            base.Spawned();

            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                // Chỉ StateAuthority (Host) mới chạy vật lý mô phỏng trọng lực/va chạm.
                // Các client khác chuyển sang kinematic để NetworkTransform đồng bộ vị trí mượt mà, tránh rung giật.
                rb.isKinematic = !HasStateAuthority;
            }

            // Nếu đặt sẵn ngoài map (không qua Drop/Throw), khởi tạo Networked properties từ Inspector
            if (HasStateAuthority && string.IsNullOrEmpty(NetworkItemId.ToString()))
            {
                NetworkItemId = itemId;
                NetworkItemName = itemName;
                NetworkAmount = amount;
            }
        }

        /// <summary>
        /// Gọi sau khi Spawn() để gán dữ liệu từ ô Inventory khi người chơi Drop/Throw.
        /// </summary>
        public void InitFromInventory(string id, int qty, ItemData data)
        {
            itemId    = id;
            amount    = qty;
            _itemData = data;
            itemName  = data != null ? data.itemName : id;
            
            if (Object != null && HasStateAuthority)
            {
                NetworkItemId = id;
                NetworkAmount = qty;
                NetworkItemName = itemName;
            }
        }

        public override bool CanInteract(PlayerController player)
        {
            if (player == null) return false;

            PlayerState playerState = player.GetComponent<PlayerState>();
            if (playerState != null && playerState.IsInfected)
                return false;

            Vector3 playerPos = player.transform.position;
            if (Vector3.Distance(transform.position, playerPos) > Mathf.Max(maxInteractionDistance, 3.5f))
                return false;

            var inv = player.GetComponent<InventoryManager>();
            if (inv != null)
            {
                string currentId = !string.IsNullOrEmpty(NetworkItemId.ToString()) ? NetworkItemId.ToString() : itemId;
                int currentAmt = NetworkAmount > 0 ? NetworkAmount : amount;
                if (!inv.CanAddItem(currentId, currentAmt))
                {
                    return false;
                }
            }

            return true;
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            string dName = !string.IsNullOrEmpty(NetworkItemName.ToString()) ? NetworkItemName.ToString() : itemName;
            int dAmt = NetworkAmount > 0 ? NetworkAmount : amount;

            var inv = player != null ? player.GetComponent<InventoryManager>() : null;
            if (inv != null)
            {
                string currentId = !string.IsNullOrEmpty(NetworkItemId.ToString()) ? NetworkItemId.ToString() : itemId;
                if (!inv.CanAddItem(currentId, dAmt))
                {
                    return $"[Kho đồ đầy 4/4] Không thể nhặt thêm {dName}";
                }
            }

            return $"[E] Nhặt {dName} x{dAmt}";
        }

        public override void OnInteract(PlayerController player)
        {
            PlayerState playerState = player != null ? player.GetComponent<PlayerState>() : null;
            if (playerState != null && playerState.IsInfected)
                return;

            if (Runner != null && Runner.IsServer && Object != null && Object.IsValid)
            {
                string currentId = !string.IsNullOrEmpty(NetworkItemId.ToString()) ? NetworkItemId.ToString() : itemId;
                int currentAmt = NetworkAmount > 0 ? NetworkAmount : amount;
                string currentName = !string.IsNullOrEmpty(NetworkItemName.ToString()) ? NetworkItemName.ToString() : itemName;

                var inventory = player.GetComponent<InventoryManager>();
                if (inventory != null)
                {
                    if (!inventory.CanAddItem(currentId, currentAmt))
                    {
                        Debug.LogWarning($"[ItemPickup] Kho đồ {player.name} đã đầy 4 ô, từ chối nhặt {currentName}!");
                        return;
                    }

                    bool added = inventory.AddItem(currentId, currentAmt);
                    if (added)
                    {
                        Debug.Log($"[ItemPickup] {player.name} nhặt thành công {currentName} (ID: {currentId}, x{currentAmt})");
                        Runner.Despawn(Object);
                    }
                    else
                    {
                        Debug.LogWarning("[ItemPickup] Không thể thêm vào kho đồ!");
                    }
                }
            }
        }

        public override void FixedUpdateNetwork()
        {
            base.FixedUpdateNetwork();

            if (!HasStateAuthority) return;

            // Bảo vệ chống rơi xuyên sàn hoặc văng ra ngoài không gian (Anti-fall through floor)
            if (transform.position.y < -0.5f)
            {
                Vector3 rayOrigin = new Vector3(transform.position.x, 5f, transform.position.z);
                if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 25f, ~0, QueryTriggerInteraction.Ignore))
                {
                    transform.position = hit.point + Vector3.up * 0.15f;
                }
                else
                {
                    transform.position = new Vector3(transform.position.x, 0.15f, transform.position.z);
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
