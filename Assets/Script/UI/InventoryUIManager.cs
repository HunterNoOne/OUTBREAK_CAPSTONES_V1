using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Outbreak.Inventory;
using OUTBREAK.Game;
using OUTBREAK.Core;

namespace Outbreak.UI
{
    /// <summary>
    /// Manager độc lập chuyên quản lý hiển thị UI cho hệ thống Inventory (Túi + Toolbar).
    /// Hỗ trợ kéo thả (Drag & Drop) sắp xếp đồ, nhặt đồ, kho đồ và sử dụng vật phẩm.
    /// </summary>
    public class InventoryUIManager : MonoBehaviour
    {
        [Header("UI Panels")]
        public GameObject inventoryBagPanel; // Túi đồ lớn
        public GameObject toolbarPanel;      // Toolbar ở dưới cùng

        [Header("Slots Setup")]
        [Tooltip("Kéo thả script InventorySlotUI của các ô vào đây (0-3 là toolbar, 4+ là bag)")]
        public InventorySlotUI[] slots;

        [Header("Drag & Drop Visual")]
        public Canvas rootCanvas;
        private Image _dragGhostImage;
        private InventorySlotUI _draggingSlot;

        private InventoryManager _inventorySource;
        private int _currentSelectedSlot = 0;
        private bool _roleAllowsInventory;
        private PlayerState _localPlayer;
        private float _findPlayerAt;

        public void SetRoleVisibility(bool visible)
        {
            if (_roleAllowsInventory == visible && toolbarPanel != null && toolbarPanel.activeSelf == visible)
                return;
            _roleAllowsInventory = visible;

            if (toolbarPanel != null)
                toolbarPanel.SetActive(visible);

            if (inventoryBagPanel != null)
                inventoryBagPanel.SetActive(false);

            if (!visible)
                EndDrag();
        }

