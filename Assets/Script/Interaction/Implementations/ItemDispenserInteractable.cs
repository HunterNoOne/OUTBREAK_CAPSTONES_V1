using Fusion;
using UnityEngine;
using Outbreak.Inventory;

namespace Outbreak.Interaction
{
   
    public class ItemDispenserInteractable : NetworkInteractableObject
    {
        [Header("Dispenser Settings")]
        [Tooltip("ID của vật phẩm sẽ cấp (trong Database)")]
        [SerializeField] private string itemId = "item_coal";
        
        [Tooltip("Tên vật phẩm để hiển thị")]
        [SerializeField] private string itemName = "Than";
        
        [Tooltip("Số lượng vật phẩm mỗi lần lấy")]
        [SerializeField] private int amountPerDispense = 1;

        [Tooltip("Tổng số lần có thể lấy (hết thì không lấy được nữa)")]
        [SerializeField] private int maxTotalDispenses = 5;

        [Networked] public int NetworkRemainingDispenses { get; set; }

        /// <summary>
        /// Danh sách toàn bộ ItemDispenserInteractable đang active trong scene (Zero-GC registry cho Radar/UI).
        /// </summary>
        public static readonly System.Collections.Generic.List<ItemDispenserInteractable> AllDispensers = new System.Collections.Generic.List<ItemDispenserInteractable>();

        private void OnEnable()
        {
            if (!AllDispensers.Contains(this))
                AllDispensers.Add(this);
        }

        private void OnDisable()
        {
            AllDispensers.Remove(this);
        }

        private void Awake()
        {
            interactionType = InteractType.Instant; 
        }

        public override void Spawned()
        {
            base.Spawned();
            
            if (HasStateAuthority)
            {
                NetworkRemainingDispenses = maxTotalDispenses;
            }
        }

        public override bool CanInteract(PlayerController player)
        {
            if (!base.CanInteract(player)) return false;

            if (NetworkRemainingDispenses <= 0) return false;

            var inv = player.GetComponent<InventoryManager>();
            if (inv != null && !inv.CanAddItem(itemId, amountPerDispense))
            {
                return false;
            }

            return true;
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (NetworkRemainingDispenses <= 0)
            {
                return $"[Trống] Không còn {itemName}";
            }

            var inv = player != null ? player.GetComponent<InventoryManager>() : null;
            if (inv != null && !inv.CanAddItem(itemId, amountPerDispense))
            {
                return $"[Kho đồ đầy] Không thể lấy thêm {itemName}";
            }

            if (interactionType == InteractType.Hold)
            {
                return $"Giữ [E] Lấy {itemName} (Còn {NetworkRemainingDispenses} phần)";
            }

            return $"[E] Lấy {itemName} (Còn {NetworkRemainingDispenses} phần)";
        }

        public override void OnInteract(PlayerController player)
        {
            if (Runner != null && Runner.IsServer && Object != null && Object.IsValid)
            {
                if (NetworkRemainingDispenses <= 0) return;

                var inventory = player.GetComponent<InventoryManager>();
                if (inventory != null)
                {
                    if (!inventory.CanAddItem(itemId, amountPerDispense))
                    {
                        Debug.LogWarning($"[ItemDispenser] Kho đồ {player.name} đã đầy, từ chối cấp {itemName}!");
                        return;
                    }

                    bool added = inventory.AddItem(itemId, amountPerDispense);
                    if (added)
                    {
                        NetworkRemainingDispenses--;
                        Debug.Log($"[ItemDispenser] {player.name} đã lấy {itemName} x{amountPerDispense}. Cấp phát còn lại: {NetworkRemainingDispenses}");
                    }
                }
            }
        }
    }
}
