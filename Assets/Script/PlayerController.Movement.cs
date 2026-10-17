using Fusion;
using OUTBREAK.Game;
using UnityEngine;

public partial class PlayerController
{
    [Networked] private float CurrentAirSpeed { get; set; }
    private bool _jumpInputHeld;
    private float _infectedJumpLockUntil = -1f;

    public override void FixedUpdateNetwork()
    {
        if (!GetInput(out NetworkInputData inputData))
            return;

        if (!HasStateAuthority) return;

        // Nếu đang bị choáng (Knockback), không nhận input di chuyển
        bool isStunned = _stunTimeRemaining > 0f;
        
        bool isIncapacitated = false;
        bool crawlBlockedByTier = false;
        bool sprintBlockedByTier = false;
        bool jumpBlockedByTier = false;
        float staminaDrainMult = 1f;
        float staminaRegenMult = 1f;

        // Fusion can execute this component's first network tick before PlayerState.Spawned().
        // Networked values must not be accessed until PlayerState reports that it is ready.
        if (_playerState != null && _playerState.IsNetworkReady)
        {
            isIncapacitated = _playerState.IsIncapacitated;
            crawlBlockedByTier = _playerState.CurrentTierBlocksCrawlWhenIncapacitated;
            sprintBlockedByTier = _playerState.CurrentTierBlocksSprint;
            jumpBlockedByTier = _playerState.CurrentTierBlocksJump;

            _playerState.GetStaminaMultipliers(out staminaDrainMult, out staminaRegenMult);
        }

        bool crawlBlocked = isIncapacitated && crawlBlockedByTier;
        bool infectedJumpLocked = _playerState != null
            && _playerState.IsNetworkReady
            && _playerState.IsInfected
            && Runner.SimulationTime < _infectedJumpLockUntil;
        InfectedAbilityController outbreak = _cachedInfectedAbilityController != null
            ? _cachedInfectedAbilityController
            : (_cachedInfectedAbilityController = (_playerState != null ? _playerState.GetComponent<InfectedAbilityController>() : null));
        bool outbreakWindup = outbreak != null && outbreak.IsOutbreakWindingUp;
        bool outbreakActive = outbreak != null && outbreak.IsOutbreakActive;
        Vector2 moveInput = isStunned || crawlBlocked || outbreakWindup || infectedJumpLocked
            ? Vector2.zero
            : inputData.Move;
        bool isMoving = moveInput.sqrMagnitude > 0.001f;
        bool slowRequested = (bool)inputData.SlowWalk;
        bool sprintAllowed = !sprintBlockedByTier;
        // Chỉ cho phép chạy nhanh khi đang nhấn phím tiến tới (W) (moveInput.y > 0.1f)
        bool runRequested = (bool)inputData.Sprint && !slowRequested && sprintAllowed && !isIncapacitated && moveInput.y > 0.1f;

        bool canRun = false;
        if (playerStamina != null)
        {
            if (Runner.IsForward)
            {
                canRun = playerStamina.UpdateStamina(runRequested, slowRequested, isMoving, Runner.DeltaTime,
                    staminaDrainMult, staminaRegenMult, outbreakActive);
            }
            else
            {
                bool wantsRun = runRequested && isMoving && !slowRequested;
                canRun = wantsRun && (!playerStamina.IsExhausted || outbreakActive) && playerStamina.CurrentStamina > 0f;
            }
        }
        else
        {
            canRun = runRequested && isMoving;
        }

        _playerState?.PublishStamina();

        if (characterController != null && !characterController.enabled)
            characterController.enabled = true;

        bool isGrounded = characterController != null ? characterController.isGrounded : transform.position.y <= 0.05f;

        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        if (_stunTimeRemaining > 0f)
            _stunTimeRemaining = Mathf.Max(0f, _stunTimeRemaining - Runner.DeltaTime);
        if (_npcStunPanelTimeRemaining > 0f)
            _npcStunPanelTimeRemaining = Mathf.Max(0f, _npcStunPanelTimeRemaining - Runner.DeltaTime);
        if (_npcDetentionPanelTimeRemaining > 0f)
            _npcDetentionPanelTimeRemaining = Mathf.Max(0f, _npcDetentionPanelTimeRemaining - Runner.DeltaTime);

        bool isStunned_physics = _stunTimeRemaining > 0f;

        bool jumpPressedThisTick = (bool)inputData.Jump && !_jumpInputHeld;
        _jumpInputHeld = inputData.Jump;

        if (jumpPressedThisTick && isGrounded && !IsSeated && !isStunned && !isIncapacitated
            && !jumpBlockedByTier && !outbreakWindup)
        {
            bool isInfectedRole = _playerState != null
                && _playerState.IsNetworkReady
                && _playerState.IsInfected;
            if (isInfectedRole)
            {
                _infectedJumpLockUntil = Runner.SimulationTime + 1.45f;
                moveInput = Vector2.zero;
                isMoving = false;
                canRun = false;
                RPC_PlayInfectedJumpAnimation();
            }
            else
                verticalVelocity = jumpForce;
        }

        verticalVelocity += gravity * Runner.DeltaTime;

        float effectiveMoveSpeed = _playerStats != null ? _playerStats.MoveSpeed : moveSpeed;
        if (_playerState != null)
            effectiveMoveSpeed *= _playerState.TemporaryMoveSpeedMultiplier;
        float effectiveRunSpeed  = effectiveMoveSpeed * (runSpeed / moveSpeed);

        float baseMoveSpeed = slowRequested ? slowSpeed : canRun ? effectiveRunSpeed : effectiveMoveSpeed;
        if (_playerState != null && _playerState.IsInfected && _playerStats != null)
        {
            baseMoveSpeed = _playerStats.GetInfectedMovementSpeed(canRun, slowRequested);
            float slow = outbreak != null
                ? outbreak.ResistSlow(_playerState.TemporaryMoveSpeedMultiplier)
                : _playerState.TemporaryMoveSpeedMultiplier;
            baseMoveSpeed *= slow;
        }

        if (isIncapacitated)
        {
            baseMoveSpeed = slowSpeed * 0.5f;
        }
   
        float decayRate = isStunned_physics ? 3f : 20f;
        _knockbackVelocity = Vector3.Lerp(_knockbackVelocity, Vector3.zero, Runner.DeltaTime * decayRate);
        if (_knockbackVelocity.magnitude < 0.05f)
            _knockbackVelocity = Vector3.zero;

        if (isGrounded || CurrentAirSpeed <= 0f)
        {
            CurrentAirSpeed = baseMoveSpeed;
        }
        
        // Chốt tốc độ khi ở trên không trung (tránh việc nhảy lên rồi đè Shift để tăng tốc)
        float currentMoveSpeed = isGrounded ? baseMoveSpeed : CurrentAirSpeed;
        Vector3 horizontalMove = Vector3.zero;

        Quaternion cameraRotation = Quaternion.Euler(0f, inputData.Yaw, 0f);

        if (!isStunned_physics && !isIncapacitated)
        {
            // Luôn xoay model theo hướng camera
            transform.rotation = Quaternion.Slerp(transform.rotation, cameraRotation, rotationSpeed * Runner.DeltaTime);
        }

        if (isMoving)
        {
            if (moveInput.sqrMagnitude > 1f)
                moveInput.Normalize();

            horizontalMove = cameraRotation * new Vector3(moveInput.x, 0f, moveInput.y) * currentMoveSpeed;
        }

        Vector3 finalVelocity = horizontalMove + Vector3.up * verticalVelocity + _knockbackVelocity;

        if (characterController != null && characterController.enabled)
        {
            characterController.Move(finalVelocity * Runner.DeltaTime);
        }
        else
        {
            transform.position += finalVelocity * Runner.DeltaTime;
        }

        _playerState?.ReportGroundContact(characterController != null && characterController.isGrounded && verticalVelocity <= 0f);
        float targetAnimSpeed;
        if (isStunned_physics || isIncapacitated)
            targetAnimSpeed = 0f;
        else if (!isMoving)
            targetAnimSpeed = 0f;
        else if (canRun)
            targetAnimSpeed = 1f;
        else if (slowRequested)
            targetAnimSpeed = 0.25f;
        else
            targetAnimSpeed = 0.5f;

        InfectedAbilityController trail = _playerState != null
            ? _playerState.GetComponent<InfectedAbilityController>()
            : null;
        AnimSpeed = trail != null ? trail.TrailAnimationSpeed(targetAnimSpeed) : targetAnimSpeed;

        // ── Handup: giơ tay khi đang cầm item ────────────────────────────
        bool holdingItem = false;
        int currentPose = 1;
        if (_inventoryManager != null)
        {
            int slot = _inventoryManager.SelectedSlotIndex;
            if (slot >= 0 && slot < Outbreak.Inventory.InventoryManager.INVENTORY_SIZE)
            {
                var item = _inventoryManager.Items[slot];
                holdingItem = !item.IsEmpty;
                if (holdingItem && _inventoryManager.itemDatabase != null)
                {
                    var data = _inventoryManager.itemDatabase.GetById(item.ItemId.ToString());
                    if (data != null)
                    {
                        currentPose = data.animPose;
                    }
                }
            }
        }

        // handup trong Animator (UpperBody) chỉ dùng cho các pose có animation đè:
        // 0 = Hold_Pistol (Đèn pin, súng, radar), 2 = Hold_Rifle (Gậy, vũ khí 2 tay).
        // Pose 1 = Thuốc / Hộp sơ cứu / Vật phẩm tự do (dùng Empty_NoItem + Procedural Hand Visual).
        AnimHandup = holdingItem && (currentPose == 0 || currentPose == 2);
        AnimItemPose = holdingItem ? currentPose : 0;

        // Process inventory inputs on server tick
        UpdateInventoryInputs(inputData);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_PlayInfectedJumpAnimation()
    {
        SetAnimatorTrigger("Jump");
    }

    public void ApplyKnockback(Vector3 force, float stunDuration = 1.0f)
    {
        if (Object == null || !Object.IsValid) return;
        if (!HasStateAuthority)
        {
            RPC_ApplyKnockback(force, stunDuration);
            return;
        }

        if (force.sqrMagnitude < 0.0001f) return;

        if (!_knockbackImmunityTimer.ExpiredOrNotRunning(Runner))
            return;

        _knockbackVelocity = new Vector3(force.x, 0f, force.z);
        if (force.y > 0f)
            verticalVelocity = force.y;

        ApplyStun(stunDuration);
        _npcStunPanelTimeRemaining = Mathf.Max(_npcStunPanelTimeRemaining, stunDuration);
        _knockbackImmunityTimer = TickTimer.CreateFromSeconds(Runner, knockbackImmunityDuration);

        RPC_NotifyStunned(stunDuration);

        Debug.Log($"[PlayerController] Knockback applied: force={force.magnitude:F1} stun={_stunTimeRemaining:F2}s");
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_ApplyKnockback(Vector3 force, float stunDuration)
    {
        ApplyKnockback(force, stunDuration);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_NotifyStunned(float duration)
    {
        if (HasInputAuthority)
        {
            Outbreak.UI.ItemToastNotificationUI.ShowNotification($"⚠️ BỊ ĐÁNH TRÚNG! Choáng {duration:F1}s!");
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_NotifyAttackerHit(bool hitInfected)
    {
        if (HasInputAuthority)
        {
            if (hitInfected)
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("💥 Đã vung Gậy Gỗ trúng đích! Gây CHOÁNG 1.0s!");
            else
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("Vung gậy phòng vệ (-35 Stamina)");
        }
    }

    /// <summary>Khóa điều khiển nhân vật trong thời gian chỉ định (dùng cho NPC Attack Cube).</summary>
    public void ApplyStun(float duration)
    {
        if (!HasStateAuthority) return;
        _stunTimeRemaining = Mathf.Max(_stunTimeRemaining, Mathf.Clamp(duration, 0.05f, 60f));
    }

    /// <summary>
    /// Hành động 1 của NPC Attack Cube: khóa di chuyển 10 giây và kích hoạt HUD "BỊ CHOÁNG".
    /// </summary>
    public void ApplyNPCStun(float duration = 10f)
    {
        if (Object == null || !Object.IsValid) return;
        if (!HasStateAuthority)
        {
            RPC_ApplyNPCStun(duration);
            return;
        }
        float clampedDuration = Mathf.Clamp(duration, 0.1f, 60f);
        ApplyStun(clampedDuration);
        _npcStunPanelTimeRemaining = Mathf.Max(_npcStunPanelTimeRemaining, clampedDuration);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_ApplyNPCStun(float duration)
    {
        ApplyNPCStun(duration);
    }

    /// <summary>Hành động 2 của NPC Attack Cube: khóa người chơi và hiển thị panel bị trói/nhốt.</summary>
    public void ApplyNPCDetention(float duration = 25f)
    {
        if (!HasStateAuthority) return;
        float clampedDuration = Mathf.Clamp(duration, 0.1f, 60f);
        ApplyStun(clampedDuration);
        _npcDetentionPanelTimeRemaining = Mathf.Max(_npcDetentionPanelTimeRemaining, clampedDuration);
    }

    /// <summary>Dịch chuyển an toàn do host thực hiện, dùng khi NPC bắt giữ người chơi.</summary>
    public void TeleportByNPC(Vector3 position)
    {
        if (!HasStateAuthority) return;
        if (characterController != null) characterController.enabled = false;
        transform.position = position;
        verticalVelocity = 0f;
        if (characterController != null) characterController.enabled = true;
    }
}
