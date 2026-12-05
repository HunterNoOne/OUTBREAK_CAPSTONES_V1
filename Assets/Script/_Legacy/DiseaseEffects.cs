using UnityEngine;

namespace OUTBREAK.Game
{
    /// <summary>
    /// LEGACY — bảng tra flat "1 disease → 1 bộ hiệu ứng cố định", KHÔNG còn được gameplay
    /// (PlayerState/PlayerController/PlayerCombat/StaminaHUD) sử dụng trực tiếp nữa.
    /// Đã được thay bằng <see cref="DiseaseTierProfile"/> (hệ thống status build-up phân tầng —
    /// mỗi disease có nhiều StatusTier theo %DamagePercentage, xem PlayerState.GetCurrentTierData).
    /// Giữ lại file này chỉ để tránh phá vỡ script/asset cũ còn tham chiếu; không thêm logic mới ở đây.
    /// </summary>
    public static class DiseaseEffects
    {
        // ─────────────────────────────────────────────
        // TỐC ĐỘ DI CHUYỂN
        // ─────────────────────────────────────────────

        public static float GetSpeedMultiplier(DiseaseType disease)
        {
            return disease switch
            {
                DiseaseType.None      => 1.0f,
                DiseaseType.Weakness  => 0.85f,  // Suy nhược: chậm 15%
                DiseaseType.Paralysis => 0.50f,  // Tê liệt: chậm 50%
                DiseaseType.Bleeding  => 0.90f,  // Chảy máu: chậm nhẹ
                DiseaseType.Frenzy    => 1.30f,  // Điên cuồng: tăng 30% tốc độ

                _ => 1.0f
            };
        }


        public static bool BlocksJump(DiseaseType disease)
        {
            return disease switch
            {
                DiseaseType.Paralysis => true,  // Tê liệt: không nhảy được
                _ => false
            };
        }

        public static bool BlocksSprint(DiseaseType disease)
        {
            return disease switch
            {
                DiseaseType.Paralysis => true,  // Tê liệt: không chạy được
                DiseaseType.Weakness  => true,  // Suy nhược: không chạy được
                _ => false
            };
        }


        public static bool BlocksCrawlWhenIncapacitated(DiseaseType disease)
        {
            return disease switch
            {
                DiseaseType.Paralysis => true,  // Tê liệt: gục thì nằm yên
                _ => false
            };
        }

        // ─────────────────────────────────────────────

        public static float GetKnockbackReceivedMultiplier(DiseaseType disease)
        {
            return disease switch
            {
                DiseaseType.Weakness  => 1.5f,  // Suy nhược: bị đẩy bay xa hơn 50%
                DiseaseType.Frenzy    => 0.7f,  // Điên cuồng: kháng knockback
                _ => 1.0f
            };
        }


        public static float GetDamageOverTimePerSecond(DiseaseType disease)
        {
            return disease switch
            {
                DiseaseType.Bleeding  => 2f,   // Chảy máu: +2% mỗi giây
                _ => 0f
            };
        }

        // ─────────────────────────────────────────────
        // THỜI GIAN GỤC NGÃ (trước khi biến đổi thành Infected)
        // ─────────────────────────────────────────────

        /// <summary>Hệ số nhân vào maxIncapacitationTime — bệnh nặng thì thời gian chờ cứu ngắn hơn, tạo áp lực.</summary>
        public static float GetIncapacitationTimeMultiplier(DiseaseType disease)
        {
            return disease switch
            {
                DiseaseType.Paralysis => 0.7f,   // Tê liệt: mau hết giờ hơn, cứu gấp
                DiseaseType.Weakness  => 1.15f,  // Suy nhược: có thêm chút thời gian
                _ => 1.0f
            };
        }
    }
}
