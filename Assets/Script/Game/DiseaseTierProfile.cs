using UnityEngine;

namespace OUTBREAK.Game
{
    /// <summary>
    /// Bảng cấu hình toàn bộ hệ thống status build-up phân tầng — 1 asset duy nhất, gán vào
    /// PlayerState (Inspector) để tất cả nhân vật dùng chung 1 nguồn dữ liệu.
    ///
    /// Cách dùng: Assets → Create → OUTBREAK → Disease Tier Profile.
    /// Mỗi DiseaseType có 1 DiseaseTierSet riêng gồm nhiều StatusTier, sắp xếp tăng dần theo %.
    /// Khi cần chỉnh số liệu / thêm tầng mới → chỉ sửa asset này, không cần đụng code.
    /// </summary>
    [CreateAssetMenu(fileName = "DiseaseTierProfile", menuName = "OUTBREAK/Disease Tier Profile")]
    public class DiseaseTierProfile : ScriptableObject
    {
        public DiseaseTierSet[] diseaseSets;
        public StatusTier GetTierForLevel(DiseaseType disease, int level, out int tierIndex)
        {
            tierIndex = -1;
            if (diseaseSets == null || disease == DiseaseType.None || level <= 0) return StatusTier.Neutral;
            foreach (DiseaseTierSet set in diseaseSets)
            {
                if (set == null || set.disease != disease || set.tiers == null || set.tiers.Length == 0) continue;
                tierIndex = Mathf.Clamp(level - 1, 0, set.tiers.Length - 1);
                return set.tiers[tierIndex];
            }
            return StatusTier.Neutral;
        }

        /// <summary>
        /// Trả về tầng debuff cao nhất mà <paramref name="damagePercent"/> đã đạt tới cho
        /// <paramref name="disease"/> hiện tại. <paramref name="tierIndex"/> = -1 nếu bệnh None
        /// hoặc chưa đạt tầng nào (chưa cấu hình tầng có threshold &lt;= damagePercent).
        /// </summary>
        public StatusTier GetTier(DiseaseType disease, float damagePercent, out int tierIndex)
        {
            tierIndex = -1;

            if (disease == DiseaseType.None || diseaseSets == null)
                return StatusTier.Neutral;

            foreach (var set in diseaseSets)
            {
                if (set == null || set.disease != disease || set.tiers == null)
                    continue;

                for (int i = 0; i < set.tiers.Length; i++)
                {
                    // tiers phải sort tăng dần theo thresholdPercent trong Inspector —
                    // tầng cuối cùng thỏa điều kiện damagePercent >= threshold chính là tầng cao nhất.
                    if (damagePercent >= set.tiers[i].thresholdPercent)
                        tierIndex = i;
                }

                return tierIndex >= 0 ? set.tiers[tierIndex] : StatusTier.Neutral;
            }

            return StatusTier.Neutral;
        }

        /// <summary>Có cấu hình tầng nào cho bệnh này không (dùng để fallback nếu asset chưa setup đủ).</summary>
        public bool HasTiersFor(DiseaseType disease)
        {
            if (diseaseSets == null) return false;
            foreach (var set in diseaseSets)
            {
                if (set != null && set.disease == disease && set.tiers != null && set.tiers.Length > 0)
                    return true;
            }
            return false;
        }
    }
}
