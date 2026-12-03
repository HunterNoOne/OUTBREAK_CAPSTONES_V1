using UnityEngine;

namespace Outbreak.Inventory.ItemBehaviors
{
    public interface IItemBehavior
    {
        string ItemId { get; }
        bool Execute(GameObject user, ItemData itemData);
    }
}
