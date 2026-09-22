using Fusion;
using UnityEngine;
using OUTBREAK.Core;
using System.Collections.Generic;

namespace OUTBREAK.Game
{
    /// <summary>
    /// Xử lý tấn công của mọi role.
    /// Hành vi chiến đấu được định nghĩa hoàn toàn trong CombatProfile (ScriptableObject)
    /// → Thay đổi damage/stun/bệnh chỉ cần sửa asset, không cần sửa code.
    /// 
    /// Rule:
    ///   Infected  → Lethal attack  (gây damage%, lây bệnh, knockback mạnh)
    ///   Survivor  → Push/Stun      (không gây damage, chỉ knockback + stun ngắn)
    ///   DCA       → Push/Stun      (giống Survivor)
    /// </summary>
    public class PlayerCombat : NetworkBehaviour
    {
        [SerializeField] private LayerMask hitLayerMask;

        [Networked] private TickTimer _cooldownTimer { get; set; }

        private PlayerState _myState;
        private PlayerStats _myStats;
        private InfectedAbilityController _infectedAbilities;

        private void Awake()
        {
            _myState = GetComponent<PlayerState>();
            _myStats = GetComponent<PlayerStats>();
            _infectedAbilities = GetComponent<InfectedAbilityController>();
        }

        // ─────────────────────────────────────────────────────────────────
        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;
            if (!GetInput(out NetworkInputData data)) return;
            if (_myState == null || _myState.IsIncapacitated) return;

            // Lấy CombatProfile của role hiện tại
            CombatProfile profile = _myStats?.GetCombatProfile(_myState.CurrentRole);
            if (profile == null) return; // Role này chưa setup profile → không đánh được

            if (_infectedAbilities != null && _infectedAbilities.ShouldConsumePrimaryAttack(data))
                return;

            if (_cooldownTimer.ExpiredOrNotRunning(Runner) && data.Attack)
            {
                PerformAttack(profile, data.Yaw);
            }
        }

        // ─────────────────────────────────────────────────────────────────
        private void PerformAttack(CombatProfile profile, float aimYaw)
        {
            float actualCooldown = _myStats != null
                ? _myStats.GetModifiedStat(StatType.AttackCooldown, profile.attackCooldown)
                : profile.attackCooldown;
            actualCooldown = Mathf.Max(0.05f, actualCooldown);

            _cooldownTimer = TickTimer.CreateFromSeconds(Runner, actualCooldown);
            RPC_PlayAttackFX(_myState.CurrentRole);

            Vector3 origin  = transform.position + Vector3.up;
            Vector3 forward = Quaternion.Euler(0f, aimYaw, 0f) * Vector3.forward;

            float range = _myStats != null
                ? _myStats.GetModifiedStat(StatType.AttackRange, profile.attackRange)
                : profile.attackRange;
            range = Mathf.Max(0.1f, range);

            Collider[] hits = Physics.OverlapSphere(origin, range, hitLayerMask);
            HashSet<PlayerState> processedTargets = new HashSet<PlayerState>();
            bool hitValidTarget = false;
            bool paralysisConsumed = false;

            // Log số lượng mục tiêu lọt vào tầm (chưa lọc)
            Debug.Log($"[PlayerCombat] Quét OverlapSphere thấy {hits.Length} colliders (Layer: {hitLayerMask.value})");

            foreach (Collider col in hits)
            {
                if (col.gameObject == gameObject) continue;

                PlayerState   targetState = col.GetComponentInParent<PlayerState>();
                PlayerController targetCtrl  = col.GetComponentInParent<PlayerController>();

                if (targetState == null)
                {
                    Debug.Log($"[PlayerCombat] Trượt {col.name}: Không tìm thấy PlayerState.");
                    continue;
                }

                if (targetState == _myState)
                    continue;

                if (!processedTargets.Add(targetState))
                    continue;

                // Kiểm tra profile cho phép đánh role này không
                if (!profile.CanHitRole(targetState.CurrentRole))
                {
                    Debug.Log($"[PlayerCombat] Trượt {col.name}: Profile {profile.name} không cho phép đánh Role {targetState.CurrentRole}.");
                    continue;
                }

                // Kiểm tra góc tấn công
                Vector3 dir = (col.transform.position - transform.position).normalized;
                float angle = Vector3.Angle(forward, dir);
                if (angle > profile.attackAngle / 2f)
                {
                    Debug.Log($"[PlayerCombat] Trượt {col.name}: Lệch góc ({angle} > {profile.attackAngle / 2f}).");
                    continue;
                }

                Debug.Log($"[PlayerCombat] {Object.InputAuthority} ({_myState.CurrentRole}) ĐÁNH TRÚNG {col.name} ({targetState.CurrentRole})");
                hitValidTarget = true;

                // ── Sát thương thật (chỉ khi isLethal) ─────────────────
                if (profile.isLethal && profile.damagePerHit > 0f)
                {
                    float outgoingDamage = profile.damagePerHit * (_myStats != null ? _myStats.DamageMultiplier : 1f);
                    targetState.ApplyDamageAndDisease(outgoingDamage, profile.diseaseToApply);
                }

                if (!paralysisConsumed && _infectedAbilities != null && _myState.IsInfected)
                    paralysisConsumed = _infectedAbilities.TryApplyParalysisStrike(targetState);

                // ── Knockback & Stun (mọi loại tấn công đều có) ─────────
                if (targetCtrl != null)
                {
                    float force = profile.knockbackBaseForce;

                    // Nếu lethal, cộng thêm dựa theo % sát thương (Brawlhalla style)
                    if (profile.isLethal)
                    {
                        force += targetState.DamagePercentage * 0.1f;
                        force *= _myStats != null ? _myStats.DamageMultiplier : 1f;
                    }

                    // Nhân theo stat của nạn nhân (nếu có) — KnockbackReceived đã bao gồm modifier
                    // từ tầng bệnh hiện tại (PlayerState.Combat.ApplyDiseaseModifiers). Nếu nạn nhân
                    // không có PlayerStats, fallback tra trực tiếp theo Status Tier.
                    PlayerStats targetStats = targetCtrl.GetComponent<PlayerStats>();
                    if (targetStats != null)
                        force *= targetStats.KnockbackReceived;
                    else
                        force *= targetState.GetCurrentTierData(out _).knockbackReceivedMultiplier;

                    Vector3 knockDir = dir;
                    knockDir.y = 0.35f;
                    knockDir.Normalize();

                    targetCtrl.ApplyKnockback(knockDir * force, profile.stunDuration);
                }
            }


            _infectedAbilities?.NotifyMeleeAttackResolved(hitValidTarget);
        }

        // ─────────────────────────────────────────────────────────────────
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayAttackFX(PlayerRole attackerRole)
        {
            GetComponent<PlayerController>()?.PlayRoleAttackAnimation();

            // TODO: Phát animation và âm thanh khác nhau theo role
            string anim = attackerRole == PlayerRole.Infected ? "Attack_Infected" : "Attack_Push";
            Debug.Log($"[PlayerCombat] FX: {anim} bởi {Object.InputAuthority}");
        }
    }
}
