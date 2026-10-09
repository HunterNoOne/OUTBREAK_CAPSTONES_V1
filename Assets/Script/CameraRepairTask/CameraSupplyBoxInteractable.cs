using System;
using UnityEngine;
using Outbreak.Interaction;
using Outbreak.Inventory;
using OUTBREAK.Game;

namespace Outbreak.CameraRepairTask
{
    public enum SupplyItemType
    {
        Tool,           // Hộp Đồ Nghề
        CameraGlass     // Hộp Lớp Kính Camera
    }

    /// <summary>
    /// Gắn lên 3D Cube (Hộp đồ nghề hoặc Hộp lớp kính camera):
    /// - Không tạo Canvas.
    /// - Người chơi (Survivor / DCA) tiến lại gần bấm [E] -> Nhận vật phẩm vào slot của inventory.
    /// - Người chơi có thể cầm đồ nghề hoặc kính camera trên tay.
    /// </summary>
    public class CameraSupplyBoxInteractable : MonoBehaviour, IInteractable
    {
        [Header("Supply Box Settings")]
        [Tooltip("Chọn loại vật phẩm cấp phát từ hộp này")]
        [SerializeField] private SupplyItemType supplyType = SupplyItemType.Tool;

        [Tooltip("ID vật phẩm cấp trong Inventory (khớp với ItemData)")]
        [SerializeField] private string itemId = "item_repair_tool";

        [Tooltip("Tên hiển thị của vật phẩm")]
        [SerializeField] private string itemName = "Đồ Nghề Sửa Chữa";

        [Tooltip("Khoảng cách tối đa để tương tác (mét)")]
        [SerializeField] private float interactionDistance = 3.5f;

        [Tooltip("Số lượng cấp mỗi lần bấm E")]
        [SerializeField] private int amountPerTake = 1;

        // ── IInteractable ────────────────────────────────────────────────
        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        private void Awake()
        {
            EnsureCollider();
            ConfigureBySupplyType();
        }

        private void OnValidate()
        {
            ConfigureBySupplyType();
        }

        private void ConfigureBySupplyType()
        {
            if (supplyType == SupplyItemType.Tool)
            {
                if (string.IsNullOrEmpty(itemId) || itemId == "item_camera_glass")
                    itemId = CameraRepairInteraction.ITEM_TOOL_ID;
                if (string.IsNullOrEmpty(itemName) || itemName.Contains("Kính"))
                    itemName = "Đồ Nghề Sửa Chữa";
            }
            else
            {
                if (string.IsNullOrEmpty(itemId) || itemId == "item_repair_tool")
                    itemId = CameraRepairInteraction.ITEM_GLASS_ID;
                if (string.IsNullOrEmpty(itemName) || itemName.Contains("Nghề"))
                    itemName = "Lớp Kính Camera";
            }
        }

        private void EnsureCollider()
        {
            Collider col = GetComponent<Collider>();
            if (col == null)
            {
                BoxCollider box = gameObject.AddComponent<BoxCollider>();
                box.size = Vector3.one;
                box.center = Vector3.zero;
            }
        }

        public bool CanInteract(PlayerController player)
        {
            if (player == null) return false;

            // Kiểm tra Role Survivor hoặc DCA
            var state = player.GetComponent<PlayerState>();
            if (state != null && state.IsNetworkReady)
            {
                if (!state.IsSurvivor && !state.IsDCA) return false;
            }

            // Kiểm tra khoảng cách
            if (Vector3.Distance(transform.position, player.transform.position) > interactionDistance)
                return false;

            // Kiểm tra túi đồ có bị đầy không
            var inv = player.GetComponent<InventoryManager>();
            if (inv != null && !inv.CanAddItem(itemId, amountPerTake))
            {
                return false;
            }

            return true;
        }

        public string GetInteractionPrompt(PlayerController player)
        {
            var state = player != null ? player.GetComponent<PlayerState>() : null;
            if (state != null && state.IsNetworkReady && !state.IsSurvivor && !state.IsDCA)
            {
                return string.Empty;
            }

            var inv = player != null ? player.GetComponent<InventoryManager>() : null;
            if (inv != null)
            {
                if (!inv.CanAddItem(itemId, amountPerTake))
                {
                    return "[E] Túi đồ đã đầy!";
                }

                if (inv.HasItem(itemId))
                {
                    return $"[E] Bạn đã có {itemName} trong túi";
                }
            }

            return $"[E] Lấy {itemName}";
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player)) return;

            var inv = player.GetComponent<InventoryManager>();
            if (inv == null) return;

            Debug.Log($"[CameraSupplyBox] Người chơi {player.name} bấm E lấy {itemName} (ID: {itemId})");

            // Thêm vật phẩm vào kho đồ (an toàn mạng bằng RequestAddItem)
            inv.RequestAddItem(itemId, amountPerTake);
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }
    }
}
