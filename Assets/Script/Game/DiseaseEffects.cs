using UnityEngine;

namespace OUTBREAK.Game
{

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
    }
}
