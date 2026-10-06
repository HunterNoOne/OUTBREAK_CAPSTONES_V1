using UnityEngine;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Giao diện chuẩn cho từng hành vi/hiệu ứng của vật phẩm độc lập.
    /// Tuân thủ nguyên tắc Single Responsibility Principle (SRP).
    /// </summary>
    public interface IItemBehavior
    {
        string ItemId { get; }
        bool Execute(GameObject user, ItemData itemData);
    }
}
