using Fusion;
using UnityEngine;

namespace Outbreak.Interaction
{
    public class ItemPickupInteractable : NetworkInteractableObject
    {
        [Header("Item Data")]
        [SerializeField] private string itemId = "item_medkit";
        [SerializeField] private string itemName = "Băng Gạc Y Tế";
        [SerializeField] private int amount = 1;

        private void Awake()
        {
            interactionType = InteractType.Instant;
            promptMessage = $"Nhặt {itemName}";
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            return $"[E] Nhặt {itemName} x{amount}";
        }

        public override void OnInteract(PlayerController player)
        {
            if (Runner != null && Runner.IsServer && Object != null && Object.IsValid)
            {
                Debug.Log($"[ItemPickup] Người chơi {player.name} đã nhặt {itemName} (ID: {itemId}, x{amount})");
                
                // TODO Milestone 2: Thêm vào InventoryManager của player
                
                // Despawn vật thể trên mạng
                Runner.Despawn(Object);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
