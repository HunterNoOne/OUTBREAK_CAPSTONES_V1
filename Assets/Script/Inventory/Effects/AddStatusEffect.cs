using UnityEngine;
using Outbreak.Game.Status;
using OUTBREAK.Game;

namespace Outbreak.Inventory.Effects
{
    [CreateAssetMenu(fileName = "NewAddStatusEffect", menuName = "Outbreak/Item Effects/Add Status (Buff)")]
    public class AddStatusEffect : ItemEffect
    {
        [Tooltip("Trạng thái (Buff) muốn áp dụng (Ví dụ: Hồi phục, Tăng đề kháng)")]
        public StatusData statusToAdd;

        public override bool ApplyEffect(GameObject user)
        {
            if (user == null) return false;
            var manager = user.GetComponent<PlayerStatusManager>() ?? user.GetComponentInChildren<PlayerStatusManager>();
            if (manager != null && statusToAdd != null)
            {
                manager.AddStatus(statusToAdd);
            }

            Debug.Log($"[AddStatusEffect] Áp dụng trạng thái: {statusToAdd?.statusName} lên {user.name}");
            return true;
        }
        
        public override void RemoveEffect(GameObject user)
        {
            if (user == null) return;
            var manager = user.GetComponent<PlayerStatusManager>() ?? user.GetComponentInChildren<PlayerStatusManager>();
            if (manager != null && statusToAdd != null)
            {
                manager.RemoveStatus(statusToAdd);
            }
            
            Debug.Log($"[AddStatusEffect] Hủy trạng thái: {statusToAdd?.statusName} khỏi {user.name}");
        }
    }
}
