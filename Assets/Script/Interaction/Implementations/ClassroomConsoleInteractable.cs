using Fusion;
using UnityEngine;
using Outbreak.Interaction;
using Outbreak.Game.Classroom;

namespace Outbreak.Game.Interaction
{
    /// <summary>
    /// Máy phân tích tài liệu y tế.
    /// Yêu cầu có Tài Liệu để kích hoạt sự kiện lớp học (đếm ngược 30s).
    /// </summary>
    public class ClassroomConsoleInteractable : NetworkInteractableObject
    {
        [Header("Console Settings")]
        [Tooltip("Vật phẩm cần thiết để khởi động máy phân tích")]
        [SerializeField] private string requiredItemId = "item_document";

        private void Awake()
        {
            interactionType = InteractType.Hold;
            holdDuration = 2.0f;
            promptMessage = "Phân tích tài liệu";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (!base.CanInteract(player)) return false;

            // Nếu sự kiện đang chạy hoặc đã chạy xong thì không cho tương tác nữa
            if (ClassroomEventManager.Instance != null && ClassroomEventManager.Instance.CurrentState != ClassroomEventManager.ClassroomState.Idle)
                return false;

            // Kiểm tra vật phẩm
            if (!string.IsNullOrEmpty(requiredItemId))
            {
                if (player.Inventory == null || !player.Inventory.HasItem(requiredItemId))
                {
                    return false;
                }
            }

            return true;
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (ClassroomEventManager.Instance != null && ClassroomEventManager.Instance.CurrentState != ClassroomEventManager.ClassroomState.Idle)
            {
                return "Máy đang hoạt động";
            }

            if (!string.IsNullOrEmpty(requiredItemId))
            {
                if (player.Inventory == null || !player.Inventory.HasItem(requiredItemId))
                {
                    return $"Cần [Tài Liệu Y Tế] để phân tích";
                }
            }

            return $"Giữ [E] {promptMessage}";
        }

        public override void OnInteract(PlayerController player)
        {
            if (Runner != null && Runner.IsServer && Object != null && Object.IsValid)
            {
                if (ClassroomEventManager.Instance == null || ClassroomEventManager.Instance.CurrentState != ClassroomEventManager.ClassroomState.Idle)
                    return;

                // Trừ vật phẩm tài liệu
                if (!string.IsNullOrEmpty(requiredItemId))
                {
                    if (player.Inventory != null)
                    {
                        player.Inventory.RemoveItemById(requiredItemId, 1);
                    }
                }

                Debug.Log($"[ClassroomConsole] {player.name} đã bắt đầu phân tích tài liệu!");
                
                // Gọi Event Manager để chạy 30s
                ClassroomEventManager.Instance.StartAnalysis();
            }
        }
    }
}
