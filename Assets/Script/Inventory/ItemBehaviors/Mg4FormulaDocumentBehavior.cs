using Outbreak.Game;
using Outbreak.UI;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>Right-click / F: mở bản chính thức (3 phần) từ túi — không tiêu hao.</summary>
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
                ItemToastNotificationUI.ShowNotification("Không tìm thấy bàn pha chế để đọc phiếu.");
                return false;
            }

            Outbreak.UI.InventoryUIManager invUi = Outbreak.UI.InventoryUIManager.EnsureInstanceInScene();
            if (invUi != null && Outbreak.UI.InventoryUIManager.IsBagOpen)
                invUi.CloseBag();

            station.OpenAssembledFormulaFromInventory(player);
            return true;
        }
    }
}
