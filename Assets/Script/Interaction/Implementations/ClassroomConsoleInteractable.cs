using UnityEngine;
using Outbreak.Interaction;
using Outbreak.Game.Classroom;

namespace Outbreak.Game.Interaction
{
    public class ClassroomConsoleInteractable : NetworkInteractableObject
    {
        [Header("Console Settings")]
        [Tooltip("Vật phẩm cần thiết để khởi động máy phân tích")]
        [SerializeField] private string requiredItemId = "item_document";

        private void Awake()
        {
            interactionType = InteractType.Hold;
            holdDuration = 2.0f;
            promptMessage = "Analyze Document";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (!base.CanInteract(player)) return false;

            if (ClassroomEventManager.Instance != null && ClassroomEventManager.Instance.CurrentState != ClassroomEventManager.ClassroomState.Idle)
                return false;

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
                return "Device Operating";
            }

            if (!string.IsNullOrEmpty(requiredItemId))
            {
                if (player.Inventory == null || !player.Inventory.HasItem(requiredItemId))
                {
                    return $"Requires [Medical Document]";
                }
            }

            return $"Hold [E] {promptMessage}";
        }

        public override void OnInteract(PlayerController player)
        {
            if (Runner != null && Runner.IsServer && Object != null && Object.IsValid)
            {
                if (ClassroomEventManager.Instance == null || ClassroomEventManager.Instance.CurrentState != ClassroomEventManager.ClassroomState.Idle)
                    return;

                if (!string.IsNullOrEmpty(requiredItemId))
                {
                    if (player.Inventory != null)
                    {
                        player.Inventory.RemoveItemById(requiredItemId, 1);
                    }
                }

                Debug.Log($"[ClassroomConsole] {player.name} đã bắt đầu phân tích tài liệu!");
                
                ClassroomEventManager.Instance.StartAnalysis();
            }
        }
    }
}
