using Outbreak.Interaction;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>Clipboard 1/2 trên bàn lab — nhặt mảnh phiếu vào túi, vẫn có thể đọc.</summary>
    public sealed class ChemicalFormulaSheet : MonoBehaviour, IInteractable
    {
        [SerializeField, Range(1, 2)] private int pageNumber = 1;
        [SerializeField] private Texture2D pageTexture;
        [SerializeField] private ChemicalMixingStation station;
        private PlayerController _localPlayer;
        private bool _collectedLocally;

        public int PageNumber => pageNumber;
        public Texture2D PageTexture => pageTexture;

        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        public string GetInteractionPrompt(PlayerController player)
        {
            if (PlayerAlreadyHasFragment(player))
                return pageNumber == 1
                    ? "[E] Đọc lại Phiếu 1/3 (đã có trong túi)"
                    : "[E] Đọc lại Phiếu 2/3 (đã có trong túi)";

            GameTaskObject taskObj = GameTaskObject.FindOn(this);
            string lockedPrompt = taskObj != null ? taskObj.LockedActPrompt() : null;
            if (lockedPrompt != null)
                return lockedPrompt;

            return pageNumber == 1
                ? "[E] Nhặt Mảnh Phiếu Công Thức 1/3"
                : "[E] Nhặt Mảnh Phiếu Công Thức 2/3";
        }

        public bool CanInteract(PlayerController player)
        {
            if (player == null || station == null) return false;

            if (!PlayerAlreadyHasFragment(player))
            {
                GameTaskObject taskObj = GameTaskObject.FindOn(this);
                if (taskObj != null && taskObj.IsLockedByCurrentAct())
                    return false;
            }

            PlayerState state = player.GetComponent<PlayerState>();
            if (state == null || !state.IsNetworkReady
                || (!state.IsSurvivor && !state.IsDCA) || state.IsIncapacitated) return false;
            Collider hitbox = GetComponent<Collider>();
            Vector3 nearest = hitbox != null ? hitbox.ClosestPoint(player.transform.position) : transform.position;
            return Vector3.Distance(player.transform.position, nearest) <= 3.5f;
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player) || !player.HasInputAuthority) return;

            station.RequestCollectFormulaFragment(player, pageNumber);
            station.OpenFormulaLocal(player, pageNumber, pageTexture, canCollectPage: false);
        }

        public void MarkCollectedLocally()
        {
            if (_collectedLocally) return;
            _collectedLocally = true;
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
            Collider hitbox = GetComponent<Collider>();
            if (hitbox != null) hitbox.enabled = false;

            var taskObj = GetComponent<GameTaskObject>();
            if (taskObj != null && !taskObj.IsCompleted)
            {
                taskObj.ReportComplete();
            }
        }

        private void Update()
        {
            if (_collectedLocally) return;
            if (_localPlayer == null)
            {
                foreach (PlayerController candidate in
                         FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
                {
                    if (!candidate.HasInputAuthority) continue;
                    _localPlayer = candidate;
                    break;
                }
            }
            if (_localPlayer != null && PlayerAlreadyHasFragment(_localPlayer))
                MarkCollectedLocally();
        }

        private bool PlayerAlreadyHasFragment(PlayerController player)
            => Mg4FormulaItems.HoldsFragmentOrComplete(player, pageNumber);

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }
    }
}
