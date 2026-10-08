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

        // ── Inventory: Xử lý Tấn công / Bắn / Sử dụng (Click / Giữ) ────────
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
                        // Nếu là vật phẩm tiêu hao (Consumable) -> Bấm nhanh để vung đập, đè để xài
                        if (itemDef.itemType == ItemType.Consumable)
                        {
                            if (inputData.Attack) holdingUse = true;

                            if (justClickedAttack && _weaponAttackCooldown.ExpiredOrNotRunning(Runner))
                            {
                                RPC_PlayWeaponAttack();
                                _weaponAttackCooldown = TickTimer.CreateFromSeconds(Runner, 0.7f);
                            }
                        }
                        // Nếu là Vũ khí (Weapon) -> Bấm đè hay bấm nhanh đều bắn/chém (theo cooldown)
                        else if (itemDef.itemType == ItemType.Weapon)
                        {
                            if (inputData.Attack && _weaponAttackCooldown.ExpiredOrNotRunning(Runner))
                            {
                                RPC_PlayWeaponAttack();
                                // TODO: Đọc attack speed từ vũ khí, tạm thời để 0.5s
                                _weaponAttackCooldown = TickTimer.CreateFromSeconds(Runner, 0.5f);
                            }
                        }
                    }
                }
            }

            // Xử lý giữ phím để dùng đồ tiêu hao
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
