using Fusion;
using UnityEngine;
using OUTBREAK.Core;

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

        private void Awake()
        {
            _myState = GetComponent<PlayerState>();
            _myStats = GetComponent<PlayerStats>();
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

            if (_cooldownTimer.ExpiredOrNotRunning(Runner) && data.Attack)
            {
                PerformAttack(profile);
            }
        }

        // ─────────────────────────────────────────────────────────────────
        private void PerformAttack(CombatProfile profile)
        {
            // Tính cooldown thực tế từ PlayerStats (modifier có thể giảm cooldown)
            float actualCooldown = _myStats != null ? _myStats.AttackCooldown : profile.attackCooldown;
            // Profile override cooldown nếu khác base
            actualCooldown = profile.attackCooldown;

            _cooldownTimer = TickTimer.CreateFromSeconds(Runner, actualCooldown);
            RPC_PlayAttackFX(_myState.CurrentRole);

            Vector3 origin  = transform.position + Vector3.up;
            Vector3 forward = transform.forward;

            // Tầm đánh thực tế có thể bị modify bởi skill
            float range = _myStats != null ? _myStats.AttackRange : profile.attackRange;
            range = profile.attackRange; // Profile override

            Collider[] hits = Physics.OverlapSphere(origin, range, hitLayerMask);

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

                // ── Sát thương thật (chỉ khi isLethal) ─────────────────
                if (profile.isLethal && profile.damagePerHit > 0f)
                {
                    targetState.ApplyDamageAndDisease(profile.damagePerHit, profile.diseaseToApply);
                }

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

                    // Nhân theo bệnh của nạn nhân
                    force *= DiseaseEffects.GetKnockbackReceivedMultiplier(targetState.CurrentDisease);

                    // Nhân theo stat của nạn nhân (nếu có)
                    PlayerStats targetStats = targetCtrl.GetComponent<PlayerStats>();
                    if (targetStats != null)
                        force *= targetStats.KnockbackReceived;

                    Vector3 knockDir = dir;
                    knockDir.y = 0.35f;
                    knockDir.Normalize();

                    targetCtrl.ApplyKnockback(knockDir * force, profile.stunDuration);
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayAttackFX(PlayerRole attackerRole)
        {
            // TODO: Phát animation và âm thanh khác nhau theo role
            string anim = attackerRole == PlayerRole.Infected ? "Attack_Infected" : "Attack_Push";
            Debug.Log($"[PlayerCombat] FX: {anim} bởi {Object.InputAuthority}");
        }
    }
}
