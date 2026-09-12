using Fusion;
using UnityEngine;
using Outbreak.Inventory;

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
    private PlayerStatusHUD boundStatusHUD;
    private OUTBREAK.Game.PlayerStats _playerStats;
    private Outbreak.Inventory.InventoryManager _inventoryManager;
    private Outbreak.UI.InventoryUIManager _boundInventoryUI;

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

        // Tự động sinh 3 đồng đội Test Dummy để test tính năng Item tác động đồng đội
        if (HasStateAuthority && FindAnyObjectByType<Outbreak.Test.TestTeammateSpawner>() == null)
        {
            var spawnerObj = new GameObject("TestTeammateSpawner");
            spawnerObj.AddComponent<Outbreak.Test.TestTeammateSpawner>();
        }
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
            && (boundStatusHUD == null || boundStatusHUD.Source != _playerState))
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
        OUTBREAK.Game.DiseaseType currentDisease = OUTBREAK.Game.DiseaseType.None;
        
        if (_playerState != null)
        {
            isIncapacitated = _playerState.IsIncapacitated;
            currentDisease = _playerState.CurrentDisease;
        }

        // Khi gục ngã: tùy bệnh mà có bò được hay không (DiseaseEffects)
        bool crawlBlocked = isIncapacitated && OUTBREAK.Game.DiseaseEffects.BlocksCrawlWhenIncapacitated(currentDisease);
        Vector2 moveInput = isStunned || crawlBlocked ? Vector2.zero : inputData.Move;
        bool isMoving = moveInput.sqrMagnitude > 0.001f;
        bool slowRequested = (bool)inputData.SlowWalk;
        // Sprint bị chặn nếu bệnh không cho chạy
        bool sprintAllowed = !OUTBREAK.Game.DiseaseEffects.BlocksSprint(currentDisease);
        bool runRequested = (bool)inputData.Sprint && !slowRequested && sprintAllowed;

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
            verticalVelocity = -2f;
        }

        // Đếm ngược stun mỗi tick (chỉ trên server)
        if (_stunTimeRemaining > 0f)
            _stunTimeRemaining = Mathf.Max(0f, _stunTimeRemaining - Runner.DeltaTime);

        bool isStunned_physics = _stunTimeRemaining > 0f;

        if (inputData.Jump && isGrounded && !IsSeated && !isStunned && !isIncapacitated
            && !OUTBREAK.Game.DiseaseEffects.BlocksJump(currentDisease))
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
        // Lưu ý: DiseaseEffects.GetSpeedMultiplier đã được áp vào PlayerStats qua StatModifier
        // nên không cần nhân thêm ở đây nữa.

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
            Vector3 aimForward = Quaternion.Euler(0f, inputData.Yaw, 0f) * Vector3.forward;
            transform.rotation = Quaternion.Euler(0f, inputData.Yaw, 0f);
            Vector3 origin  = transform.position + Vector3.up * 1.0f;
            _inventoryManager.DropSelectedItem(origin, aimForward, isThrow: false);
        }

        // ── Inventory: Throw (Chuột phải) ─────────────────────────────────
        if (_inventoryManager != null && inputData.ThrowItem)
        {
            Vector3 aimForward = Quaternion.Euler(0f, inputData.Yaw, 0f) * Vector3.forward;
            transform.rotation = Quaternion.Euler(0f, inputData.Yaw, 0f);
            Vector3 origin  = transform.position + Vector3.up * 1.3f;
            _inventoryManager.DropSelectedItem(origin, aimForward, isThrow: true);
        }

        // ── Inventory: Use Item (Phím F hoặc Click chuột trái khi cầm đồ tiêu hao) ─
        if (_inventoryManager != null)
        {
            bool wantsUse = (bool)inputData.UseItem;
            if (inputData.Attack && _inventoryManager.SelectedSlotIndex >= 0 && _inventoryManager.SelectedSlotIndex < InventoryManager.INVENTORY_SIZE)
            {
                var held = _inventoryManager.Items[_inventoryManager.SelectedSlotIndex];
                if (!held.IsEmpty && _inventoryManager.itemDatabase != null)
                {
                    var d = _inventoryManager.itemDatabase.GetById(held.ItemId.ToString());
                    if (d != null && d.itemType == ItemType.Consumable)
                    {
                        wantsUse = true;
                    }
                }
            }

            if (wantsUse)
            {
                _inventoryManager.UseSelectedItem();
                var heldVisual = GetComponentInChildren<Outbreak.Visual.PlayerHeldItemVisual>();
                if (heldVisual != null)
                {
                    heldVisual.TriggerUseAnimation();
                }
            }
        }
    }

    public void ApplyKnockback(Vector3 force, float stunDuration = 0.5f)
    {
        if (!HasStateAuthority) return;

        // Tách Y khỏi horizontal để không override gravity
        _knockbackVelocity = new Vector3(force.x, 0f, force.z);
        if (force.y > 0f)
            verticalVelocity = force.y;

        // Clamp stun tối đa 1.5s — tránh bị khóa input quá lâu
        _stunTimeRemaining = Mathf.Clamp(stunDuration, 0.05f, 1.5f);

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

        PlayerStatusHUD statusHUD = UnityEngine.Object.FindFirstObjectByType<PlayerStatusHUD>();
        if (statusHUD == null)
            return;

        statusHUD.Bind(_playerState);
        boundStatusHUD = statusHUD;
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

