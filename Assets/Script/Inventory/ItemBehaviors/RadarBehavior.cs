using UnityEngine;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    public class RadarBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_radar";
        public string ItemId => ItemIdValue;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            var scanner = user.GetComponentInChildren<OUTBREAK.UI.ItemRadarScanner>(true);
            if (scanner == null)
            {
                scanner = OUTBREAK.UI.ItemRadarScanner.Instance;
            }

            if (scanner != null)
            {
                scanner.ToggleRadar();
                bool isActive = scanner.IsActive;
                string statusText = isActive ? "<color=#00FFA3>ONLINE</color>" : "<color=#FF6B6B>OFFLINE</color>";
                ItemToastNotificationUI.ShowNotification($"Radar Scanner: {statusText}");
                return true;
            }
            else
            {
                ItemToastNotificationUI.ShowNotification("Radar Scanner device not found!");
                return false;
            }
        }
    }
}
