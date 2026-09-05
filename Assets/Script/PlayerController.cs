using Fusion;
using UnityEngine;

public class PlayerController : NetworkBehaviour
{
    [Header("Movement Settings")]
    [SerializeField, Min(0f)] private float slowSpeed = 2f;
    [SerializeField, Min(0f)] private float moveSpeed = 8f;
    [SerializeField, Min(0f)] private float runSpeed = 12f;
    [SerializeField] private float rotationSpeed = 15f;
    [SerializeField] private float jumpForce = 6f;
    [SerializeField] private float gravity = -18f;

    [Networked] private float verticalVelocity { get; set; }

    // ── In-Match Skill Points (Educational Quiz reward) ───────────────────
    /// <summary>
    /// Điểm Kỹ Năng tích lũy TRONG TRẬN bằng cách hoàn thành Educational Quiz (>= 8/10).
    /// Được đồng bộ qua mạng tới tất cả client.
    /// Dùng làm điều kiện tại Bàn Chế Tạo (Crafting Table) trong trận.
    /// </summary>
    [Networked]
    public int SkillPoints { get; private set; }

    /// <summary>Event kích hoạt trên client cục bộ khi SkillPoints thay đổi (dùng cập nhật HUD).</summary>
    public System.Action<int> OnSkillPointsUpdated;

    // ── Classroom Event ───────────────────────────────────────────────────
    [Networked] public NetworkBool IsSeated { get; set; }
    [Networked] public NetworkBool IsSeatLocked { get; set; }
    public Outbreak.Game.Classroom.ClassroomDeskInteractable CurrentDesk { get; set; }


    private ChangeDetector _changeDetector;

    // ─────────────────────────────────────────────────────────────────────
    /// [InputAuthority → StateAuthority] Cộng Skill Point cho nhân vật.
    /// Gọi từ QuizUIController sau khi server xác nhận Passed = true.

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_AddSkillPoint(int amount = 1)
    {
        SkillPoints += amount;
        Debug.Log($"[PlayerController] SkillPoints += {amount} → {SkillPoints}");
    }

    /// <summary>
    /// Kiểm tra và tiêu hao Skill Point tại Crafting Table.
    /// Chỉ thực thi trên Host (HasStateAuthority).
    /// </summary>
    /// <returns>true nếu đủ điểm và đã trừ thành công.</returns>
    public bool TryConsumeSkillPoint(int amount = 1)
    {
        if (!HasStateAuthority) return false;
        if (SkillPoints < amount) return false;
        SkillPoints -= amount;
        Debug.Log($"[PlayerController] SkillPoints consumed {amount} → {SkillPoints}");
        return true;
    }

    // ─────────────────────────────────────────────────────────────────────

    private CharacterController characterController;
    private PlayerStamina playerStamina;
    private StaminaHUD boundStaminaHUD;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerStamina = GetComponent<PlayerStamina>();
    }

    public override void Spawned()
    {
        _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
        BindLocalStaminaHUD();
    }

    public override void Render()
    {
        // Check for networked skill points changes
        foreach (var change in _changeDetector.DetectChanges(this))
        {
            switch (change)
            {
                case nameof(SkillPoints):
                    OnSkillPointsUpdated?.Invoke(SkillPoints);
                    break;
            }
        }

        // Gameplay maps replace the lobby/game scene. Rebind when the previous
        // HUD was destroyed and a new map HUD becomes available.
        if (HasInputAuthority
            && playerStamina != null
            && (boundStaminaHUD == null || boundStaminaHUD.Source != playerStamina))
        {
            BindLocalStaminaHUD();
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!GetInput(out NetworkInputData inputData))
            return;


        Vector2 moveInput = inputData.Move;
        bool isMoving = moveInput.sqrMagnitude > 0.001f;
        bool slowRequested = (bool)inputData.SlowWalk;
        bool runRequested = (bool)inputData.Sprint && !slowRequested;

        bool canRun = false;
        if (playerStamina != null)
        {
            if (Runner.IsForward)
            {
                canRun = playerStamina.UpdateStamina(runRequested, slowRequested, isMoving, Runner.DeltaTime);
            }
            else
            {
                bool wantsRun = runRequested && isMoving && !slowRequested;
                canRun = wantsRun && !playerStamina.IsExhausted && playerStamina.CurrentStamina > 0f;
            }
        }
        else
        {
            canRun = runRequested && isMoving;
        }

        if (!Runner.IsServer)
            return;

        bool isGrounded = characterController != null ? characterController.isGrounded : transform.position.y <= 0.05f;

        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f; // Slight downward pressure to keep character grounded on uneven surfaces
        }

        // Jump logic
        if (inputData.Jump && isGrounded && !IsSeated)
        {
            verticalVelocity = jumpForce;
        }

        // Apply Gravity over time
        verticalVelocity += gravity * Runner.DeltaTime;

        // Horizontal Movement relative to camera Yaw
        float currentMoveSpeed = slowRequested
            ? slowSpeed
            : canRun ? runSpeed : moveSpeed;
        Vector3 horizontalMove = Vector3.zero;

        if (isMoving)
        {
            if (moveInput.sqrMagnitude > 1f)
                moveInput.Normalize();

            // Calculate movement vector relative to Camera horizontal angle (Yaw)
            Quaternion cameraRotation = Quaternion.Euler(0f, inputData.Yaw, 0f);
            horizontalMove = cameraRotation * new Vector3(moveInput.x, 0f, moveInput.y) * currentMoveSpeed;

            // Smoothly rotate the character model to face the movement direction
            Vector3 lookDirection = new Vector3(horizontalMove.x, 0f, horizontalMove.z);
            if (lookDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Runner.DeltaTime);
            }
        }

        // Combined velocity
        Vector3 finalVelocity = horizontalMove + Vector3.up * verticalVelocity;

        if (characterController != null && characterController.enabled)
        {
            characterController.Move(finalVelocity * Runner.DeltaTime);
        }
        else
        {
            transform.position += finalVelocity * Runner.DeltaTime;
        }
    }

    private void BindLocalStaminaHUD()
    {
        if (!HasInputAuthority || playerStamina == null)
            return;

        StaminaHUD staminaHUD = UnityEngine.Object.FindFirstObjectByType<StaminaHUD>();
        if (staminaHUD == null)
            return;

        staminaHUD.Bind(playerStamina);
        boundStaminaHUD = staminaHUD;
    }
}

