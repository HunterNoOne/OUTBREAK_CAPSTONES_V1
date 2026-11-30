using Fusion;
using Outbreak.Character;
using UnityEngine;
using OUTBREAK.Game; // Namespace cho PlayerState, PlayerStats

namespace Outbreak.Infected
{
    public class InfectedController : CharacterControllerBase
    {
        [Header("Movement Settings")]
        [SerializeField, Min(0f)] private float slowSpeed = 2f;
        [SerializeField, Min(0f)] private float moveSpeed = 9f;
        [SerializeField, Min(0f)] private float runSpeed = 14f;
        [SerializeField] private float rotationSpeed = 15f;
#pragma warning disable CS0414
        [SerializeField] private float jumpForce = 6f;
#pragma warning restore CS0414

        [Networked] private NetworkBool _jumpInputHeld { get; set; }
        [Networked] private TickTimer _jumpAnimationLockTimer { get; set; }

        public override bool IsStunned => _stunTimeRemaining > 0f || _npcDetentionPanelTimeRemaining > 0f;
        public bool IsSlowWalking => playerStamina != null && playerStamina.State == MovementState.SlowWalking;
        // Components
        private InfectedAbilityController _abilities;
        private InfectedSabotage _sabotage;
        private Animator _animator;

        private static readonly int AnimSpeedHash = Animator.StringToHash("Speed");
        private static readonly int AnimJumpHash = Animator.StringToHash("Jump");
        private static readonly int AnimFallHash = Animator.StringToHash("Fall");
        private static readonly int AnimStunHash = Animator.StringToHash("Stun");

        [Networked] private float AnimSpeed { get; set; }
        [Networked] public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>
        /// Danh sách toàn bộ InfectedController đang active trong scene (Zero-GC registry cho AI/Radar).
        /// </summary>
        public static readonly System.Collections.Generic.List<InfectedController> AllInfected = new System.Collections.Generic.List<InfectedController>();

        private void OnEnable()
        {
            if (!AllInfected.Contains(this))
                AllInfected.Add(this);
        }

        private void OnDisable()
        {
            AllInfected.Remove(this);
        }

