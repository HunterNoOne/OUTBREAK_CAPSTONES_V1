
using Fusion;
using UnityEngine;
using Outbreak.Inventory;

namespace OUTBREAK.Game
{
    public partial class PlayerState
    {
        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_ShowOwnerNotification(string message)
        {
            Outbreak.UI.ItemToastNotificationUI.ShowNotification(message);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            if (IsInfected && !IsIncapacitated)
                TickEvolution();
            UpdateTemporaryStatuses();
            TickBleeding();
            TickInfectiousExposure();
            ApplyDiseaseModifiers();
            UpdateFrenzyMeter();

            if (IsIncapacitated)
            {
                if (IsRepairingMachine) IsRepairingMachine = false;
                if (IsInfected)
                {
                    if (IncapacitationTimer > 0f)
                        IncapacitationTimer -= Runner.DeltaTime;
                    if (IncapacitationTimer <= 0f)
                        RecoverInfected();
                    return;
                }

                // Đếm ngược, hết giờ → biến đổi
                if (IncapacitationTimer > 0f)
                {
                    IncapacitationTimer -= Runner.DeltaTime;

                    // Cảnh báo sắp biến đổi — chỉ bắn 1 lần mỗi đợt gục ngã
                    if (!_hasFiredConversionWarning && IncapacitationTimer <= conversionWarningTime)
                    {
                        _hasFiredConversionWarning = true;
                        OnConversionWarning?.Invoke();
                    }

                    if (IncapacitationTimer <= 0f)
                        ConvertIntoInfected();
                }
            }
            else
            {
                // DOT — Sát thương liên tục theo TẦNG bệnh hiện tại. Tầng cao hơn (đã tích lũy % lớn hơn)
                // sẽ có DOT nặng hơn — đây là phần cốt lõi của cơ chế "build-up phân tầng": bệnh tự leo
                // thang mức độ nghiêm trọng theo thời gian, không cần đợi bị đánh thêm.
                StatusTier tier = GetCurrentTierData(out int tierIndex);
                float dot = tierIndex >= 0 ? tier.damageOverTimePerSecond : 0f;

                if (dot > 0f)
                {
                    // TÍCH HỢP HỆ THỐNG MỚI (IMMUNITY BOOST - Tăng 60% kháng)
                    var statusManager = GetComponent<PlayerStatusManager>();
                    if (statusManager != null && statusManager.HasStatusId("immunity"))
                    {
                        dot *= 0.4f; // Chỉ nhận 40% sát thương DOT
                    }

                    DamagePercentage += dot * Runner.DeltaTime;

                    // % vừa tăng có thể đẩy sang tầng mới ngay trong lúc DOT tick (không cần bị đánh lại)
                    ApplyDiseaseModifiers();

                    float resistance = _stats != null ? _stats.Resistance : baseResistance;
                    if (DamagePercentage >= resistance)
                        EnterIncapacitated();
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────
        /// <summary>
        /// FrenzyMeter tăng dần khi TỔNG DamagePercentage vượt ngưỡng nguy kịch (staminaStressThreshold2),
        /// bất kể đang mắc bệnh gì — tự giảm dần khi tụt xuống dưới ngưỡng. Chạy mỗi tick, độc lập với
        /// DOT/Incapacitated, để phản ánh đúng "đang trong tình trạng nguy kịch bao lâu".
        /// </summary>
        private void UpdateFrenzyMeter()
        {
            bool inCriticalStress = !IsIncapacitated && !IsInfected && DamagePercentage >= StaminaStressThreshold2;

            float delta = (inCriticalStress ? FrenzyGainPerSecond : -FrenzyDecayPerSecond) * Runner.DeltaTime;
            FrenzyMeter = Mathf.Clamp(FrenzyMeter + delta, 0f, 100f);
        }

       
        private PlayerRef _lastAttacker;

        public void ApplyDamageAndDisease(float damageAdded, DiseaseType disease, PlayerRef attacker = default)
        {
            if (!HasStateAuthority) return;
            if (IsInfected)        return; // Infected không nhận đòn lethal
            if (IsIncapacitated)   return; // Đang gục không nhận thêm

            if (attacker != PlayerRef.None)
                _lastAttacker = attacker;

            // CƠ CHẾ KHẨU TRANG (Mask): Triệt tiêu đòn tấn công dạng khí độc / mầm bệnh
            if (HasMaskEquipped && disease != DiseaseType.None)
            {
                BreakMask();
                var eq = GetComponent<PlayerEquipmentManager>();
                if (eq != null) eq.UnequipItem(EquipSlot.Face);
                var inv = GetComponent<InventoryManager>();
                if (inv != null) inv.RemoveItemById("Mask", 1);
                // Code này chạy trên Host → gửi toast về đúng máy nạn nhân, không hiện trên màn Host.
                RPC_ShowOwnerNotification("Mask filtered out the toxic gas attack!");
                return; // Triệt tiêu hoàn toàn đòn lây nhiễm!
            }

            // TÍCH HỢP HỆ THỐNG MỚI (IMMUNITY BOOST - Tăng 60% kháng)
            var statusManager = GetComponent<PlayerStatusManager>();
            if (statusManager != null && statusManager.HasStatusId("immunity"))
            {
                damageAdded *= 0.4f; // Giảm sát thương nhận vào 60%
            }

            DamagePercentage += damageAdded;

            if (disease != DiseaseType.None)
            {
                AddDiseaseExposure(disease);
                CurrentDisease = disease;
            }

            // Luôn kiểm tra lại tầng sau khi % thay đổi — dù đòn đánh này không lây bệnh mới,
            // % tích lũy tăng vẫn có thể đẩy bệnh đang mắc sang tầng nặng hơn.
            ApplyDiseaseModifiers();

            // Gục ngã khi % vượt ngưỡng kháng
            float resistance = _stats != null ? _stats.Resistance : baseResistance;
            if (DamagePercentage >= resistance)
                EnterIncapacitated();
        }

        public void ApplyInfectedDamage(float damage)
        {
            if (!HasStateAuthority || !IsInfected || IsIncapacitated || damage <= 0f)
                return;

            InfectedHealth = Mathf.Max(0f, InfectedHealth - damage);
            ShowBiteHit();
            if (InfectedHealth > 0f)
                return;

            IsIncapacitated = true;
            IncapacitationTimer = infectedRecoveryDelay;
            Debug.Log($"[PlayerState.Combat] {Object.InputAuthority} Infected bị hạ, hồi phục sau {infectedRecoveryDelay:F1}s.");
        }

        private void RecoverInfected()
        {
            InfectedHealth = infectedMaxHealth;
            IsIncapacitated = false;
            IncapacitationTimer = 0f;
            Debug.Log($"[PlayerState.Combat] {Object.InputAuthority} Infected đã hồi phục đầy máu.");
        }

        private Coroutine _biteFlash;

        public void ShowBiteHit()
        {
            if (!HasStateAuthority)
                return;
            RPC_ShowBiteHit();
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_ShowBiteHit()
        {
            if (_biteFlash != null)
                StopCoroutine(_biteFlash);
            _biteFlash = StartCoroutine(FlashBodyRed());
        }

        private System.Collections.IEnumerator FlashBodyRed()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(false);
            var block = new MaterialPropertyBlock();
            Color hit = new Color(1f, 0.15f, 0.1f, 1f);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null) continue;
                renderer.GetPropertyBlock(block);
                block.SetColor("_BaseColor", hit);
                block.SetColor("_EmissiveColor", hit * 2f);
                renderer.SetPropertyBlock(block);
            }

            yield return new WaitForSeconds(0.18f);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                    renderers[i].SetPropertyBlock(null);
            }
        }

