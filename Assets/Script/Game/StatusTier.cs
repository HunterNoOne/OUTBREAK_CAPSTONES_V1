using UnityEngine;

namespace OUTBREAK.Game
{
    /// <summary>
    /// 1 tầng (tier) debuff trong hệ thống status build-up phân tầng.
    /// Mỗi DiseaseType có 1 danh sách StatusTier riêng, sắp xếp tăng dần theo
    /// <see cref="thresholdPercent"/> — khi DamagePercentage của người chơi vượt ngưỡng
    /// nào, tầng đó (và mọi hiệu ứng đi kèm) được áp dụng, thay thế tầng trước.
    /// </summary>
    [System.Serializable]
    public struct StatusTier
    {
        [Tooltip("% DamagePercentage tối thiểu để vào tầng này (0-100). Tầng cao nhất mà % hiện tại đạt được sẽ được áp dụng.")]
        [Range(0f, 100f)] public float thresholdPercent;

        [Tooltip("Tên hiển thị của tầng (VD: 'Chảy máu nhẹ', 'Chảy máu nặng'...)")]
        public string tierName;

        [Tooltip("Icon hiển thị trên HUD khi đang ở tầng này.")]
        public Sprite icon;

        [Header("Di chuyển")]
        [Tooltip("Hệ số nhân tốc độ di chuyển (1 = không đổi, <1 = chậm hơn).")]
        public float speedMultiplier;

        [Tooltip("Chặn chạy Sprint khi ở tầng này.")]
        public bool blocksSprint;

        [Tooltip("Chặn nhảy khi ở tầng này.")]
        public bool blocksJump;

        [Tooltip("Khi Gục ngã ở tầng bệnh này, có bị chặn bò (crawl) không.")]
        public bool blocksCrawlWhenIncapacitated;

        [Header("Combat")]
        [Tooltip("Hệ số nhân lực đẩy (knockback) nhận vào (1 = không đổi, >1 = bị đẩy xa hơn).")]
        public float knockbackReceivedMultiplier;

        [Tooltip("Sát thương liên tục mỗi giây (%/s) khi đang ở tầng này (Damage over time).")]
        public float damageOverTimePerSecond;

        [Tooltip("Hệ số nhân thời gian Gục ngã trước khi biến đổi thành Infected (nếu Gục ngã đúng lúc đang ở tầng này).")]
        public float incapacitationTimeMultiplier;

        [Header("FX")]
        [Tooltip("VFX/hiệu ứng hạt phát ra khi vào tầng này (tầng cao hơn nên dùng hiệu ứng nặng hơn).")]
        public GameObject vfxPrefab;

        /// <summary>Giá trị mặc định "không có hiệu ứng gì" — dùng khi chưa vào tầng nào (None/tierIndex &lt; 0).</summary>
        public static StatusTier Neutral => new StatusTier
        {
            thresholdPercent = 0f,
            speedMultiplier = 1f,
            knockbackReceivedMultiplier = 1f,
            incapacitationTimeMultiplier = 1f
        };
    }

    /// <summary>Danh sách các tầng debuff của 1 loại bệnh cụ thể.</summary>
    [System.Serializable]
    public class DiseaseTierSet
    {
        public DiseaseType disease;

        [Tooltip("Sắp xếp TĂNG DẦN theo thresholdPercent (tầng 0 nhẹ nhất → tầng cuối nặng nhất).")]
        public StatusTier[] tiers;
    }
}
