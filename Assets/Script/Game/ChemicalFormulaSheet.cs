using Outbreak.Interaction;
using Outbreak.Inventory;
using Outbreak.UI;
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

            return pageNumber == 1
                ? "[E] Nhặt Mảnh Phiếu Công Thức 1/3"
                : "[E] Nhặt Mảnh Phiếu Công Thức 2/3";
        }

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

            TryGiveFragment(player);
            station.OpenFormulaLocal(player, pageNumber, pageTexture, canCollectPage: false);
        }

        private void TryGiveFragment(PlayerController player)
        {
            InventoryManager inventory = player.Inventory;
            if (inventory == null) return;

            string fragId = Mg4FormulaItems.FragmentId(pageNumber);
            if (string.IsNullOrEmpty(fragId)) return;
            if (inventory.HasItem(fragId) || inventory.HasItem(Mg4FormulaItems.Complete)) return;

            if (!inventory.CanAddItem(fragId, 1))
            {
                ItemToastNotificationUI.ShowNotification("Túi đầy — không thể nhặt mảnh phiếu.");
                return;
            }

            inventory.RequestAddItem(fragId, 1);
            ItemToastNotificationUI.ShowNotification(
                $"Đã nhặt {Mg4FormulaItems.FragmentDisplayName(pageNumber)} vào túi.");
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
