using Fusion;
using UnityEngine;
using OUTBREAK.Core;

namespace OUTBREAK.Game
{
    /// <summary>Role profiles share the same world-space melee query, including converted survivors.</summary>
    public class PlayerCombat : NetworkBehaviour
    {
        [SerializeField] private LayerMask hitLayerMask;
        [SerializeField, Min(0f)] private float infectedHitDelay = 0.2f;
        [Networked] private TickTimer _cooldownTimer { get; set; }
        [Networked] private TickTimer _hitTimer { get; set; }
        [Networked] private NetworkBool _attackQueued { get; set; }
        [Networked] private float _attackYaw { get; set; }
        [Networked] private PlayerRole _attackRole { get; set; }

        private PlayerState _myState;
        private PlayerStats _myStats;
        private PlayerController _controller;
        private InfectedAbilityController _infectedAbilities;

        private void Awake()
        {
            _myState = GetComponent<PlayerState>();
            _myStats = GetComponent<PlayerStats>();
            _controller = GetComponent<PlayerController>();
            _infectedAbilities = GetComponent<InfectedAbilityController>();
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;
            if (_myState == null || _myState.IsIncapacitated || (_controller != null && _controller.IsStunned))
            {
                _attackQueued = false;
                return;
            }

            CombatProfile profile = _myStats?.GetCombatProfile(_myState.CurrentRole);
            if (profile == null) return;
            if (_attackQueued && _attackRole != _myState.CurrentRole) _attackQueued = false;
            if (_attackQueued && _hitTimer.ExpiredOrNotRunning(Runner)) ResolveAttack(profile);
            if (!GetInput(out NetworkInputData data)) return;
            if (_infectedAbilities != null && _infectedAbilities.ShouldConsumePrimaryAttack(data)) return;
            if (_attackQueued || !_cooldownTimer.ExpiredOrNotRunning(Runner) || !data.Attack) return;

            float cooldown = _myStats != null
                ? _myStats.GetModifiedStat(StatType.AttackCooldown, profile.attackCooldown) : profile.attackCooldown;
            _cooldownTimer = TickTimer.CreateFromSeconds(Runner, Mathf.Max(0.05f, cooldown));
            _attackYaw = data.Yaw;
            _attackRole = _myState.CurrentRole;
            RPC_PlayAttackFX();
            if (_myState.IsInfected)
            {
                _attackQueued = true;
                _hitTimer = TickTimer.CreateFromSeconds(Runner, Mathf.Max(0.01f, infectedHitDelay));
            }
            else ResolveAttack(profile);
        }

        private void ResolveAttack(CombatProfile profile)
        {
            _attackQueued = false;
            _hitTimer = default;
            Vector3 forward = Quaternion.Euler(0f, _attackYaw, 0f) * Vector3.forward;
            float range = _myStats != null
                ? _myStats.GetModifiedStat(StatType.AttackRange, profile.attackRange) : profile.attackRange;
            MeleeAttackQuery.Resolve(_myState, _myStats, profile,
                MeleeAttackQuery.GetOrigin(transform, forward), forward, Mathf.Max(0.1f, range),
                hitLayerMask, _infectedAbilities);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayAttackFX()
        {
            _controller?.PlayRoleAttackAnimation();
        }
    }
}
