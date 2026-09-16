using UnityEngine;
using Fusion;

namespace Outbreak.Inventory
{
    /// <summary>
    /// Dữ liệu tĩnh của một loại vật phẩm trong game.
    /// Tạo bằng cách: chuột phải trong Project → Create → Outbreak → Inventory → Item Data
    /// </summary>
    [CreateAssetMenu(fileName = "NewItemData", menuName = "Outbreak/Inventory/Item Data")]
    public class ItemData : ScriptableObject
    {
        [Header("ID & Metadata")]
        [Tooltip("ID duy nhất, dùng để tra cứu trong code (vd: 'item_medkit')")]
        public string itemId;

        [Tooltip("Tên hiển thị trong UI")]
        public string itemName;

        [Tooltip("Mô tả ngắn về item")]
        [TextArea(2, 4)]
        public string description;

        [Header("Visual")]
        [Tooltip("Icon hiển thị trong ô inventory")]
        public Sprite icon;

        [Header("Stacking")]
        [Tooltip("Số lượng tối đa trong 1 ô")]
        public int maxStack = 99;

        [Header("Behaviour")]
        public ItemType itemType = ItemType.Consumable;

        [Header("World Prefab")]
        [Tooltip("Prefab 3D (cần có NetworkObject + Rigidbody) để Spawn khi Drop/Throw ra ngoài map")]
        public NetworkObject dropPrefab;

        [Header("Throw Settings")]
        [Tooltip("Lực chọi khi ném (ForceMode.Impulse)")]
        public float throwForce = 10f;

        [Tooltip("Góc ngẩng lên khi ném (độ). 0 = thẳng ngang")]
        public float throwAngle = 15f;

        [Header("Held Visual")]
        [Tooltip("Vị trí local của item so với ItemHoldPoint khi cầm trên tay")]
        public Vector3 heldPositionOffset = Vector3.zero;

        [Tooltip("Góc xoay local của item so với ItemHoldPoint khi cầm trên tay")]
        public Vector3 heldRotationOffset = Vector3.zero;

        [Tooltip("Tỉ lệ model khi cầm trên tay (mặc định 0.7 để không quá to)")]
        public float heldScale = 0.7f;
    }

    public enum ItemType
    {
        Consumable,   // Dùng được (thuốc, thức ăn)
        Weapon,       // Vũ khí
        Ammo,         // Đạn
        Resource,     // Nguyên liệu
        Key,          // Chìa khóa / vật phẩm nhiệm vụ
        Misc,         // Khác
        Equipment,    // Trang bị bảo hộ (Khẩu trang, Găng tay...)
    }
}
