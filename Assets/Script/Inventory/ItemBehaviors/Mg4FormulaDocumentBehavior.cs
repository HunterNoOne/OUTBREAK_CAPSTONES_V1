using Outbreak.Game;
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

            if (!ChemicalMixingStation.TryPrepareFormulaRead(out ChemicalMixingStation station))
                return false;

            return station.OpenAssembledFormulaFromInventory(player);
        }
    }
}
