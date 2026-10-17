using Fusion;
using UnityEngine;
using OUTBREAK.Game; // Namespace cho PlayerState, PlayerStats

namespace Outbreak.Infected
{
    public class InfectedController : NetworkBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField, Min(0f)] private float slowSpeed = 2f;
        [SerializeField, Min(0f)] private float moveSpeed = 9f;
        [SerializeField, Min(0f)] private float runSpeed = 14f;
        [SerializeField] private float rotationSpeed = 15f;
#pragma warning disable CS0414
        [SerializeField] private float jumpForce = 6f;
#pragma warning restore CS0414
        [SerializeField] private float gravity = -18f;

        [Networked] private float verticalVelocity { get; set; }
        [Networked] private Vector3 _knockbackVelocity { get; set; }
        [Networked] private float _stunTimeRemaining { get; set; }
        [Networked] private float _npcDetentionTimeRemaining { get; set; }
        // Đồng bộ HUD "BỊ CHOÁNG" — tách khỏi _stunTimeRemaining (knockback cũng dùng stun ngắn).
        [Networked] private float _npcStunPanelTimeRemaining { get; set; }
        [Networked] private TickTimer _knockbackImmunityTimer { get; set; }
        [Networked] private NetworkBool _jumpInputHeld { get; set; }
        [Networked] private TickTimer _jumpAnimationLockTimer { get; set; }
        [SerializeField, Min(0f)] private float knockbackImmunityDuration = 0.25f;

        public bool IsStunned => _stunTimeRemaining > 0f || _npcDetentionTimeRemaining > 0f;
        public float NPCStunPanelTimeRemaining => _npcStunPanelTimeRemaining;
        public float NPCDetentionPanelTimeRemaining => _npcDetentionTimeRemaining;
        public bool IsSlowWalking => playerStamina != null && playerStamina.State == MovementState.SlowWalking;
        // Components
        private CharacterController characterController;
        private PlayerStamina playerStamina;
        private PlayerState playerState;
        private PlayerStats playerStats;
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

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            playerStamina = GetComponent<PlayerStamina>();
            playerState = GetComponent<PlayerState>();
            playerStats = GetComponent<PlayerStats>();
            _abilities = GetComponent<InfectedAbilityController>();
            _sabotage = GetComponent<InfectedSabotage>();
            _animator = InfectedAnimatorResolver.Find(gameObject);
        }

        public override void Spawned()
        {
            if (characterController != null)
                characterController.enabled = HasStateAuthority;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            if (_stunTimeRemaining > 0f)
                _stunTimeRemaining = Mathf.Max(0f, _stunTimeRemaining - Runner.DeltaTime);
            if (_npcStunPanelTimeRemaining > 0f)
                _npcStunPanelTimeRemaining = Mathf.Max(0f, _npcStunPanelTimeRemaining - Runner.DeltaTime);
            if (_npcDetentionTimeRemaining > 0f)
                _npcDetentionTimeRemaining = Mathf.Max(0f, _npcDetentionTimeRemaining - Runner.DeltaTime);

            if (!GetInput(out NetworkInputData inputData)) return;

            // Phải gồm cả NPC detention — ApplyNPCDetention chỉ ghi _npcDetentionTimeRemaining
            bool isStunned = IsStunned;
            bool isIncapacitated = false;
            float staminaDrainMult = 1f;
            float staminaRegenMult = 1f;

            if (playerState != null && playerState.IsNetworkReady)
            {
                isIncapacitated = playerState.IsIncapacitated;
                playerState.GetStaminaMultipliers(out staminaDrainMult, out staminaRegenMult);
            }

            InfectedAbilityController outbreak = GetComponent<InfectedAbilityController>();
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
                && (playerState == null || !playerState.IsNetworkReady || !playerState.CurrentTierBlocksSprint);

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

            playerState?.PublishStamina();

            if (characterController != null && !characterController.enabled)
                characterController.enabled = true;

            bool isGrounded = characterController != null ? characterController.isGrounded : transform.position.y <= 0.05f;

            if (isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;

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

            verticalVelocity += gravity * Runner.DeltaTime;

            float effectiveMoveSpeed = playerStats != null ? playerStats.MoveSpeed : moveSpeed;
            float effectiveRunSpeed = effectiveMoveSpeed * (runSpeed / moveSpeed);

            float baseMoveSpeed = slowRequested ? slowSpeed : canRun ? effectiveRunSpeed : effectiveMoveSpeed;
            if (playerStats != null)
                baseMoveSpeed = playerStats.GetInfectedMovementSpeed(canRun, slowRequested);
            if (playerState != null)
            {
                float slow = outbreak != null
                    ? outbreak.ResistSlow(playerState.TemporaryMoveSpeedMultiplier)
                    : playerState.TemporaryMoveSpeedMultiplier;
                baseMoveSpeed *= slow;
            }
            if (isIncapacitated) baseMoveSpeed = slowSpeed * 0.5f;
            if (outbreak != null && outbreak.FeverRecoverSlow)
                baseMoveSpeed *= 0.45f;

            // Áp dụng SpeedMultiplier từ kỹ năng Howl
            baseMoveSpeed *= SpeedMultiplier;

            float decayRate = isStunned ? 3f : 20f;
            _knockbackVelocity = Vector3.Lerp(_knockbackVelocity, Vector3.zero, Runner.DeltaTime * decayRate);
            if (_knockbackVelocity.magnitude < 0.05f) _knockbackVelocity = Vector3.zero;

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

            playerState?.ReportGroundContact(characterController != null && characterController.isGrounded && verticalVelocity <= 0f);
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
            }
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
            if (playerState != null && playerState.IsNetworkReady && !playerState.IsInfected) return;

            DrawNPCStunPanel();
            DrawNPCDetentionPanel();
        }

        private void DrawNPCStunPanel()
        {
            if (NPCStunPanelTimeRemaining <= 0f || NPCDetentionPanelTimeRemaining > 0f) return;

            const float width = 300f;
            const float height = 98f;
            Rect panel = new Rect((Screen.width - width) * 0.5f, 76f, width, height);
            GUIStyle boxStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 26,
                fontStyle = FontStyle.Bold
            };
            boxStyle.normal.textColor = new Color(1f, 0.88f, 0.12f);
            boxStyle.normal.background = Texture2D.whiteTexture;

            Color previousColor = GUI.color;
            GUI.color = new Color(0.12f, 0.08f, 0.01f, 0.92f);
            GUI.Box(panel, GUIContent.none, boxStyle);
            GUI.color = previousColor;

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 25,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.86f, 0.1f) }
            };
            GUI.Label(new Rect(panel.x, panel.y + 10f, panel.width, 34f), "BỊ CHOÁNG", titleStyle);

            GUIStyle timerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                normal = { textColor = Color.white }
            };
            GUI.Label(new Rect(panel.x, panel.y + 49f, panel.width, 30f),
                $"Tỉnh lại sau: {Mathf.CeilToInt(NPCStunPanelTimeRemaining)} giây", timerStyle);
        }

        private void DrawNPCDetentionPanel()
        {
            if (NPCDetentionPanelTimeRemaining <= 0f) return;

            const float width = 380f;
            const float height = 98f;
            Rect panel = new Rect((Screen.width - width) * 0.5f, 76f, width, height);

            Color previousColor = GUI.color;
            GUI.color = new Color(0.28f, 0.04f, 0.04f, 0.94f);
            GUI.Box(panel, GUIContent.none);
            GUI.color = previousColor;

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 23,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.4f, 0.25f) }
            };
            GUI.Label(new Rect(panel.x, panel.y + 10f, panel.width, 34f), "BỊ TRÓI VÀ NHỐT", titleStyle);

            GUIStyle timerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                normal = { textColor = Color.white }
            };
            GUI.Label(new Rect(panel.x, panel.y + 49f, panel.width, 30f),
                $"Được thả sau: {Mathf.CeilToInt(NPCDetentionPanelTimeRemaining)} giây", timerStyle);
        }

        public void ApplyKnockback(Vector3 force, float stunDuration = 0.5f)
        {
            if (!HasStateAuthority) return;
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
            _npcDetentionTimeRemaining = Mathf.Max(_npcDetentionTimeRemaining, clamped);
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
            _npcDetentionTimeRemaining = Mathf.Max(_npcDetentionTimeRemaining, clamped);

            // Teleport ngay về điểm giam
            if (characterController != null) characterController.enabled = false;
            transform.position = position;
            verticalVelocity = 0f;
            if (characterController != null) characterController.enabled = true;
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

            if (characterController != null) characterController.enabled = false;
            transform.position = position;
            verticalVelocity = 0f;
            if (characterController != null) characterController.enabled = true;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_TeleportByNPC(Vector3 position)
        {
            TeleportByNPC(position);
        }
    }
}
