using System;
using UnityEngine;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Inventory;
using OUTBREAK.Game;

namespace Outbreak.CameraRepairTask
{
    public class CameraRepairInteraction : NetworkInteractableObject
    {
        [Header("Camera Info")]
        [SerializeField] private int cameraIndex = -1;
        public string cameraName;
        
        [SerializeField] private bool isBroken = false;
        [SerializeField] private bool isRepaired = false;

        [Header("Settings")]
        [Tooltip("Có tiêu thụ lớp kính sau khi sửa xong không")]
        [SerializeField] private bool consumeGlassOnRepair = true;

        [Tooltip("Có tiêu thụ hộp đồ nghề sau khi sửa xong không")]
        [SerializeField] private bool consumeToolOnRepair = false;

        public const string ITEM_TOOL_ID = "item_repair_tool";
        public const string ITEM_GLASS_ID = "item_camera_glass";

        private CameraRepairTaskManager _manager;

        public bool IsBroken => isBroken;
        public bool IsRepaired => isRepaired;

        private void Awake()
        {
            interactionType = InteractType.Hold;
            maxInteractionDistance = 10.0f;
            holdDuration = 8.0f;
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

        public override bool CanInteract(PlayerController player)
        {
            if (!base.CanInteract(player)) return false;
            if (!isBroken || isRepaired) return false;

            var state = player.GetComponent<PlayerState>();
            if (state != null && state.IsNetworkReady)
            {
                if (!state.IsSurvivor && !state.IsDCA) return false;
            }

            bool hasTool = HasItem(player, ITEM_TOOL_ID, "tool");
            bool hasGlass = HasItem(player, ITEM_GLASS_ID, "glass");

            return hasTool && hasGlass;
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (!isBroken) return string.Empty;
            if (isRepaired) return "[E] Camera đã được sửa chữa ✓";

            var state = player != null ? player.GetComponent<PlayerState>() : null;
            if (state != null && state.IsNetworkReady && !state.IsSurvivor && !state.IsDCA)
            {
                return string.Empty;
            }

            bool hasTool = HasItem(player, ITEM_TOOL_ID, "tool");
            bool hasGlass = HasItem(player, ITEM_GLASS_ID, "glass");

            if (!hasTool || !hasGlass)
            {
                return "[E] Cần phải có đồ nghề và lớp kính camera";
            }

            return $"Giữ [E] Tiến hành sửa camera";
        }

        public override void OnInteract(PlayerController player)
        {
            if (!CanInteract(player)) return;

            Debug.Log($"[CameraRepairInteraction] Người chơi {player.name} đã hoàn tất sửa camera {cameraName}!");

            isRepaired = true;
            isBroken = false;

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

            if (_manager == null) _manager = CameraRepairTaskManager.Instance;
            if (_manager != null)
            {
                _manager.CompleteCameraRepair();
            }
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
