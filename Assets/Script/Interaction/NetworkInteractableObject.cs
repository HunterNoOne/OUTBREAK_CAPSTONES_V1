using Fusion;
using UnityEngine;

namespace Outbreak.Interaction
{
    public abstract class NetworkInteractableObject : NetworkBehaviour, IInteractable
    {
        [Header("Interaction Base Settings")]
        [SerializeField] protected InteractType interactionType = InteractType.Instant;
        [SerializeField] protected float holdDuration = 2.0f;
        [SerializeField] protected string promptMessage = "Interact";
        [SerializeField] protected float maxInteractionDistance = 3.0f;

        public virtual InteractType InteractionType => interactionType;
        public virtual float HoldDuration => holdDuration;
        public virtual float MaxInteractionDistance => maxInteractionDistance;

        public virtual string GetInteractionPrompt(PlayerController player)
        {
            if (interactionType == InteractType.Hold)
            {
                return $"Hold [E] {promptMessage}";
            }
            return $"[E] {promptMessage}";
        }

        public virtual bool CanInteract(PlayerController player)
        {
            if (player == null) return false;
            float dist = Vector3.Distance(transform.position, player.transform.position);
            return dist <= maxInteractionDistance;
        }

        public abstract void OnInteract(PlayerController player);

        public virtual void OnHoldProgress(PlayerController player, float progress)
        {
            // Override cho hiệu ứng âm thanh/hạt khi đang giữ
        }

        public virtual void OnCancelInteract(PlayerController player)
        {
            // Override khi người chơi hủy tương tác
        }
    }
}