        public void BindInventory(InventoryManager inv)
        {
            if (_inventorySource != null)
            {
                _inventorySource.OnInventoryChanged -= HandleInventoryChanged;
                _inventorySource.OnNetworkReady -= RefreshInitialState;
            }

            _inventorySource = inv;

            // Khởi tạo chỉ số index và gán reference parent cho từng slot
            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] != null)
                    {
                        slots[i].slotIndex = i;
                        slots[i].parentUIManager = this;
                    }
                }
            }

            if (_inventorySource != null)
            {
                _inventorySource.OnInventoryChanged += HandleInventoryChanged;
                _inventorySource.OnNetworkReady += RefreshInitialState;
                RefreshInitialState();
            }
        }

        private void RefreshInitialState()
        {
            if (_inventorySource == null || !_inventorySource.IsNetworkReady)
                return;

            SetSelectedSlot(_inventorySource.SelectedSlotIndex);
            HandleInventoryChanged();
        }

        private void Awake()
        {
            if (rootCanvas == null)
                rootCanvas = GetComponentInParent<Canvas>();

            CreateDragGhost();
            SetRoleVisibility(false);
        }

        private void RefreshLocalRole()
        {
            if (_localPlayer == null || _localPlayer.Object == null || !_localPlayer.Object.IsValid
                || !_localPlayer.HasInputAuthority)
            {
                _localPlayer = null;
                SetRoleVisibility(false);
                if (Time.unscaledTime < _findPlayerAt) return;
                _findPlayerAt = Time.unscaledTime + 0.25f;
                _localPlayer = PlayerState.FindLocalPlayer();
            }

            bool allowed = _localPlayer != null
                && (_localPlayer.IsSurvivor || _localPlayer.IsDCA);
            InventoryManager inventory = allowed ? _localPlayer.GetComponent<InventoryManager>() : null;
            if (_inventorySource != inventory) BindInventory(inventory);
            SetRoleVisibility(allowed && inventory != null);
        }

        private void OnDestroy()
        {
            if (_inventorySource != null)
                _inventorySource.OnInventoryChanged -= HandleInventoryChanged;
        }

        private void CreateDragGhost()
        {
            if (_dragGhostImage != null) return;

            GameObject ghostObj = new GameObject("Inventory_DragGhost", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            if (rootCanvas != null)
                ghostObj.transform.SetParent(rootCanvas.transform, false);
            else
                ghostObj.transform.SetParent(transform, false);

            _dragGhostImage = ghostObj.GetComponent<Image>();
            _dragGhostImage.raycastTarget = false;
            _dragGhostImage.preserveAspect = true;

            CanvasGroup cg = ghostObj.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.alpha = 0.75f;

            RectTransform rect = ghostObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(50f, 50f);

            ghostObj.SetActive(false);
        }

        private void Update()
        {
            RefreshLocalRole();
            if (Outbreak.Crafting.CraftingUI.IsOpen) return;
            if (!_roleAllowsInventory) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            // ── Bật/tắt Bag bằng phím Tab ────────────────────────────────────
            if (kb.tabKey.wasPressedThisFrame)
            {
                ToggleBag();
            }

            // ── Chọn ô toolbar bằng phím 1-4 (Local UI) ─────────────────────
            if (kb.digit1Key.wasPressedThisFrame) SelectSlot(0);
            if (kb.digit2Key.wasPressedThisFrame) SelectSlot(1);
            if (kb.digit3Key.wasPressedThisFrame) SelectSlot(2);
            if (kb.digit4Key.wasPressedThisFrame) SelectSlot(3);

            // ── Đồng bộ highlight theo SelectedSlotIndex từ network ─────────
            if (_inventorySource != null && _inventorySource.IsNetworkReady
                && _inventorySource.SelectedSlotIndex != _currentSelectedSlot)
            {
                SetSelectedSlot(_inventorySource.SelectedSlotIndex);
            }
        }

        public void ToggleBag()
        {
            if (!_roleAllowsInventory) return;
            if (inventoryBagPanel == null) return;

            bool nextActive = !inventoryBagPanel.activeSelf;
            inventoryBagPanel.SetActive(nextActive);

            // Khi mở túi đồ: mở khóa chuột để người chơi kéo thả thoải mái
            if (nextActive)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                EndDrag();
            }
        }

        public void CloseBag()
        {
            if (inventoryBagPanel != null) inventoryBagPanel.SetActive(false);
            EndDrag();
        }

        public void SelectSlot(int index)
        {
            if (!_roleAllowsInventory) return;
            SetSelectedSlot(index);

            if (_inventorySource != null && _inventorySource.IsNetworkReady)
            {
                _inventorySource.SelectedSlotIndex = index;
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

        // ─────────────────────────────── Kéo Thả (Drag & Drop) ─────────────────────────

        public void OnSlotBeginDrag(InventorySlotUI slot, Sprite sprite)
        {
            if (!_roleAllowsInventory) return;
            if (slot == null || slot.CurrentItem.IsEmpty) return;

            _draggingSlot = slot;

            if (_dragGhostImage != null)
            {
                _dragGhostImage.sprite = sprite;
                _dragGhostImage.gameObject.SetActive(true);
                _dragGhostImage.transform.SetAsLastSibling();
            }
        }

        public void OnSlotDrag(Vector2 screenPosition)
        {
            if (_dragGhostImage != null && _dragGhostImage.gameObject.activeSelf)
            {
                _dragGhostImage.transform.position = screenPosition;
            }
        }

        public void OnSlotEndDrag()
        {
            EndDrag();
        }

        public void EndDrag()
        {
            _draggingSlot = null;
            if (_dragGhostImage != null)
            {
                _dragGhostImage.gameObject.SetActive(false);
            }
        }

        public void OnSlotDropTarget(InventorySlotUI targetSlot)
        {
            if (!_roleAllowsInventory) return;
            if (_draggingSlot == null || targetSlot == null) return;
            if (_draggingSlot == targetSlot)
            {
                EndDrag();
                return;
            }

            if (_inventorySource != null)
            {
                int indexA = _draggingSlot.slotIndex;
                int indexB = targetSlot.slotIndex;

                Debug.Log($"[InventoryUIManager] Kéo thả hoán đổi ô {indexA} <-> ô {indexB}");
                _inventorySource.RequestSwapItems(indexA, indexB);
            }

            EndDrag();
        }

        // ─────────────────────────────── Sử dụng vật phẩm ──────────────────────────────

        public void UseItem(int slotIndex)
        {
            if (!_roleAllowsInventory) return;
            if (_inventorySource != null)
            {
                Debug.Log($"[InventoryUIManager] Yêu cầu sử dụng vật phẩm tại ô {slotIndex}");
                _inventorySource.RequestUseItem(slotIndex);
            }
        }

        // ─────────────────────────────── Data Binding ─────────────────────────────────

        private void HandleInventoryChanged()
        {
            if (_inventorySource == null || !_inventorySource.IsNetworkReady || slots == null) return;

            for (int i = 0; i < slots.Length && i < _inventorySource.Items.Length; i++)
            {
                var slotUI = slots[i];
                var item   = _inventorySource.Items[i];

                if (slotUI != null)
                {
                    slotUI.slotIndex = i;
                    slotUI.parentUIManager = this;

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
