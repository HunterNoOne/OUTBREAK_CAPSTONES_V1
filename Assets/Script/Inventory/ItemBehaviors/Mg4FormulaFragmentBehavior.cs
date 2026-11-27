using Outbreak.Game;
using Outbreak.UI;
using UnityEngine;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>Right-click / F: xem lại một mảnh phiếu công thức từ túi (không tiêu hao).</summary>
    public sealed class Mg4FormulaFragmentBehavior : IItemBehavior
    {
        private readonly int _pageNumber;
        private readonly string _itemId;

        public Mg4FormulaFragmentBehavior(int pageNumber, string itemId)
        {
            _pageNumber = pageNumber;
            _itemId = itemId;
        }

        public string ItemId => _itemId;

        public bool Execute(GameObject user, ItemData itemData)
        {
            PlayerController player = user != null ? user.GetComponent<PlayerController>() : null;
            if (player == null || !player.HasInputAuthority) return false;

            ChemicalMixingStation station = Object.FindFirstObjectByType<ChemicalMixingStation>();
            if (station == null)
            {
                ItemToastNotificationUI.ShowNotification("Cannot find mixing station to inspect formula sheet.");
                return false;
            }

            InventoryUIManager invUi = InventoryUIManager.EnsureInstanceInScene();
            if (invUi != null && InventoryUIManager.IsBagOpen)
                invUi.CloseBag();

            station.OpenFormulaFromInventory(player, _pageNumber);
            return true;
        }
    }
}
