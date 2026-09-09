using Fusion;
using UnityEngine;
using Outbreak.Inventory;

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
            // Nếu đặt sẵn ngoài map (không qua Drop/Throw), khởi tạo Networked properties từ Inspector
            if (HasStateAuthority && NetworkItemId.ToString() == string.Empty)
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

        public override string GetInteractionPrompt(PlayerController player)
        {
            string dName = NetworkItemName.ToString() != string.Empty ? NetworkItemName.ToString() : itemName;
            int dAmt = NetworkAmount > 0 ? NetworkAmount : amount;
            return $"[E] Nhặt {dName} x{dAmt}";
        }

        public override void OnInteract(PlayerController player)
        {
            if (Runner != null && Runner.IsServer && Object != null && Object.IsValid)
            {
                string currentId = NetworkItemId.ToString() != string.Empty ? NetworkItemId.ToString() : itemId;
                int currentAmt = NetworkAmount > 0 ? NetworkAmount : amount;
                string currentName = NetworkItemName.ToString() != string.Empty ? NetworkItemName.ToString() : itemName;

                Debug.Log($"[ItemPickup] {player.name} nhặt {currentName} (ID: {currentId}, x{currentAmt})");

                var inventory = player.GetComponent<InventoryManager>();
                if (inventory != null)
                {
                    bool added = inventory.AddItem(currentId, currentAmt);
                    if (added)
                    {
                        Runner.Despawn(Object);
                    }
                    else
                    {
                        Debug.LogWarning("[ItemPickup] Inventory đầy, không thể nhặt!");
                    }
                }
            }
            else
            {
                // Fallback ngoài mạng (test offline)
                Destroy(gameObject);
            }
        }
    }
}
