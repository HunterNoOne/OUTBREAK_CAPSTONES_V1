using Fusion;
using UnityEngine;
using Outbreak.Inventory;

public partial class PlayerController
{
    [Networked] private float _useItemHoldTimer { get; set; }
    private const float UseItemHoldDuration = 1.3f;

    public float UseItemHoldProgress => (Object != null && Object.IsValid) ? Mathf.Clamp01(_useItemHoldTimer / UseItemHoldDuration) : 0f;
    public bool IsHoldingUseItem => Object != null && Object.IsValid && _useItemHoldTimer > 0f;

    private void UpdateInventoryInputs(NetworkInputData inputData)
    {
        bool infectedControls = _playerState != null && _playerState.IsInfected;
        if (infectedControls)
        {
            _useItemHoldTimer = 0f;
            AnimIsAiming = false;
            return;
        }

        // Đọc tín hiệu ngắm bắn
        AnimIsAiming = inputData.Aim;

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
            Vector3 origin  = transform.position + Vector3.up * 0.6f;
            _inventoryManager.DropSelectedItem(origin, aimForward, isThrow: false);
        }

        // ── Inventory: Throw (Chuột phải) ─────────────────────────────────
        if (_inventoryManager != null && inputData.ThrowItem)
        {
            Vector3 aimForward = Quaternion.Euler(0f, inputData.Yaw, 0f) * Vector3.forward;
            transform.rotation = Quaternion.Euler(0f, inputData.Yaw, 0f);
            Vector3 origin  = transform.position + Vector3.up * 1.0f;
            _inventoryManager.DropSelectedItem(origin, aimForward, isThrow: true);
        }

