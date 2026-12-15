using UnityEngine;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    public class VaccineUltraBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_vaccine_ultra";
        public string ItemId => ItemIdValue;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            ItemToastNotificationUI.ShowNotification("Specific Vaccine is required for the Evacuation Zone.");
            return false;
        }
    }
}
