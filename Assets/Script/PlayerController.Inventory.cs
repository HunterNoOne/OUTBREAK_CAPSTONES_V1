using Fusion;
using UnityEngine;
using Outbreak.Inventory;

public partial class PlayerController
{
    private float _useItemHoldTimer;
    private const float UseItemHoldDuration = 1.3f;

    public float UseItemHoldProgress => Mathf.Clamp01(_useItemHoldTimer / UseItemHoldDuration);
    public bool IsHoldingUseItem => _useItemHoldTimer > 0f;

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
                        // Những vật phẩm nguyên liệu (Resource), vũ khí (Weapon), đồ bán được, chìa khóa (Key)
                        // hoặc actionType == None thì TUYỆT ĐỐI KHÔNG THỂ bấm F để dùng.
                        bool canUseWithF = (itemDef.actionType == ItemActionType.Consumable 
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
                    _inventoryManager.UseSelectedItem();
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
}