        protected override void Awake()
        {
            base.Awake();
            _abilities = GetComponent<InfectedAbilityController>();
            _sabotage = GetComponent<InfectedSabotage>();
            _animator = InfectedAnimatorResolver.Find(gameObject);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            TickStatusTimers(Runner.DeltaTime);

            if (!GetInput(out NetworkInputData inputData)) return;

            // Phải gồm cả NPC detention — ApplyNPCDetention chỉ ghi _npcDetentionPanelTimeRemaining
            bool isStunned = IsStunned;
            bool isIncapacitated = false;
            float staminaDrainMult = 1f;
            float staminaRegenMult = 1f;

            if (_playerState != null && _playerState.IsNetworkReady)
            {
                isIncapacitated = _playerState.IsIncapacitated;
                _playerState.GetStaminaMultipliers(out staminaDrainMult, out staminaRegenMult);
            }

            InfectedAbilityController outbreak = _abilities != null ? _abilities : GetComponent<InfectedAbilityController>();
            bool outbreakWindup = outbreak != null && outbreak.IsOutbreakWindingUp;
            bool outbreakActive = outbreak != null && outbreak.IsOutbreakActive;
            bool feverLocked = outbreak != null && outbreak.FeverLocksMovement;
            bool jumpAnimationLocked = !_jumpAnimationLockTimer.ExpiredOrNotRunning(Runner);
            // Đang đập E-Box: đứng yên, camera vẫn xoay tự do
            bool sabotaging = _sabotage != null && _sabotage.IsSwinging;
            Vector2 moveInput = isStunned || jumpAnimationLocked || outbreakWindup || feverLocked || sabotaging ? Vector2.zero : inputData.Move;
            bool isMoving = moveInput.sqrMagnitude > 0.001f;
            bool slowRequested = (bool)inputData.SlowWalk;
            bool runRequested = (bool)inputData.Sprint && !slowRequested && !isIncapacitated
                && (_playerState == null || !_playerState.IsNetworkReady || !_playerState.CurrentTierBlocksSprint);

            bool canRun = false;
            if (playerStamina != null)
            {
                if (Runner.IsForward)
                    canRun = playerStamina.UpdateStamina(runRequested, slowRequested, isMoving, Runner.DeltaTime, staminaDrainMult, staminaRegenMult, outbreakActive);
                else
                    canRun = runRequested && isMoving && !slowRequested
                        && (!playerStamina.IsExhausted || outbreakActive) && playerStamina.CurrentStamina > 0f;
            }
            else
            {
                canRun = runRequested && isMoving;
            }

            _playerState?.PublishStamina();

            bool isGrounded = EnsureCharacterControllerGrounded();

            bool jumpPressedThisTick = (bool)inputData.Jump && !(bool)_jumpInputHeld;
            _jumpInputHeld = inputData.Jump;

            if (jumpPressedThisTick && isGrounded && !isStunned && !isIncapacitated && !outbreakWindup && !feverLocked && !sabotaging)
            {
                _jumpAnimationLockTimer = TickTimer.CreateFromSeconds(Runner, 1.45f);
                moveInput = Vector2.zero;
                isMoving = false;
                canRun = false;
                RPC_PlayJumpAnimation();
            }

            ApplyGravity(Runner.DeltaTime);

            float effectiveMoveSpeed = _playerStats != null ? _playerStats.MoveSpeed : moveSpeed;
            float effectiveRunSpeed = effectiveMoveSpeed * (runSpeed / moveSpeed);

            float baseMoveSpeed = slowRequested ? slowSpeed : canRun ? effectiveRunSpeed : effectiveMoveSpeed;
            if (_playerStats != null)
                baseMoveSpeed = _playerStats.GetInfectedMovementSpeed(canRun, slowRequested);
            if (_playerState != null)
            {
                float slow = outbreak != null
                    ? outbreak.ResistSlow(_playerState.TemporaryMoveSpeedMultiplier)
                    : _playerState.TemporaryMoveSpeedMultiplier;
                baseMoveSpeed *= slow;
            }
            if (isIncapacitated) baseMoveSpeed = slowSpeed * 0.5f;
            if (outbreak != null && outbreak.FeverRecoverSlow)
                baseMoveSpeed *= 0.45f;

            // Áp dụng SpeedMultiplier từ kỹ năng Howl
            baseMoveSpeed *= SpeedMultiplier;

            DecayKnockbackVelocity(Runner.DeltaTime, isStunned);

            Vector3 horizontalMove = Vector3.zero;
            Quaternion cameraFacing = Quaternion.Euler(0f, inputData.Yaw, 0f);
            Quaternion bodyFacing = cameraFacing;
            if (sabotaging && _sabotage.Target != null)
            {
                // Thân quay vào hộp, không theo camera
                Vector3 toBox = _sabotage.Target.position - transform.position;
                toBox.y = 0f;
                if (toBox.sqrMagnitude > 0.0001f)
                    bodyFacing = Quaternion.LookRotation(toBox);
            }
            if (!isStunned && !isIncapacitated)
            {
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    bodyFacing,
                    rotationSpeed * Runner.DeltaTime);
            }

            if (isMoving)
            {
                if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();
                horizontalMove = cameraFacing * new Vector3(moveInput.x, 0f, moveInput.y) * baseMoveSpeed;
            }

            Vector3 finalVelocity = horizontalMove + Vector3.up * verticalVelocity + _knockbackVelocity;
            Vector3 lunge = outbreak != null ? outbreak.ConsumeFeverLunge(Runner.DeltaTime) : Vector3.zero;

            if (characterController != null && characterController.enabled)
                characterController.Move(finalVelocity * Runner.DeltaTime + lunge);
            else
                transform.position += finalVelocity * Runner.DeltaTime + lunge;

            _playerState?.ReportGroundContact(characterController != null && characterController.isGrounded && verticalVelocity <= 0f);
            // Xử lý Animation
            float targetAnimSpeed;
            if (isStunned || isIncapacitated) targetAnimSpeed = 0f;
            else if (!isMoving) targetAnimSpeed = 0f;
            else if (canRun) targetAnimSpeed = 1f;
            else if (slowRequested) targetAnimSpeed = 0.25f;
            else targetAnimSpeed = 0.5f;

            AnimSpeed = targetAnimSpeed;
            
            if (_animator != null)
            {
                if (!isGrounded && verticalVelocity < -2f)
                    _animator.SetBool(AnimFallHash, true);
                else
                    _animator.SetBool(AnimFallHash, false);
                    
                _animator.SetBool(AnimStunHash, isStunned);
            }
        }

