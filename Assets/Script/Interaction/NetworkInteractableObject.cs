using Fusion;
using UnityEngine;

namespace Outbreak.Interaction
{
    public abstract class NetworkInteractableObject : NetworkBehaviour, IInteractable
    {
        [Header("Interaction Base Settings")]
        [SerializeField] protected InteractType interactionType = InteractType.Instant;
        [SerializeField] protected float holdDuration = 2.0f;
        [SerializeField] protected string promptMessage = "Tương tác";
        [SerializeField] protected float maxInteractionDistance = 4.5f;

        public virtual InteractType InteractionType => interactionType;
        public virtual float HoldDuration => holdDuration;
        public virtual float MaxInteractionDistance => maxInteractionDistance;

        public virtual string GetInteractionPrompt(PlayerController player)
        {
            if (interactionType == InteractType.Hold)
            {
                return $"Giữ [E] {promptMessage}";
            }
            return $"[E] {promptMessage}";
        }

        public virtual bool CanInteract(PlayerController player)
        {
            if (player == null) return true; // Cho phép tương tác khi offline không truyền playerController

            Vector3 playerPos = player.transform.position;
            Collider col = GetComponent<Collider>() ?? GetComponentInChildren<Collider>();
            
            float dist;
            if (col != null)
            {
                Vector3 closestPoint = col.ClosestPoint(playerPos);
                dist = Vector3.Distance(closestPoint, playerPos);
            }
            else
            {
                dist = Vector3.Distance(transform.position, playerPos);
            }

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
