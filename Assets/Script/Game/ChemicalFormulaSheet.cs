using Outbreak.Interaction;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>Lets the local player inspect a physical formula clipboard in the map.</summary>
    public sealed class ChemicalFormulaSheet : MonoBehaviour, IInteractable
    {
        [SerializeField, Range(1, 2)] private int pageNumber = 1;
        [SerializeField] private Texture2D pageTexture;
        [SerializeField] private ChemicalMixingStation station;

        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        public string GetInteractionPrompt(PlayerController player) => $"[E] Đọc phiếu công thức {pageNumber}/3";

        public bool CanInteract(PlayerController player)
        {
            if (player == null || station == null) return false;
            PlayerState state = player.GetComponent<PlayerState>();
            if (state != null && state.IsNetworkReady && (!state.IsSurvivor && !state.IsDCA || state.IsIncapacitated)) return false;
            Collider hitbox = GetComponent<Collider>();
            Vector3 nearest = hitbox != null ? hitbox.ClosestPoint(player.transform.position) : transform.position;
            return Vector3.Distance(player.transform.position, nearest) <= 3.5f;
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player) || !player.HasInputAuthority) return;
            station.OpenFormulaLocal(player, pageNumber, pageTexture, false);
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }
    }
}
