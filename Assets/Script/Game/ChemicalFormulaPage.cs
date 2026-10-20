using Outbreak.Interaction;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Game
{
    public sealed class ChemicalFormulaPage : MonoBehaviour, IInteractable
    {
        [SerializeField] private ChemicalMixingStation station;
        [SerializeField] private Texture2D pageTexture;

        public Texture2D PageTexture => pageTexture;

        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        public string GetInteractionPrompt(PlayerController player)
        {
            if (PlayerHasFragment3OrComplete(player))
                return "[E] Đọc lại Phiếu 3/3 (đã có trong túi)";

            GameTaskObject taskObj = GameTaskObject.FindOn(this);
            string lockedPrompt = taskObj != null ? taskObj.LockedActPrompt() : null;
            if (lockedPrompt != null)
                return lockedPrompt;

            return "[E] Nhặt Mảnh Phiếu Công Thức 3/3";
        }

        public bool CanInteract(PlayerController player)
        {
            if (station == null || player == null) return false;
            // Đã có trong túi → vẫn đọc lại; chưa nhặt mà station đã lấy hết → khóa.
            if (!PlayerHasFragment3OrComplete(player) && station.HasCollectedMissingPage)
                return false;

            if (!PlayerHasFragment3OrComplete(player))
            {
                GameTaskObject taskObj = GameTaskObject.FindOn(this);
                if (taskObj != null && taskObj.IsLockedByCurrentAct())
                    return false;
            }

            PlayerState state = player.GetComponent<PlayerState>();
            if (state == null || !state.IsNetworkReady
                || (!state.IsSurvivor && !state.IsDCA) || state.IsIncapacitated)
                return false;

            Collider hitbox = GetComponent<Collider>();
            Vector3 nearest = hitbox != null ? hitbox.ClosestPoint(player.transform.position) : transform.position;
            return Vector3.Distance(player.transform.position, nearest) <= 4f;
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player) || !player.HasInputAuthority) return;
            station.RequestCollectFormulaFragment(player, 3);
            station.OpenFormulaLocal(player, 3, pageTexture, canCollectPage: false);
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }

        private void Update()
        {
            if (station == null) return;

            bool visible = !station.HasCollectedMissingPage;
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
                renderer.enabled = visible;

            Collider interactionCollider = GetComponent<Collider>();
            if (interactionCollider != null)
                interactionCollider.enabled = visible;

            if (!visible)
            {
                GameTaskObject taskObj = GameTaskObject.FindOn(this);
                if (taskObj != null && !taskObj.IsCompleted)
                {
                    taskObj.ReportComplete();
                }
            }
        }

        private static bool PlayerHasFragment3OrComplete(PlayerController player)
            => Mg4FormulaItems.HoldsFragmentOrComplete(player, 3);
    }
}
