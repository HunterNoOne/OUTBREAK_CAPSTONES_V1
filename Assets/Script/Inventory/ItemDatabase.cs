using UnityEngine;
using System.Collections.Generic;

namespace Outbreak.Inventory
{
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "Outbreak/Inventory/Item Database")]
    public class ItemDatabase : ScriptableObject
    {
        [SerializeField]
        private List<ItemData> items = new List<ItemData>();

        public ItemData GetById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var found = items.Find(x => x != null && string.Equals(x.itemId, id, System.StringComparison.OrdinalIgnoreCase));
            if (found != null) return found;

#if UNITY_EDITOR
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:ItemData");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                var item = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if (item != null && string.Equals(item.itemId, id, System.StringComparison.OrdinalIgnoreCase))
                {
                    AddItem(item);
                    UnityEditor.EditorUtility.SetDirty(this);
                    return item;
                }
            }
#endif
            return null;
        }

        public IReadOnlyList<ItemData> AllItems => items;

        public void AddItem(ItemData data)
        {
            if (!items.Contains(data))
                items.Add(data);
        }

        public void RemoveItem(ItemData data)
        {
            items.Remove(data);
        }
    }
}
