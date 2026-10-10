using UnityEngine;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Hành vi sử dụng Máy Quét Radar (item_radar).
    /// Thiết bị quét vật phẩm phong cách Dragon Radar:
    /// - Quét tất cả vật phẩm xung quanh trong bán kính radar.
    /// - Khi bấm F: Bật hoặc Tắt màn hình hiển thị Radar.
    /// - Không tiêu hao (vật phẩm tái sử dụng nhiều lần).
    /// </summary>
    public class RadarBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_radar";
        public string ItemId => ItemIdValue;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            // 1. Tìm scanner trên tay nhân vật (trong visual model)
            var scanner = user.GetComponentInChildren<OUTBREAK.UI.ItemRadarScanner>(true);
            if (scanner == null)
            {
                // Fallback singleton
                scanner = OUTBREAK.UI.ItemRadarScanner.Instance;
            }

            if (scanner != null)
            {
                scanner.ToggleRadar();
                bool isActive = scanner.IsActive;
                string statusText = isActive ? "<color=#00FFA3>ĐÃ BẬT</color>" : "<color=#FF6B6B>ĐÃ TẮT</color>";
                ItemToastNotificationUI.ShowNotification($"Radar Scanner: {statusText}");
                return true;
            }
            else
            {
                ItemToastNotificationUI.ShowNotification("Không tìm thấy thiết bị Radar Scanner!");
                return false;
            }
        }
    }
}
