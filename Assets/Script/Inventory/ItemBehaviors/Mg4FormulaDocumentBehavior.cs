using Outbreak.Game;
using Outbreak.UI;
using UnityEngine;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>Right-click / F: open the official assembled formula sheet from inventory (non-consumable).</summary>
    public sealed class Mg4FormulaDocumentBehavior : IItemBehavior
    {
        public string ItemId => Mg4FormulaItems.Complete;

        public bool Execute(GameObject user, ItemData itemData)
        {
            PlayerController player = user != null ? user.GetComponent<PlayerController>() : null;
            if (player == null || !player.HasInputAuthority) return false;

            ChemicalMixingStation station = Object.FindFirstObjectByType<ChemicalMixingStation>();
            if (station == null)
            {
                ItemToastNotificationUI.ShowNotification("Chemical mixing station not found.");
                return false;
            }

            InventoryUIManager invUi = InventoryUIManager.EnsureInstanceInScene();
            if (invUi != null && InventoryUIManager.IsBagOpen)
                invUi.CloseBag();

            return station.OpenAssembledFormulaFromInventory(player);
        }
    }
}
