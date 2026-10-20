using Outbreak.Interaction;
using Outbreak.Inventory;
using Outbreak.UI;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>Phiếu 1/2/3 — mỗi mảnh một tờ. Ai nhặt trước thì tờ biến mất với cả đội.</summary>
    public sealed class ChemicalFormulaSheet : MonoBehaviour, IInteractable
    {
        [SerializeField, Range(1, 3)] private int pageNumber = 1;
        [SerializeField] private Texture2D pageTexture;
        [SerializeField] private ChemicalMixingStation station;
        private PlayerController _localPlayer;
        private bool _collectedLocally;

        public int PageNumber => pageNumber;
        public Texture2D PageTexture => pageTexture;

        private void Awake()
        {
            // Giữ tờ trên bàn. Rigidbody động sẽ rơi xuyên sàn lúc bấm Play.
            Rigidbody body = GetComponent<Rigidbody>();
            if (body == null) return;
            body.isKinematic = true;
            body.useGravity = false;
        }

        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        public string GetInteractionPrompt(PlayerController player)
        {
            if (station != null && station.IsWorldFormulaFragmentTaken(pageNumber) && !PlayerAlreadyHasFragment(player))
                return "Mảnh phiếu này đã có người nhặt";

            if (PlayerAlreadyHasFragment(player))
                return $"[E] Đọc lại ghi chú {pageNumber}/3";

            return $"[E] Nhặt ghi chú {pageNumber}/3";
        }

        public bool CanInteract(PlayerController player)
        {
            if (player == null || station == null) return false;
            if (station.IsWorldFormulaFragmentTaken(pageNumber) && !PlayerAlreadyHasFragment(player))
                return false;

            PlayerState state = player.GetComponent<PlayerState>();
            if (state == null || !state.IsNetworkReady
                || (!state.IsSurvivor && !state.IsDCA) || state.IsIncapacitated) return false;
            Collider hitbox = GetComponent<Collider>();
            Vector3 nearest = hitbox != null ? hitbox.ClosestPoint(player.transform.position) : transform.position;
            float reach = pageNumber == 3 ? 4f : 3.5f;
            return Vector3.Distance(player.transform.position, nearest) <= reach;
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
            if (station != null && station.IsWorldFormulaFragmentTaken(pageNumber))
            {
                MarkCollectedLocally();
                return;
            }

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
        {
            InventoryManager inventory = player != null ? player.Inventory : null;
            if (inventory == null) return false;
            return inventory.HasItem(Mg4FormulaItems.FragmentId(pageNumber))
                   || inventory.HasItem(Mg4FormulaItems.Complete);
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }
    }
}
