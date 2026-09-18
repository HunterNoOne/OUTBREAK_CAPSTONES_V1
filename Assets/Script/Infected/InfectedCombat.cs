using Fusion;
using UnityEngine;
using OUTBREAK.Game;

namespace Outbreak.Infected
{
    public class InfectedCombat : NetworkBehaviour
    {
        [Header("Attack Settings")]
        [SerializeField] private float attackCooldown = 1.5f;
        [SerializeField] private float attackDamage = 20f;
        [SerializeField] private float attackRange = 1.5f;
        [SerializeField] private float attackRadius = 1f;
        [SerializeField] private Transform attackPoint; // Empty GO ở miệng Infe
        [SerializeField] private LayerMask playerLayer; // Gắn layer của Player

        [Header("Howl Settings")]
        [SerializeField] private float howlCooldown = 10f;
        [SerializeField] private float howlDuration = 4f;
        [SerializeField] private float howlSpeedMultiplier = 1.5f;

        private Animator _animator;
        private InfectedController _controller;

        [Networked] private TickTimer attackTimer { get; set; }
        [Networked] private TickTimer howlTimer { get; set; }
        [Networked] private TickTimer howlActiveTimer { get; set; }

        private static readonly int AnimAttackHash = Animator.StringToHash("Attack");
        private static readonly int AnimHowlHash = Animator.StringToHash("Howl");

        private void Awake()
        {
            _animator = GetComponentInChildren<Animator>();
            _controller = GetComponent<InfectedController>();
        }

        public override void FixedUpdateNetwork()
        {
            if (!GetInput(out NetworkInputData inputData)) return;
            if (_controller != null && _controller.IsStunned) return;

            // Xử lý Howl speed buff
            if (_controller != null)
            {
                if (howlActiveTimer.IsRunning)
                    _controller.SpeedMultiplier = howlSpeedMultiplier;
                else
                    _controller.SpeedMultiplier = 1f;
            }

            if (!HasStateAuthority) return;

            // Attack (Chuột trái)
            if (inputData.Attack && attackTimer.ExpiredOrNotRunning(Runner))
            {
                attackTimer = TickTimer.CreateFromSeconds(Runner, attackCooldown);
                if (_animator != null) _animator.SetTrigger(AnimAttackHash);
            }

            // Howl (Phím F - UseItem)
            if (inputData.UseItem && howlTimer.ExpiredOrNotRunning(Runner))
            {
                howlTimer = TickTimer.CreateFromSeconds(Runner, howlCooldown);
                howlActiveTimer = TickTimer.CreateFromSeconds(Runner, howlDuration);
                if (_animator != null) _animator.SetTrigger(AnimHowlHash);
            }
        }

        /// <summary>
        /// Hàm này cần được gọi bằng Animation Event trong Unity Animator
        /// tại frame mà mõm chó cắn xuống.
        /// </summary>
        public void OnAttackHitFrame()
        {
            if (!HasStateAuthority) return;

            Vector3 origin = attackPoint != null ? attackPoint.position : transform.position + transform.forward * attackRange;
            
            Collider[] hits = Physics.OverlapSphere(origin, attackRadius, playerLayer);
            foreach (var hit in hits)
            {
                if (hit.gameObject == gameObject) continue; // Bỏ qua bản thân
                if (hit.transform.IsChildOf(transform)) continue;
                
                var playerState = hit.GetComponentInParent<PlayerState>();
                if (playerState != null && !playerState.IsIncapacitated)
                {
                    // Trừ máu phe người
                    playerState.ApplyDamageAndDisease(attackDamage, DiseaseType.None);
                    
                    // Gây Knockback nhẹ
                    var targetController = hit.GetComponentInParent<PlayerController>();
                    if (targetController != null)
                    {
                        Vector3 pushDir = (hit.transform.position - transform.position).normalized;
                        targetController.ApplyKnockback(pushDir * 5f, 0.25f);
                    }
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Vector3 origin = attackPoint != null ? attackPoint.position : transform.position + transform.forward * attackRange;
            Gizmos.DrawWireSphere(origin, attackRadius);
        }
    }
}
