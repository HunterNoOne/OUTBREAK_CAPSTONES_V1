using System;
using UnityEngine;
using Outbreak.Interaction;
using Outbreak.Inventory;
using OUTBREAK.Game;

namespace Outbreak.CameraRepairTask
{
    /// <summary>
    /// Gắn lên GameObject Camera (LAB3_CCTV_....).
    /// Triển khai IInteractable cho nhiệm vụ Sửa Camera:
    /// - Chỉ Role Survivor và DCA mới được tương tác (offline test cho phép).
    /// - Nếu thiếu 1 trong 2 hoặc thiếu cả 2 món đồ:
    ///     -> Hiện "[E] Cần phải có đồ nghề và lớp kính camera" (không cho sửa).
    /// - Nếu đủ cả 2 món đồ (Đồ nghề + Lớp kính camera):
    ///     -> Hiện "[E] Tiến hành sửa camera" (Bấm và giữ E trong 8 giây).
    /// - Sau khi giữ E đủ 8 giây:
    ///     -> Hoàn thành nhiệm vụ, TV_RawImage bị tắt sẽ bật trở lại.
    /// </summary>
    public class CameraRepairInteraction : MonoBehaviour, IInteractable
    {
        [Header("Camera Info")]
        [SerializeField] private int cameraIndex = -1;
        [SerializeField] private string cameraName;
        [SerializeField] private bool isBroken = false;
        [SerializeField] private bool isRepaired = false;

        [Header("Settings")]
        [Tooltip("Khoảng cách tương tác với camera (mét)")]
        [SerializeField] private float interactionDistance = 4.5f;

        [Tooltip("Thời gian giữ E để sửa camera (giây)")]
        [SerializeField] private float repairDuration = 8f;

        [Tooltip("Có tiêu thụ lớp kính sau khi sửa xong không")]
        [SerializeField] private bool consumeGlassOnRepair = true;

        [Tooltip("Có tiêu thụ hộp đồ nghề sau khi sửa xong không")]
        [SerializeField] private bool consumeToolOnRepair = false;

        // IDs định danh vật phẩm
        public const string ITEM_TOOL_ID = "item_repair_tool";
        public const string ITEM_GLASS_ID = "item_camera_glass";

        private CameraRepairTaskManager _manager;

        // ── IInteractable ────────────────────────────────────────────────
        public InteractType InteractionType => InteractType.Hold;
        public float HoldDuration => repairDuration;

        public bool IsBroken => isBroken;
        public bool IsRepaired => isRepaired;

        private void Awake()
        {
            EnsureTriggerCollider();
        }

        public void Configure(int index, string name, CameraRepairTaskManager manager)
        {
            cameraIndex = index;
            cameraName = name;
            _manager = manager;
        }

        public void SetBrokenState(bool broken)
        {
            isBroken = broken;
            isRepaired = false;
        }

        public void MarkRepaired()
        {
            isRepaired = true;
            isBroken = false;
        }

        private void EnsureTriggerCollider()
        {
            Collider[] colliders = GetComponentsInChildren<Collider>();
            bool hasCol = false;
            foreach (var col in colliders)
            {
                if (col != null)
                {
                    hasCol = true;
                    break;
                }
            }

            if (!hasCol)
            {
                BoxCollider box = gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(3.0f, 3.0f, 3.0f);
                box.center = Vector3.zero;
            }
        }

        public bool CanInteract(PlayerController player)
        {
            if (player == null || !isBroken || isRepaired) return false;

            // Kiểm tra Role Survivor hoặc DCA
            var state = player.GetComponent<PlayerState>();
            if (state != null && state.IsNetworkReady)
            {
                if (!state.IsSurvivor && !state.IsDCA) return false;
            }

            // Kiểm tra khoảng cách
            if (Vector3.Distance(transform.position, player.transform.position) > interactionDistance)
                return false;

            // Chỉ cho phép bắt đầu giữ E khi có ĐỦ CẢ 2 MÓN ĐỒ
            bool hasTool = HasItem(player, ITEM_TOOL_ID, "tool");
            bool hasGlass = HasItem(player, ITEM_GLASS_ID, "glass");

            return hasTool && hasGlass;
        }

        public string GetInteractionPrompt(PlayerController player)
        {
            if (!isBroken) return string.Empty;
            if (isRepaired) return "[E] Camera đã được sửa chữa ✓";

            // Kiểm tra Role
            var state = player != null ? player.GetComponent<PlayerState>() : null;
            if (state != null && state.IsNetworkReady && !state.IsSurvivor && !state.IsDCA)
            {
                return string.Empty;
            }

            bool hasTool = HasItem(player, ITEM_TOOL_ID, "tool");
            bool hasGlass = HasItem(player, ITEM_GLASS_ID, "glass");

            // Nếu thiếu 1 trong 2 hoặc thiếu cả 2 món đồ
            if (!hasTool || !hasGlass)
            {
                return "[E] Cần phải có đồ nghề và lớp kính camera";
            }

            // Nếu đủ cả 2 món đồ
            return "[E] Tiến hành sửa camera";
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player)) return;

            Debug.Log($"[CameraRepairInteraction] Người chơi {player.name} đã hoàn tất 8 giây sửa camera {cameraName}!");

            isRepaired = true;
            isBroken = false;

            // Tiêu thụ vật phẩm
            var inv = player.GetComponent<InventoryManager>();
            if (inv != null)
            {
                if (consumeGlassOnRepair)
                {
                    inv.RequestRemoveItemById(ITEM_GLASS_ID, 1);
                }
                if (consumeToolOnRepair)
                {
                    inv.RequestRemoveItemById(ITEM_TOOL_ID, 1);
                }
            }

            // Báo cáo cho Manager để bật lại TV_RawImage và báo cáo TaskManager
            if (_manager == null) _manager = CameraRepairTaskManager.Instance;
            if (_manager != null)
            {
                _manager.CompleteCameraRepair();
            }
        }

        public void OnHoldProgress(PlayerController player, float progress)
        {
            // Được gọi liên tục từ 0.0 -> 1.0 trong 8s bởi PlayerInteractionDetector
        }

        public void OnCancelInteract(PlayerController player)
        {
            // Huỷ khi nhả phím giữa chừng
        }

        private bool HasItem(PlayerController player, string specificId, string keyword)
        {
            if (player == null) return false;
            var inv = player.GetComponent<InventoryManager>();
            if (inv == null) return false;

            for (int i = 0; i < InventoryManager.INVENTORY_SIZE; i++)
            {
                var item = inv.Items[i];
                if (!item.IsEmpty)
                {
                    string id = item.ItemId.ToString();
                    if (string.Equals(id, specificId, StringComparison.OrdinalIgnoreCase)
                        || id.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
