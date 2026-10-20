using Outbreak.Game;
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

            if (!ChemicalMixingStation.TryPrepareFormulaRead(out ChemicalMixingStation station))
                return false;

            station.OpenFormulaFromInventory(player, _pageNumber);
            return true;
        }
    }
}