        public override void Render()
        {
            if (_animator != null)
            {
                float animationSpeed = _abilities != null
                    ? _abilities.TrailAnimationSpeed(AnimSpeed)
                    : AnimSpeed;
                _animator.SetFloat(AnimSpeedHash, animationSpeed, 0.1f, Time.deltaTime);
                _animator.SetBool(AnimStunHash, IsStunned);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayStunVFX(float duration)
        {
            StunVFX.Show(this, duration);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayJumpAnimation()
        {
            if (_animator == null)
                return;

            _animator.ResetTrigger(AnimJumpHash);
            _animator.SetTrigger(AnimJumpHash);
        }

        private void OnGUI()
        {
            if (Object == null || !Object.IsValid || !HasInputAuthority) return;
            if (_playerState != null && _playerState.IsNetworkReady && !_playerState.IsInfected) return;

            DrawNPCDetentionPanel("RESTRAINED & DETAINED");
        }

        public void ApplyKnockback(Vector3 force, float stunDuration = 0.5f)
        {
            if (Object == null || !Object.IsValid) return;
            if (!HasStateAuthority)
            {
                RPC_ApplyKnockback(force, stunDuration);
                return;
            }
            if (force.sqrMagnitude < 0.0001f) return;
            if (!_knockbackImmunityTimer.ExpiredOrNotRunning(Runner)) return;

            _knockbackVelocity = new Vector3(force.x, 0f, force.z);
            if (force.y > 0f) verticalVelocity = force.y;

            _stunTimeRemaining = Mathf.Clamp(stunDuration, 0.05f, 1.5f);
            _knockbackImmunityTimer = TickTimer.CreateFromSeconds(Runner, knockbackImmunityDuration);
        }
        
        /// <summary>
        /// Áp dụng hiệu ứng stun từ NPC_Attack_Cube + HUD "BỊ CHOÁNG".
        /// </summary>
        public void ApplyNPCStun(float duration)
        {
            if (Object == null || !Object.IsValid) return;
            if (!HasStateAuthority)
            {
                RPC_ApplyNPCStun(duration);
                return;
            }

            float clamped = Mathf.Clamp(duration, 0.1f, 60f);
            _stunTimeRemaining = Mathf.Max(_stunTimeRemaining, clamped);
            _npcStunPanelTimeRemaining = Mathf.Max(_npcStunPanelTimeRemaining, clamped);
            RPC_PlayStunVFX(clamped);
        }

        /// <summary>
        /// Áp dụng hiệu ứng detention (trói) từ NPC_Attack_Cube + HUD "BỊ TRÓI VÀ NHỐT".
        /// </summary>
        public void ApplyNPCDetention(float duration)
        {
            if (Object == null || !Object.IsValid) return;
            if (!HasStateAuthority)
            {
                RPC_ApplyNPCDetention(duration);
                return;
            }

            float clamped = Mathf.Clamp(duration, 0.1f, 60f);
            _stunTimeRemaining = Mathf.Max(_stunTimeRemaining, clamped);
            _npcDetentionPanelTimeRemaining = Mathf.Max(_npcDetentionPanelTimeRemaining, clamped);
        }

        /// <summary>
        /// Gọi từ NPCCubeAttack (host/server) — áp dụng detention + teleport về điểm giam
        /// trong một RPC duy nhất, đảm bảo cả hai hành động xảy ra đồng thời trên StateAuthority.
        /// </summary>
        public void ApplyNPCDetentionAndTeleport(float duration, Vector3 position)
        {
            if (Object == null || !Object.IsValid) return;
            if (!HasStateAuthority)
            {
                RPC_ApplyNPCDetentionAndTeleport(duration, position);
                return;
            }

            // Áp dụng detention
            float clamped = Mathf.Clamp(duration, 0.1f, 60f);
            _stunTimeRemaining = Mathf.Max(_stunTimeRemaining, clamped);
            _npcDetentionPanelTimeRemaining = Mathf.Max(_npcDetentionPanelTimeRemaining, clamped);

            // Teleport ngay về điểm giam
            TeleportCharacter(position);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ApplyKnockback(Vector3 force, float stunDuration)
        {
            ApplyKnockback(force, stunDuration);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ApplyNPCStun(float duration)
        {
            ApplyNPCStun(duration);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ApplyNPCDetention(float duration)
        {
            ApplyNPCDetention(duration);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ApplyNPCDetentionAndTeleport(float duration, Vector3 position)
        {
            ApplyNPCDetentionAndTeleport(duration, position);
        }

        public void TeleportByNPC(Vector3 position)
        {
            if (!HasStateAuthority)
            {
                if (Object != null && Object.IsValid)
                    RPC_TeleportByNPC(position);
                return;
            }

            TeleportCharacter(position);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_TeleportByNPC(Vector3 position)
        {
            TeleportByNPC(position);
        }
    }
}
