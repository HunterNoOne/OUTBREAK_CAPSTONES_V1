using Fusion;
using UnityEngine;
using OUTBREAK.Game;
using OUTBREAK.Core;

namespace Outbreak.Infected
{
    public class InfectedCombat : NetworkBehaviour
    {
        [Header("Attack Settings")]
        [SerializeField] private float attackCooldown = 1.5f;
        [SerializeField] private float attackDamage = 20f;
        [SerializeField] private float attackRange = 1.5f;
        [SerializeField] private Transform attackPoint; // Empty GO ở miệng Infe
        [SerializeField] private LayerMask playerLayer; // Gắn layer của Player

        [Header("Attack Timing")]
        [SerializeField, Min(0f)] private float attackHitDelay = 0.2f;

        private Animator _animator;
        private InfectedController _controller;
        private InfectedAbilityController _abilities;
        private InfectedSabotage _sabotage;
        private PlayerState _state;
        private PlayerStats _stats;

        [Networked] private TickTimer attackTimer { get; set; }
        [Networked] private TickTimer attackHitTimer { get; set; }
        [Networked] private NetworkBool attackQueued { get; set; }
        [Networked] private float pendingAttackYaw { get; set; }

        private static readonly int AnimAttackHash = Animator.StringToHash("Attack");

        private void Awake()
        {
            _animator = InfectedAnimatorResolver.Find(gameObject);
            _controller = GetComponent<InfectedController>();
            _abilities = GetComponent<InfectedAbilityController>();
            _sabotage = GetComponent<InfectedSabotage>();
            _state = GetComponent<PlayerState>();
            _stats = GetComponent<PlayerStats>();
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;
            if (_state == null || !_state.IsNetworkReady || !_state.IsInfected || _state.IsIncapacitated
                || (_controller != null && _controller.IsStunned))
            {
                attackQueued = false;
                return;
            }

            if (attackQueued && attackHitTimer.ExpiredOrNotRunning(Runner))
                ResolveQueuedAttack();

            if (!GetInput(out NetworkInputData inputData)) return;

            // Đang đập E-Box → không vung đòn thường
            if (_sabotage != null && _sabotage.IsSwinging) return;

            if (_abilities != null && _abilities.ShouldConsumePrimaryAttack(inputData))
                return;

            // Attack (Chuột trái)
            if (inputData.Attack && !attackQueued && attackTimer.ExpiredOrNotRunning(Runner))
            {
                CombatProfile profile = _stats?.GetCombatProfile(PlayerRole.Infected);
                float cooldown = profile != null ? profile.attackCooldown : attackCooldown;
                cooldown = _stats != null
                    ? _stats.GetModifiedStat(StatType.AttackCooldown, cooldown)
                    : cooldown;
                attackTimer = TickTimer.CreateFromSeconds(Runner, Mathf.Max(0.05f, cooldown));
                pendingAttackYaw = inputData.Yaw;
                attackQueued = true;
                attackHitTimer = TickTimer.CreateFromSeconds(Runner, Mathf.Max(0.01f, attackHitDelay));
                RPC_PlayAttackAnimation();
            }
        }

        /// <summary>
        /// Optional animation event. The authority tick timer also resolves attacks without events.
        /// </summary>
        public void OnAttackHitFrame()
        {
            if (!HasStateAuthority || !attackQueued || _state == null || _state.IsIncapacitated
                || (_controller != null && _controller.IsStunned)) return;
            ResolveQueuedAttack();
        }

        private void ResolveQueuedAttack()
        {
            attackQueued = false;
            attackHitTimer = default;

            CombatProfile profile = _stats?.GetCombatProfile(PlayerRole.Infected);
            float range = profile != null ? profile.attackRange : attackRange;
            range = _stats != null ? _stats.GetModifiedStat(StatType.AttackRange, range) : range;
            Vector3 forward = Quaternion.Euler(0f, pendingAttackYaw, 0f) * Vector3.forward;
            Vector3 origin = MeleeAttackQuery.GetOrigin(transform, forward, attackPoint);
            MeleeAttackQuery.Resolve(_state, _stats, profile, origin, forward,
                Mathf.Max(0.1f, range), playerLayer, _abilities, attackDamage);
        }
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayAttackAnimation()
        {
            if (_animator != null)
            {
                _animator.ResetTrigger(AnimAttackHash);
                _animator.SetTrigger(AnimAttackHash);
            }

            PlayerCamera cameraController = GetComponent<PlayerCamera>();
            if (cameraController != null)
                cameraController.PlayInfectedAttackFeedback();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Vector3 origin = MeleeAttackQuery.GetOrigin(transform, transform.forward, attackPoint);
            PlayerStats stats = GetComponent<PlayerStats>();
            CombatProfile profile = stats != null ? stats.GetCombatProfile(PlayerRole.Infected) : null;
            float range = profile != null ? profile.attackRange : attackRange;
            Gizmos.DrawWireSphere(origin, stats != null ? stats.GetModifiedStat(StatType.AttackRange, range) : range);
        }
    }
}
