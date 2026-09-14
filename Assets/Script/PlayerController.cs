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
    
    // Knockback & Stun
    [Networked] private Vector3 _knockbackVelocity  { get; set; }
    /// <summary>Thời gian stun còn lại (giây). Đếm ngược từng tick, 0 = tự do di chuyển.</summary>
    [Networked] private float _stunTimeRemaining { get; set; }
    /// <summary>Miễn nhiễm knockback mới trong ít lâu sau khi vừa bị đẩy — tránh 2 người đẩy ping-pong vô hạn.</summary>
    [Networked] private TickTimer _knockbackImmunityTimer { get; set; }
    [SerializeField, Min(0f)] private float knockbackImmunityDuration = 0.25f;

    /// <summary>Đang bị choáng do knockback (đọc được từ script khác, vd huỷ Rescue khi rescuer bị đánh).</summary>
    public bool IsStunned => _stunTimeRemaining > 0f;
    
    private OUTBREAK.Game.PlayerState _playerState;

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

    // ── Debug: hiển thị Role hiện tại lên góc màn hình khi test nhiều client ──
    [Header("Debug")]
    [Tooltip("Hiện chữ ROLE ở góc trái trên màn hình local (chỉ hiện với người chơi của chính client này). Tắt khi build thật.")]
    [SerializeField] private bool showDebugRoleLabel = true;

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
    private PlayerStatusHUD[] boundStatusHUDs;
    private OUTBREAK.Game.PlayerStats _playerStats;
    private Outbreak.Inventory.InventoryManager _inventoryManager;
    private Outbreak.UI.InventoryUIManager _boundInventoryUI;

    public Outbreak.Inventory.InventoryManager Inventory => _inventoryManager;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerStamina = GetComponent<PlayerStamina>();
        _playerState = GetComponent<OUTBREAK.Game.PlayerState>();
        _playerStats = GetComponent<OUTBREAK.Game.PlayerStats>();
        _inventoryManager = GetComponent<Outbreak.Inventory.InventoryManager>();
    }

    public override void Spawned()
    {
        _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
        BindLocalStaminaHUD();
        BindLocalStatusHUD();
        BindLocalInventoryUI();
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

        if (HasInputAuthority
            && _playerState != null
            && NeedsStatusHUDRebind())
        {
            BindLocalStatusHUD();
        }

        // Rebind khi scene thay đổi (map mới) và UI bị destroy rồi tạo lại
        if (HasInputAuthority && _inventoryManager != null && _boundInventoryUI == null)
        {
            BindLocalInventoryUI();
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!GetInput(out NetworkInputData inputData))
            return;

        // Nếu đang bị choáng (Knockback), không nhận input di chuyển
        // Dùng float đếm ngược thay TickTimer để tránh re-simulation bugs
        bool isStunned = _stunTimeRemaining > 0f;
        
        bool isIncapacitated = false;
        bool crawlBlockedByTier = false;
        bool sprintBlockedByTier = false;
        bool jumpBlockedByTier = false;
        float staminaDrainMult = 1f;
        float staminaRegenMult = 1f;

        if (_playerState != null)
        {
            isIncapacitated = _playerState.IsIncapacitated;
            // Tra theo TẦNG bệnh hiện tại (Status Tier), không còn tra flat theo loại bệnh
            crawlBlockedByTier = _playerState.CurrentTierBlocksCrawlWhenIncapacitated;
            sprintBlockedByTier = _playerState.CurrentTierBlocksSprint;
            jumpBlockedByTier = _playerState.CurrentTierBlocksJump;

            // % tổn thương TỔNG (bất kể đang mắc bệnh gì) → vẫn cho Sprint, nhưng hao/hồi thể lực
            // nặng dần theo ngưỡng (50%/75%) — thay cho việc chặn cứng Sprint theo từng bệnh.
            _playerState.GetStaminaMultipliers(out staminaDrainMult, out staminaRegenMult);
        }

        // Khi gục ngã: tùy tầng bệnh mà có bò được hay không
        bool crawlBlocked = isIncapacitated && crawlBlockedByTier;
        Vector2 moveInput = isStunned || crawlBlocked ? Vector2.zero : inputData.Move;
        bool isMoving = moveInput.sqrMagnitude > 0.001f;
        bool slowRequested = (bool)inputData.SlowWalk;
        // Sprint bị chặn nếu tầng bệnh hiện tại không cho chạy
        bool sprintAllowed = !sprintBlockedByTier;
        bool runRequested = (bool)inputData.Sprint && !slowRequested && sprintAllowed;

        bool canRun = false;
        if (playerStamina != null)
        {
            if (Runner.IsForward)
            {
                canRun = playerStamina.UpdateStamina(runRequested, slowRequested, isMoving, Runner.DeltaTime,
                    staminaDrainMult, staminaRegenMult);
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
            verticalVelocity = -2f;
        }

        // Đếm ngược stun mỗi tick (chỉ trên server)
        if (_stunTimeRemaining > 0f)
            _stunTimeRemaining = Mathf.Max(0f, _stunTimeRemaining - Runner.DeltaTime);

        bool isStunned_physics = _stunTimeRemaining > 0f;

        if (inputData.Jump && isGrounded && !IsSeated && !isStunned && !isIncapacitated
            && !jumpBlockedByTier)
        {
            verticalVelocity = jumpForce;
        }

        verticalVelocity += gravity * Runner.DeltaTime;

        float effectiveMoveSpeed = _playerStats != null ? _playerStats.MoveSpeed : moveSpeed;
        float effectiveRunSpeed  = effectiveMoveSpeed * (runSpeed / moveSpeed);

        float baseMoveSpeed = slowRequested ? slowSpeed : canRun ? effectiveRunSpeed : effectiveMoveSpeed;

        // Gục ngã → bò chậm (DiseaseEffects quyết định bò hay đứng yên)
        if (isIncapacitated)
        {
            baseMoveSpeed = slowSpeed * 0.5f;
        }
        // Lưu ý: hệ số tốc độ theo tầng bệnh (StatusTier.speedMultiplier) đã được PlayerState.Combat
        // áp vào PlayerStats qua StatModifier ("Disease_SpeedMult") nên không cần nhân thêm ở đây nữa.

        // Decay knockback: chậm khi đang stun, nhanh khi hết stun
        float decayRate = isStunned_physics ? 3f : 20f;
        _knockbackVelocity = Vector3.Lerp(_knockbackVelocity, Vector3.zero, Runner.DeltaTime * decayRate);
        if (_knockbackVelocity.magnitude < 0.05f)
            _knockbackVelocity = Vector3.zero;

        float currentMoveSpeed = baseMoveSpeed;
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
        Vector3 finalVelocity = horizontalMove + Vector3.up * verticalVelocity + _knockbackVelocity;

        if (characterController != null && characterController.enabled)
        {
            characterController.Move(finalVelocity * Runner.DeltaTime);
        }
        else
        {
            transform.position += finalVelocity * Runner.DeltaTime;
        }

        // ── Inventory: chọn ô toolbar ──────────────────────────────────────
        if (_inventoryManager != null && inputData.SelectedToolbarSlot >= 0)
        {
            _inventoryManager.SelectedSlotIndex = inputData.SelectedToolbarSlot;
        }

        // ── Inventory: Drop (G) ──────────────────────────────────────────
        if (_inventoryManager != null && inputData.DropItem)
        {
            Camera cam = Camera.main;
            Vector3 origin  = cam != null ? cam.transform.position : transform.position + Vector3.up * 1.5f;
            Vector3 forward = cam != null ? cam.transform.forward  : transform.forward;
            _inventoryManager.DropSelectedItem(origin, forward, isThrow: false);
        }

        // ── Inventory: Throw (Chuột phải) ─────────────────────────────────
        if (_inventoryManager != null && inputData.ThrowItem)
        {
            Camera cam = Camera.main;
            Vector3 origin  = cam != null ? cam.transform.position : transform.position + Vector3.up * 1.5f;
            Vector3 forward = cam != null ? cam.transform.forward  : transform.forward;
            _inventoryManager.DropSelectedItem(origin, forward, isThrow: true);
        }
    }

    public void ApplyKnockback(Vector3 force, float stunDuration = 0.5f)
    {
        if (!HasStateAuthority) return;

        // Đang trong thời gian miễn nhiễm (vừa bị đẩy gần đây) → bỏ qua đòn đẩy mới,
        // tránh trường hợp 2 người đẩy qua lại liên tục (stun-lock ping-pong).
        if (!_knockbackImmunityTimer.ExpiredOrNotRunning(Runner))
            return;

        // Tách Y khỏi horizontal để không override gravity
        _knockbackVelocity = new Vector3(force.x, 0f, force.z);
        if (force.y > 0f)
            verticalVelocity = force.y;

        // Clamp stun tối đa 1.5s — tránh bị khóa input quá lâu
        _stunTimeRemaining = Mathf.Clamp(stunDuration, 0.05f, 1.5f);
        _knockbackImmunityTimer = TickTimer.CreateFromSeconds(Runner, knockbackImmunityDuration);

        Debug.Log($"[PlayerController] Knockback applied: force={force.magnitude:F1} stun={_stunTimeRemaining:F2}s");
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

    private void BindLocalStatusHUD()
    {
        if (!HasInputAuthority || _playerState == null)
            return;

        PlayerStatusHUD[] statusHUDs = UnityEngine.Object.FindObjectsByType<PlayerStatusHUD>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        if (statusHUDs == null || statusHUDs.Length == 0)
            return;

        foreach (PlayerStatusHUD statusHUD in statusHUDs)
        {
            if (statusHUD != null)
                statusHUD.Bind(_playerState);
        }

        boundStatusHUDs = statusHUDs;
    }

    private bool NeedsStatusHUDRebind()
    {
        if (boundStatusHUDs == null || boundStatusHUDs.Length == 0)
            return true;

        foreach (PlayerStatusHUD statusHUD in boundStatusHUDs)
        {
            if (statusHUD == null || statusHUD.Source != _playerState)
                return true;
        }

        return false;
    }

    // ─────────────────────────────────────────────────────────────────────
    // Debug: hiển thị Role hiện tại của người chơi local — hữu ích khi test
    // nhiều client (nhiều màn hình) để biết ngay ai là DCA/Survivor/Infected
    // mà không cần đoán qua hành vi (ai cứu được, ai không).
    // ─────────────────────────────────────────────────────────────────────
    private void OnGUI()
    {
        if (!showDebugRoleLabel) return;

        // Chỉ vẽ trên client thực sự điều khiển player này (không vẽ cho player khác trên màn hình mình)
        if (Object != null && Object.IsValid && !HasInputAuthority) return;

        if (_playerState == null) return;

        // Ẩn ở Lobby: chưa có HUD Stamina để bám vào → label rơi về fallback góc trái-trên,
        // đè lên UI Lobby (VD: nút "Thoát Phòng"). Role cũng chưa có ý nghĩa gì ở Lobby.
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.Contains("Lobby"))
            return;

        OUTBREAK.Core.PlayerRole role = _playerState.CurrentRole;

        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        style.normal.textColor = GetDebugRoleColor(role);

        string label = $"ROLE: {role}" + (_playerState.IsIncapacitated ? "  (GỤC NGÃ)" : "");
        GUI.Box(GetRoleLabelRect(), label, style);
    }

    /// <summary>
    /// Tính vị trí label ROLE ngay DƯỚI HUD Thể Lực (Stamina) để dễ nhìn khi test — bám theo
    /// đúng vị trí thật của HUD Stamina trong Canvas (không hardcode toạ độ), nên vẫn đúng chỗ
    /// dù designer có dịch chuyển HUD Stamina đi đâu. Fallback về góc trái-trên nếu chưa bind
    /// được HUD Stamina (VD: test offline, chưa Spawned qua Fusion).
    /// </summary>
    private Rect GetRoleLabelRect()
    {
        const float width = 240f;
        const float height = 32f;
        const float margin = 8f;

        RectTransform staminaRect = boundStaminaHUD != null ? boundStaminaHUD.transform as RectTransform : null;
        if (staminaRect != null)
        {
            Vector3[] corners = new Vector3[4]; // 0=bottom-left, 1=top-left, 2=top-right, 3=bottom-right (world space, Y-up)
            staminaRect.GetWorldCorners(corners);

            float left = corners[0].x;
            float bottomWorldY = corners[0].y;
            // Canvas Screen Space - Overlay: world space (Y-up, gốc dưới-trái) ánh xạ 1:1 với pixel màn hình.
            // OnGUI dùng hệ toạ độ Y-down (gốc trên-trái) → phải đảo Y rồi cộng margin để nằm NGAY DƯỚI thanh Stamina.
            float top = Screen.height - bottomWorldY + margin;

            return new Rect(left, top, width, height);
        }

        return new Rect(15, 15, width, height);
    }

    private Color GetDebugRoleColor(OUTBREAK.Core.PlayerRole role)
    {
        switch (role)
        {
            case OUTBREAK.Core.PlayerRole.DCA:      return Color.cyan;
            case OUTBREAK.Core.PlayerRole.Infected: return new Color(1f, 0.35f, 0.35f);
            case OUTBREAK.Core.PlayerRole.Survivor: return Color.green;
            default:                                return Color.white;
        }
    }

    private void BindLocalInventoryUI()
    {
        if (!HasInputAuthority || _inventoryManager == null)
            return;

        Outbreak.UI.InventoryUIManager inventoryUI =
            UnityEngine.Object.FindFirstObjectByType<Outbreak.UI.InventoryUIManager>();
        if (inventoryUI == null)
            return;

        inventoryUI.BindInventory(_inventoryManager);
        _boundInventoryUI = inventoryUI;

        Debug.Log("[PlayerController] InventoryUIManager bound to local player's InventoryManager.");
    }
}
