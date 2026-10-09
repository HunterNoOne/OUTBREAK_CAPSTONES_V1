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
            if (user == null) return false;

            var manager = user.GetComponent<OUTBREAK.Game.PlayerStatusManager>() ?? user.GetComponentInChildren<OUTBREAK.Game.PlayerStatusManager>();
            if (manager != null && statusToCure != null)
            {
                manager.RemoveStatus(statusToCure);
            }
            
            Debug.Log($"[CureStatusEffect] Áp dụng giải trừ trạng thái: {statusToCure?.statusName} lên {user.name}");
            return true;
        }
    }
}
