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

        // ── Inventory: Use Item (giữ F/chuột trái ≥ 1.3s để dùng đồ) ────────
        // Yêu cầu giữ liên tục để tránh dùng nhầm khi nhấn nhanh (mở cửa, nhặt đồ, v.v.)
        if (_inventoryManager != null)
        {
            bool holdingUse = (bool)inputData.UseItem;

            // Click chuột trái khi đang cầm vật phẩm tiêu hao cũng tính là giữ
            if (inputData.Attack
                && _inventoryManager.SelectedSlotIndex >= 0
                && _inventoryManager.SelectedSlotIndex < InventoryManager.INVENTORY_SIZE)
            {
                var held = _inventoryManager.Items[_inventoryManager.SelectedSlotIndex];
                if (!held.IsEmpty && _inventoryManager.itemDatabase != null)
                {
                    var d = _inventoryManager.itemDatabase.GetById(held.ItemId.ToString());
                    if (d != null && (d.itemType == ItemType.Consumable || d.itemType == ItemType.Equipment))
                        holdingUse = true;
                }
            }

            if (holdingUse)
            {
                _useItemHoldTimer += Runner.DeltaTime;

                if (_useItemHoldTimer >= UseItemHoldDuration)
                {
                    // Đủ thời gian giữ → kích hoạt dùng đồ
                    _inventoryManager.UseSelectedItem();
                    var heldCtrl = GetComponent<HeldItemController>();
                    if (heldCtrl != null)
                        heldCtrl.TriggerUseAnimation();

                    var heldVisual = GetComponentInChildren<Outbreak.Visual.PlayerHeldItemVisual>();
                    if (heldVisual != null)
                        heldVisual.TriggerUseAnimation();

                    // Reset timer để không liên tục kích hoạt khi tiếp tục giữ phím
                    _useItemHoldTimer = 0f;
                }
            }
            else
            {
                // Nhả phím → reset hoàn toàn, bắt buộc giữ lại từ đầu
                _useItemHoldTimer = 0f;
            }
        }
    }
}
