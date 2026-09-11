using UnityEngine;
using System.Collections.Generic;

namespace Outbreak.Inventory
{
    /// <summary>
    /// Database chứa toàn bộ ItemData trong game.
    /// Tạo bằng: chuột phải → Create → Outbreak → Inventory → Item Database
    /// Kéo thả vào field "Item Database" trong InventoryManager.
    /// </summary>
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "Outbreak/Inventory/Item Database")]
    public class ItemDatabase : ScriptableObject
    {
        [SerializeField]
        private List<ItemData> items = new List<ItemData>();

        /// <summary>Trả về ItemData dựa theo itemId.</summary>
        public ItemData GetById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return items.Find(x => x != null && string.Equals(x.itemId, id, System.StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Toàn bộ danh sách item (readonly).</summary>
        public IReadOnlyList<ItemData> AllItems => items;

        /// <summary>Thêm item mới vào database (dùng trong Editor).</summary>
        public void AddItem(ItemData data)
        {
            if (!items.Contains(data))
                items.Add(data);
        }

        /// <summary>Xóa item khỏi database (dùng trong Editor).</summary>
        public void RemoveItem(ItemData data)
        {
            items.Remove(data);
        }
    }
}
