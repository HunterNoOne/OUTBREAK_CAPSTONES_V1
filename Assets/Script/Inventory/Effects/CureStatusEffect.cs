using UnityEngine;
using Outbreak.Game.Status;

namespace Outbreak.Inventory.Effects
{
    [CreateAssetMenu(fileName = "NewCureEffect", menuName = "Outbreak/Item Effects/Cure Status")]
    public class CureStatusEffect : ItemEffect
    {
        [Tooltip("Trạng thái (Debuff) muốn giải trừ (Ví dụ: Ho, Sốt)")]
        public StatusData statusToCure;

        public override bool ApplyEffect(GameObject user)
        {
            // Tạm thời trả về true để cho phép sử dụng.
            // Sau khi có PlayerStatusManager, chúng ta sẽ gọi logic:
            // var manager = user.GetComponent<PlayerStatusManager>();
            // if (manager != null) return manager.RemoveStatus(statusToCure);
            
            Debug.Log($"[CureStatusEffect] Áp dụng giải trừ trạng thái: {statusToCure?.statusName} lên {user.name}");
            return true;
        }
    }
}
