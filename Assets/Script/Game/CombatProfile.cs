using UnityEngine;

namespace OUTBREAK.Game
{
    /// <summary>
    /// Hồ sơ Chiến đấu của một Role — tạo asset riêng cho từng Role trong Unity Editor.
    /// Menu: Assets → Create → OUTBREAK → Combat Profile
    /// 
    /// Cách dùng:
    ///   - Tạo 3 asset: InfectedProfile, SurvivorProfile, DCAProfile
    ///   - Gắn vào PlayerStats trong Inspector
    ///   - PlayerCombat đọc profile đúng theo role và tự áp dụng
    /// 
    /// Khi thêm skill/bệnh mới chỉ cần sửa asset, không cần đụng code.
    /// </summary>
    [CreateAssetMenu(fileName = "CombatProfile", menuName = "OUTBREAK/Combat Profile")]
    public class CombatProfile : ScriptableObject
    {
        [Header("Tấn công cơ bản")]
        [Tooltip("Tầm đánh (metre)")]
        public float attackRange   = 2f;

        [Tooltip("Góc tấn công hình nón phía trước (độ)")]
        public float attackAngle   = 90f;

        [Tooltip("Thời gian hồi chiêu (giây)")]
        public float attackCooldown = 1f;

        // ─────────────────────────────────────────────
        [Header("Sát thương & Bệnh")]
        [Tooltip("Lượng % sát thương mỗi đòn. 0 = không gây sát thương thật (chỉ stun/push)")]
        public float damagePerHit = 0f;

        [Tooltip("Nếu true: đòn đánh có thể khiến mục tiêu Gục ngã khi % vượt ngưỡng. False = chỉ push/stun.")]
        public bool isLethal = false;

        [Tooltip("Sát thương HP riêng khi mục tiêu là Infected. Không ảnh hưởng DamagePercentage của Survivor/DCA.")]
        [Min(0f)] public float damageToInfected = 0f;

        [Tooltip("Bệnh lây cho nạn nhân khi bị đánh. None = không lây bệnh.")]
        public DiseaseType diseaseToApply = DiseaseType.None;

        // ─────────────────────────────────────────────
        [Header("Knockback & Stun")]
        [Tooltip("Lực đẩy cơ bản (cộng thêm vào hệ số % sát thương của nạn nhân)")]
        public float knockbackBaseForce = 3f;

        [Tooltip("Thời gian bị choáng sau khi bị đánh (giây)")]
        public float stunDuration = 0.3f;

        // ─────────────────────────────────────────────
        [Header("Đối tượng có thể tấn công")]
        [Tooltip("Có thể tấn công Infected không?")]
        public bool canHitInfected  = false;

        [Tooltip("Có thể tấn công Survivor không?")]
        public bool canHitSurvivor  = true;

        [Tooltip("Có thể tấn công DCA không?")]
        public bool canHitDCA       = true;

        // ─────────────────────────────────────────────
        /// <summary>
        /// Kiểm tra xem Profile này có phép tấn công mục tiêu với role đó không.
        /// </summary>
        public bool CanHitRole(OUTBREAK.Core.PlayerRole targetRole)
        {
            return targetRole switch
            {
                OUTBREAK.Core.PlayerRole.Infected => canHitInfected,
                OUTBREAK.Core.PlayerRole.Survivor => canHitSurvivor,
                OUTBREAK.Core.PlayerRole.DCA      => canHitDCA,
                _                                 => false
            };
        }
    }
}
