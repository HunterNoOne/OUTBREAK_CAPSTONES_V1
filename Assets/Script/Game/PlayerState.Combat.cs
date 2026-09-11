
using Fusion;
using UnityEngine;

namespace OUTBREAK.Game
{
    public partial class PlayerState
    {
        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            if (IsIncapacitated)
            {
                // Đếm ngược, hết giờ → biến đổi
                if (IncapacitationTimer > 0f)
                {
                    IncapacitationTimer -= Runner.DeltaTime;
                    if (IncapacitationTimer <= 0f)
                        ConvertIntoInfected();
                }
            }
            else
            {
                // DOT — Sát thương liên tục từ bệnh (Bleeding...)
                float dot = DiseaseEffects.GetDamageOverTimePerSecond(CurrentDisease);
                if (dot > 0f)
                    DamagePercentage += dot * Runner.DeltaTime;
            }
        }

       
        public void ApplyDamageAndDisease(float damageAdded, DiseaseType disease)
        {
            if (!HasStateAuthority) return;
            if (IsInfected)        return; // Infected không nhận đòn lethal
            if (IsIncapacitated)   return; // Đang gục không nhận thêm

            DamagePercentage += damageAdded * (_stats != null ? _stats.DamageMultiplier : 1f);

            if (disease != DiseaseType.None)
            {
                CurrentDisease = disease;

                // Áp modifier bệnh vào PlayerStats (nếu có)
                if (_stats != null)
                    ApplyDiseaseModifiers(disease);
            }

            // Gục ngã khi % vượt ngưỡng kháng
            float resistance = _stats != null ? _stats.Resistance : baseResistance;
            if (DamagePercentage >= resistance)
                EnterIncapacitated();
        }

        // ─────────────────────────────────────────────────────────────────
        private void ApplyDiseaseModifiers(DiseaseType disease)
        {
            _stats.RemoveModifier("Disease_SpeedMult");
            _stats.RemoveModifier("Disease_KnockbackMult");

            float speedMult     = DiseaseEffects.GetSpeedMultiplier(disease) - 1f; // Chuyển về delta
            float knockbackMult = DiseaseEffects.GetKnockbackReceivedMultiplier(disease) - 1f;

            if (!Mathf.Approximately(speedMult, 0f))
                _stats.AddModifier(new StatModifier("Disease_SpeedMult", StatType.MoveSpeed, speedMult));

            if (!Mathf.Approximately(knockbackMult, 0f))
                _stats.AddModifier(new StatModifier("Disease_KnockbackMult", StatType.KnockbackReceived, knockbackMult));
        }

        // ─────────────────────────────────────────────────────────────────
        private void EnterIncapacitated()
        {
            IsIncapacitated     = true;
            IncapacitationTimer = maxIncapacitationTime;
            Debug.Log($"[PlayerState.Combat] {Object.InputAuthority} ({CurrentRole}) bị gục ngã!");
        }


        public void Revive(float percentToReduce)
        {
            if (!HasStateAuthority || !IsIncapacitated) return;

            IsIncapacitated     = false;
            IncapacitationTimer = 0f;
            DamagePercentage    = Mathf.Max(0f, DamagePercentage - percentToReduce);
            CurrentDisease      = DiseaseType.None;

            // Xóa modifier bệnh khi được cứu
            _stats?.RemoveModifier("Disease_SpeedMult");
            _stats?.RemoveModifier("Disease_KnockbackMult");

            Debug.Log($"[PlayerState.Combat] {Object.InputAuthority} được cứu!");
        }

        public void CureDisease(float damageReduced = 20f)
        {
            if (!HasStateAuthority) return;

            CurrentDisease   = DiseaseType.None;
            DamagePercentage = Mathf.Max(0f, DamagePercentage - damageReduced);

            // Xóa toàn bộ debuff tốc độ và knockback do bệnh gây ra
            _stats?.RemoveModifier("Disease_SpeedMult");
            _stats?.RemoveModifier("Disease_KnockbackMult");

            Debug.Log($"[PlayerState.Combat] {Object.InputAuthority} đã được tiêm Vaccine giải độc thành công!");
        }
    }
}
