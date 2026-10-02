using UnityEngine;
using Outbreak.Game.Status;

namespace Outbreak.Inventory.Effects
{
    [CreateAssetMenu(fileName = "NewAddStatusEffect", menuName = "Outbreak/Item Effects/Add Status (Buff)")]
    public class AddStatusEffect : ItemEffect
    {
        [Tooltip("Trạng thái (Buff) muốn áp dụng (Ví dụ: Hồi phục, Tăng đề kháng)")]
        public StatusData statusToAdd;

        public override bool ApplyEffect(GameObject user)
        {
            // Tạm thời trả về true để cho phép sử dụng.
            // Sau khi có PlayerStatusManager, chúng ta sẽ gọi logic:
            // var manager = user.GetComponent<PlayerStatusManager>();
            // if (manager != null) { manager.AddStatus(statusToAdd); return true; }

            Debug.Log($"[AddStatusEffect] Áp dụng trạng thái: {statusToAdd?.statusName} lên {user.name}");
            return true;
        }
        
        public override void RemoveEffect(GameObject user)
        {
            // Xóa buff nếu tháo trang bị (dành cho Equippable)
            // var manager = user.GetComponent<PlayerStatusManager>();
            // if (manager != null) manager.RemoveStatus(statusToAdd);
            
            Debug.Log($"[AddStatusEffect] Hủy trạng thái: {statusToAdd?.statusName} khỏi {user.name}");
        }
    }
}