        // ── Inventory: Xử lý Tấn công (Chuột trái) & Sử dụng (Phím F) ────────
        if (_inventoryManager != null)
        {
            bool holdingUse = false;
            bool justClickedAttack = inputData.Attack && !_prevAttack;
            _prevAttack = inputData.Attack;

            if (_inventoryManager.SelectedSlotIndex >= 0 && _inventoryManager.SelectedSlotIndex < InventoryManager.INVENTORY_SIZE)
            {
                var held = _inventoryManager.Items[_inventoryManager.SelectedSlotIndex];
                if (!held.IsEmpty && _inventoryManager.itemDatabase != null)
                {
                    var itemDef = _inventoryManager.itemDatabase.GetById(held.ItemId.ToString());
                    if (itemDef != null)
                    {
                        // 1. TẤN CÔNG (Click / Giữ Chuột Trái - inputData.Attack):
                        // CHỈ CÓ VŨ KHÍ (ItemType.Weapon) mới có logic tấn công!
                        // Các vật phẩm khác (Consumable, Resource, Key, Misc...) KHÔNG có logic tấn công.
                        if (itemDef.itemType == ItemType.Weapon)
                        {
                            if (inputData.Attack && _weaponAttackCooldown.ExpiredOrNotRunning(Runner))
                            {
                                if (HasStateAuthority)
                                    RPC_PlayWeaponAttack();
                                _weaponAttackCooldown = TickTimer.CreateFromSeconds(Runner, 0.5f);

                                // Nếu vũ khí có hành vi riêng (ví dụ: Gậy Gỗ Phòng Vệ) -> Gọi qua Dispatcher
                                if (Outbreak.Inventory.ItemBehaviors.ItemBehaviorDispatcher.HasBehavior(itemDef.itemId))
                                {
                                    _inventoryManager.UseSelectedItem();
                                }
                            }
                        }

                        // 2. SỬ DỤNG VẬT PHẨM (Giữ Phím F - inputData.UseItem):
                        // Chỉ những vật phẩm Tiêu hao (Consumable) mới có thể bấm/giữ F để dùng.
                        // Tablet DCA & Tablet Quiz Sơ tán mở/đóng tức thì bằng bấm 1 lần [E] (không giữ F).
                        bool isQuickToggleTablet = string.Equals(itemDef.itemId, "item_dca_tablet", System.StringComparison.OrdinalIgnoreCase)
                            || string.Equals(itemDef.itemId, Outbreak.Inventory.ItemBehaviors.EvacQuizTabletBehavior.DefaultItemId, System.StringComparison.OrdinalIgnoreCase);

                        bool canUseWithF = !isQuickToggleTablet
                                          && (itemDef.actionType == ItemActionType.Consumable 
                                           || itemDef.actionType == ItemActionType.Equippable 
                                           || Outbreak.Inventory.ItemBehaviors.ItemBehaviorDispatcher.HasBehavior(itemDef.itemId))
                                          && itemDef.itemType != ItemType.Weapon
                                          && itemDef.itemType != ItemType.Resource
                                          && itemDef.itemType != ItemType.Key;

                        if (canUseWithF && inputData.UseItem)
                        {
                            holdingUse = true;
                        }
                    }
                }
            }

            // Xử lý giữ phím F để dùng đồ tiêu hao (Paracetamol, Medkit, Vaccine, Sedative...)
            if (holdingUse)
            {
                _useItemHoldTimer += Runner.DeltaTime;
                if (_useItemHoldTimer >= UseItemHoldDuration)
                {
                    bool isLocalTabletItem = false;
                    if (_inventoryManager.SelectedSlotIndex >= 0 && _inventoryManager.SelectedSlotIndex < InventoryManager.INVENTORY_SIZE)
                    {
                        var selectedHeld = _inventoryManager.Items[_inventoryManager.SelectedSlotIndex];
                        if (!selectedHeld.IsEmpty)
                        {
                            string selectedId = selectedHeld.ItemId.ToString();
                            if (string.Equals(selectedId, Outbreak.Inventory.ItemBehaviors.EvacQuizTabletBehavior.DefaultItemId, System.StringComparison.OrdinalIgnoreCase)
                                || string.Equals(selectedId, "item_dca_tablet", System.StringComparison.OrdinalIgnoreCase))
                            {
                                isLocalTabletItem = true;
                            }
                        }
                    }

                    bool isLocalAuthority = Object == null || !Object.IsValid || Object.HasInputAuthority;
                    if (!isLocalTabletItem || (isLocalAuthority && (Runner == null || Runner.IsForward)))
                    {
                        _inventoryManager.UseSelectedItem();
                    }

                    var heldVisual = GetComponentInChildren<Outbreak.Visual.PlayerHeldItemVisual>();
                    if (heldVisual != null) heldVisual.TriggerUseAnimation();
                    _useItemHoldTimer = 0f;
                }
            }
            else
            {
                _useItemHoldTimer = 0f;
            }
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_PlayWeaponAttack()
    {
        // Chơi Animator trigger
        SetAnimatorTrigger("Attack");

        // Gọi feedback hoặc hiệu ứng riêng nếu có
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_PlayElectricShotFX(Vector3 muzzlePoint, Vector3 impactPoint, Vector3 impactNormal)
    {
        Outbreak.Inventory.ItemBehaviors.ElectricPistolBehavior.PlayFXOnClient(this.gameObject, muzzlePoint, impactPoint, impactNormal);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_ShowStunVFX(float duration)
    {
        StunVFX.Show(this, duration);
    }

    private void Update()
    {
        if (Object != null && Object.IsValid && !HasInputAuthority) return;
        CheckHeldTabletToggleInput();
    }

    /// <summary>
    /// Bấm 1 lần phím [E] (chạy trong Update) để Mở/Đóng ngay Tablet DCA hoặc Tablet Quiz Sơ Tán đang cầm trên tay.
    /// Khi đang cầm Tablet, PlayerInteractionDetector đã khóa tương tác thế giới nên [E] luôn mượt và không xung đột.
    /// </summary>
    private void CheckHeldTabletToggleInput()
    {
        if (OUTBREAK.UI.GamePauseUI.IsGamePaused) return;
        if (OUTBREAK.DCA.DCATabletScreenController.IsTabletOpen || QuizUIController.IsQuizOpen) return;
        if (OUTBREAK.DCA.DCATabletScreenController.IsToggleOnCooldown || QuizUIController.IsToggleOnCooldown) return;
        if (Time.frameCount <= PlayerInteractionDetector.LastWorldInteractFrame + 1) return;
        if (Outbreak.Crafting.CraftingUI.IsOpen
            || Outbreak.UI.FormulaOverlayMinigameUI.IsOpen
            || Outbreak.CircuitMinigame.CircuitMinigameManager.IsMinigameActive) return;

        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb == null || !kb.eKey.wasPressedThisFrame) return;

        if (_inventoryManager == null) return;
        if (_inventoryManager.Object != null && _inventoryManager.Object.IsValid && !_inventoryManager.IsNetworkReady) return;
        if (_playerState != null && (_playerState.IsInfected || _playerState.IsIncapacitated)) return;

        int selectedSlot = _inventoryManager.SelectedSlotIndex;
        if (selectedSlot < 0 || selectedSlot >= InventoryManager.INVENTORY_SIZE) return;

        var held = _inventoryManager.Items[selectedSlot];
        if (held.IsEmpty) return;

        string itemId = held.ItemId.ToString();
        bool isTablet = string.Equals(itemId, "item_dca_tablet", System.StringComparison.OrdinalIgnoreCase)
            || string.Equals(itemId, Outbreak.Inventory.ItemBehaviors.EvacQuizTabletBehavior.DefaultItemId, System.StringComparison.OrdinalIgnoreCase);
        if (!isTablet) return;

        _inventoryManager.RequestUseItem(selectedSlot);
    }

    /// <summary>
    /// Xử lý phím R để nạp pin cho Súng Điện (item_electric_pistol).
    /// </summary>
    public void CheckElectricPistolReloadInput()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        bool rPressed = kb != null && kb.rKey.wasPressedThisFrame;

        if (!rPressed || _inventoryManager == null) return;

        int selectedSlot = _inventoryManager.SelectedSlotIndex;
        if (selectedSlot < 0 || selectedSlot >= Outbreak.Inventory.InventoryManager.INVENTORY_SIZE) return;

        var item = _inventoryManager.Items[selectedSlot];
        if (item.IsEmpty || !string.Equals(item.ItemId.ToString(), "item_electric_pistol", System.StringComparison.OrdinalIgnoreCase))
            return;

        // Nếu súng đã có pin (Durability >= 0.9f)
        if (item.Durability >= 0.9f)
        {
            Outbreak.UI.ItemToastNotificationUI.ShowNotification("⚡ Stun Gun already loaded [1/1]!");
            return;
        }

        // Kiểm tra số lượng pin trong túi đồ
        int reserveCount = _inventoryManager.CountItem("item_battery");
        if (reserveCount > 0)
        {
            _inventoryManager.RequestRemoveItemById("item_battery", 1);
            _inventoryManager.UpdateItemDurability(selectedSlot, 1f);
            Outbreak.UI.ItemToastNotificationUI.ShowNotification($"⚡ Loaded 1 Battery into Stun Gun! [1/{reserveCount - 1}]");
            PlayReloadSFX();
        }
        else
        {
            Outbreak.UI.ItemToastNotificationUI.ShowNotification("⚠️ No Battery in inventory to reload! (Need Battery)");
        }
    }

    private void PlayReloadSFX()
    {
        var audioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
        var clip = Resources.Load<AudioClip>("Audio/Đèn pin bật tắt") ?? Resources.Load<AudioClip>("Đèn pin bật tắt");
        if (clip != null) audioSource.PlayOneShot(clip, 0.9f);
    }
}

