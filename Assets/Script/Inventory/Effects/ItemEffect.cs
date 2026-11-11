using UnityEngine;

namespace Outbreak.Inventory.Effects
{
    /// <summary>
    /// Lớp cơ sở cho tất cả các hiệu ứng của vật phẩm.
    /// Kế thừa ScriptableObject để có thể kéo thả vào ItemData.
    /// </summary>
    public abstract class ItemEffect : ScriptableObject
    {
        /// <summary>
        /// Thực thi hiệu ứng lên người dùng.
        /// </summary>
        /// <param name="user">GameObject của người chơi đang sử dụng vật phẩm.</param>
        /// <returns>Trả về true nếu hiệu ứng được áp dụng thành công.</returns>
        public abstract bool ApplyEffect(GameObject user);

        /// <summary>
        /// Hủy hiệu ứng (dành cho các trang bị bị tháo ra).
        /// </summary>
        /// <param name="user">GameObject của người chơi.</param>
        public virtual void RemoveEffect(GameObject user)
        {
            // Mặc định không làm gì, override ở các passive effects (như Khẩu trang)
        }
    }
}