        // ─────────────────────────────────────────────────────────────────
        /// <summary>
        /// Tra tầng bệnh hiện tại (theo CurrentDisease + DamagePercentage) và áp modifier tương ứng
        /// vào PlayerStats. Chỉ thực sự gỡ/áp lại modifier khi TẦNG THAY ĐỔI (tránh gọi
        /// AddModifier/RemoveModifier lãng phí mỗi tick khi vẫn đứng yên trong 1 tầng).
        /// </summary>
        private void ApplyDiseaseModifiers()
        {
            if (_stats == null) return;

            StatusTier tier = GetCurrentTierData(out int tierIndex);

            if (tierIndex == _lastAppliedTierIndex && CurrentDisease == _lastAppliedTierDisease) return; // Chưa đổi tầng, không cần làm gì thêm
            _lastAppliedTierIndex = tierIndex;
            _lastAppliedTierDisease = CurrentDisease;

            _stats.RemoveModifier("Disease_SpeedMult");
            _stats.RemoveModifier("Disease_KnockbackMult");

            if (tierIndex < 0) return; // Không mắc bệnh / chưa vào tầng nào → chỉ cần gỡ modifier cũ

            float speedDelta     = tier.speedMultiplier - 1f;               // Compute() dùng dạng delta (total += value)
            float knockbackDelta = tier.knockbackReceivedMultiplier - 1f;

            if (!Mathf.Approximately(speedDelta, 0f))
                _stats.AddModifier(new StatModifier("Disease_SpeedMult", StatType.MoveSpeed, speedDelta));

            if (!Mathf.Approximately(knockbackDelta, 0f))
                _stats.AddModifier(new StatModifier("Disease_KnockbackMult", StatType.KnockbackReceived, knockbackDelta));

            Debug.Log($"[PlayerState.Combat] {Object.InputAuthority} → Tầng bệnh mới: {CurrentDisease} #{tierIndex} ({tier.tierName})");
        }

