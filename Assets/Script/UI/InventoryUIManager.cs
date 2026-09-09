using UnityEngine;
using UnityEngine.InputSystem;
using Outbreak.Inventory;

namespace Outbreak.UI
{
    /// <summary>
    /// Manager độc lập chuyên quản lý hiển thị UI cho hệ thống Inventory (Túi + Toolbar).
    /// </summary>
    public class InventoryUIManager : MonoBehaviour
    {
        [Header("UI Panels")]
        public GameObject inventoryBagPanel; // Túi đồ lớn
        public GameObject toolbarPanel;      // Toolbar ở dưới cùng

        [Header("Slots Setup")]
        [Tooltip("Kéo thả script InventorySlotUI của các ô vào đây (0-3 là toolbar, 4+ là bag)")]
        public InventorySlotUI[] slots;

        private InventoryManager _inventorySource;
        private int _currentSelectedSlot = 0;

        public void BindInventory(InventoryManager inv)
        {
            if (_inventorySource != null)
            {
                _inventorySource.OnInventoryChanged -= HandleInventoryChanged;
            }

            _inventorySource = inv;

            if (_inventorySource != null)
            {
                _inventorySource.OnInventoryChanged += HandleInventoryChanged;
                HandleInventoryChanged(); // Render ngay lần đầu
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            // ── Bật/tắt Bag bằng phím Tab ────────────────────────────────────
            if (kb.tabKey.wasPressedThisFrame)
            {
                if (inventoryBagPanel != null)
                    inventoryBagPanel.SetActive(!inventoryBagPanel.activeSelf);
            }

            // ── Chọn ô toolbar bằng phím 1-4 (Local UI) ─────────────────────
            if (kb.digit1Key.wasPressedThisFrame) SetSelectedSlot(0);
            if (kb.digit2Key.wasPressedThisFrame) SetSelectedSlot(1);
            if (kb.digit3Key.wasPressedThisFrame) SetSelectedSlot(2);
            if (kb.digit4Key.wasPressedThisFrame) SetSelectedSlot(3);

            // ── Đồng bộ highlight theo SelectedSlotIndex từ network ─────────
            if (_inventorySource != null && _inventorySource.SelectedSlotIndex != _currentSelectedSlot)
            {
                SetSelectedSlot(_inventorySource.SelectedSlotIndex);
            }
        }

        private void SetSelectedSlot(int index)
        {
            _currentSelectedSlot = index;

            // Cập nhật highlight trên tất cả slot toolbar (0-3)
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                bool isSelected = (i == index);
                slots[i].SetSelected(isSelected);
            }
        }

        private void HandleInventoryChanged()
        {
            if (_inventorySource == null || slots == null) return;

            for (int i = 0; i < slots.Length && i < _inventorySource.Items.Length; i++)
            {
                var slotUI = slots[i];
                var item   = _inventorySource.Items[i];

                if (slotUI != null)
                {
                    ItemData data = _inventorySource.itemDatabase != null 
                        ? _inventorySource.itemDatabase.GetById(item.ItemId.ToString()) 
                        : null;
                        
                    slotUI.SetupWithData(item, data);
                }
            }

            // Giữ lại highlight sau khi data thay đổi
            SetSelectedSlot(_currentSelectedSlot);
        }
    }
}
