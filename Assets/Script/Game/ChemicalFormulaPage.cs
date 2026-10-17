using Outbreak.Interaction;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Game
{
    public sealed class ChemicalFormulaPage : MonoBehaviour, IInteractable
    {
        [SerializeField] private ChemicalMixingStation station;
        [SerializeField] private Texture2D pageTexture;

        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;
        public string GetInteractionPrompt(PlayerController player) => "[E] Đọc phiếu công thức 3/3";

        public bool CanInteract(PlayerController player)
        {
            if (station == null || station.HasMissingPage || player == null) return false;
            PlayerState state = player.GetComponent<PlayerState>();
            if (state != null && state.IsNetworkReady && (!state.IsSurvivor && !state.IsDCA || state.IsIncapacitated)) return false;
            return Vector3.Distance(player.transform.position, transform.position) <= 3.5f;
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player) || !player.HasInputAuthority) return;
            station.OpenFormulaLocal(player, 3, pageTexture, true);
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }

        private void Update()
        {
            if (station != null && station.Object != null && station.Object.IsValid)
            {
                bool visible = !station.HasMissingPage;
                foreach (Renderer renderer in GetComponentsInChildren<Renderer>()) renderer.enabled = visible;
                Collider interactionCollider = GetComponent<Collider>();
                if (interactionCollider != null) interactionCollider.enabled = visible;
            }
        }
    }
}
