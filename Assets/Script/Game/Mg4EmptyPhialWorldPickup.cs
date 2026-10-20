using Outbreak.Interaction;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>
    /// Lọ rỗng đặt cạnh bàn lab. Nhặt [E] → vào túi; trạng thái đồng bộ qua ChemicalMixingStation.
    /// </summary>
    public sealed class Mg4EmptyPhialWorldPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private ChemicalMixingStation station;
        [SerializeField] private int phialIndex;
        [SerializeField] private float interactionDistance = 3f;
        private bool _takenForEveryone;

        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        public void Bind(ChemicalMixingStation mixingStation, int index)
        {
            station = mixingStation;
            phialIndex = index;
        }

        public void MarkTakenForEveryone()
        {
            _takenForEveryone = true;
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (station == null) return;
            bool show = !_takenForEveryone && station.IsWorldEmptyPhialAvailable(phialIndex);
            if (gameObject.activeSelf != show)
                gameObject.SetActive(show);
        }

        public string GetInteractionPrompt(PlayerController player)
        {
            if (station == null || !station.IsWorldEmptyPhialAvailable(phialIndex))
                return string.Empty;
            return $"Nhặt {Mg4EmptyPhialItems.DisplayNameForIndex(phialIndex)} [E]";
        }

        public bool CanInteract(PlayerController player)
        {
            if (station == null || player == null) return false;
            if (_takenForEveryone || !station.IsWorldEmptyPhialAvailable(phialIndex)) return false;
            PlayerState state = player.GetComponent<PlayerState>();
            if (state == null || !state.IsNetworkReady
                || (!state.IsSurvivor && !state.IsDCA) || state.IsIncapacitated)
                return false;
            return Vector3.Distance(player.transform.position, transform.position) <= interactionDistance;
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player) || !player.HasInputAuthority) return;
            station.TryPickupWorldEmptyPhial(player, phialIndex);
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }
    }
}