        // ─────────────────────────────────────────────────────────────────
        private void EnterIncapacitated()
        {
            IsIncapacitated     = true;

            if (_lastAttacker != PlayerRef.None)
                Outbreak.Game.MatchStatsTracker.Instance?.RecordDownInflicted(_lastAttacker);

            // Thời gian gục ngã thay đổi theo TẦNG bệnh đang mắc lúc gục (tầng nặng → mau hết giờ hơn).
            StatusTier tier = GetCurrentTierData(out int tierIndex);
            float incapMultiplier = tierIndex >= 0 ? tier.incapacitationTimeMultiplier : 1f;
            IncapacitationTimer = maxIncapacitationTime * incapMultiplier;

            _hasFiredConversionWarning = false;
            Debug.Log($"[PlayerState.Combat] {Object.InputAuthority} ({CurrentRole}) bị gục ngã! (timer={IncapacitationTimer:F1}s, disease={CurrentDisease}, tier={tierIndex})");
        }


        public void Revive(float percentToReduce, PlayerRef rescuer = default)
        {
            if (!HasStateAuthority || !IsIncapacitated) return;

            if (rescuer != PlayerRef.None)
                Outbreak.Game.MatchStatsTracker.Instance?.RecordRescue(rescuer);

            _lastAttacker = PlayerRef.None;
            IsIncapacitated     = false;
            IncapacitationTimer = 0f;
            _hasFiredConversionWarning = false;

            // Luôn kéo về dưới ngưỡng gục (Resistance) sau khi cứu, không phụ thuộc số liệu
            // percentToReduce được tune tay — tránh trường hợp cứu xong vẫn còn đủ % để gục lại ngay.
            float resistance = _stats != null ? _stats.Resistance : baseResistance;
            float reduced    = DamagePercentage - percentToReduce;
            DamagePercentage = Mathf.Clamp(reduced, 0f, Mathf.Max(0f, resistance - 1f));

            CurrentDisease      = DiseaseType.None;
            FrenzyMeter         = 0f; // Được cứu → hết nguy kịch, reset luôn thanh Kích động
            ClearAllTemporaryStatuses();
            ClearDiseaseExposure();

            // Xóa hết tầng bệnh + modifier liên quan khi được cứu
            ApplyDiseaseModifiers();

            Debug.Log($"[PlayerState.Combat] {Object.InputAuthority} được cứu!");
        }

        public void CureDisease(float damageReduced = 20f)
        {
            if (!HasStateAuthority) return;

            CurrentDisease   = DiseaseType.None;
            DamagePercentage = Mathf.Max(0f, DamagePercentage - damageReduced);
            ClearAllTemporaryStatuses();
            ClearDiseaseExposure();

            ApplyDiseaseModifiers();
            // Xóa toàn bộ debuff tốc độ và knockback do bệnh gây ra
            _stats?.RemoveModifier("Disease_SpeedMult");
            _stats?.RemoveModifier("Disease_KnockbackMult");

            Debug.Log($"[PlayerState.Combat] {Object.InputAuthority} đã được tiêm Vaccine giải độc thành công!");
        }
    }
}
