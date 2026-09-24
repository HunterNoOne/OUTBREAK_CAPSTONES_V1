using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Outbreak.Inventory;

namespace Outbreak.UI
{
    /// <summary>
    /// Manager quản lý hiển thị và tương tác cho hệ thống Inventory (Túi + Hotbar).
    /// - 100% dựa trên Canvas và Prefab dựng sẵn, KHÔNG tự sinh GameObject bằng code lúc runtime.
    /// - Quản lý logic phím Tab (bật/tắt túi), phím 1-4 (chọn Toolbar), kéo thả (Drag & Drop),
    ///   hiển thị Tooltip và đồng bộ với hệ thống mạng Fusion (InventoryManager).
    /// </summary>
    public class InventoryUIManager : MonoBehaviour
    {
        [Header("UI Panels")]
        [Tooltip("Bảng túi đồ lớn (Panel_InventoryGrid hoặc BagPanel)")]
        public GameObject inventoryBagPanel;

        [Tooltip("Thanh Hotbar ở dưới cùng (Panel_Toolbar hoặc ToolbarPanel)")]
        public GameObject toolbarPanel;

        [Header("Slots Setup")]
        [Tooltip("Danh sách slot (0-3 là toolbar, 4-15 là 12 ô trong túi đồ)")]
        public InventorySlotUI[] slots;

        [Header("Tooltip")]
        public GameObject tooltipPanel;
        public TextMeshProUGUI tooltipTitleText;
        public TextMeshProUGUI tooltipTypeText;
        public TextMeshProUGUI tooltipDescText;

        [Header("Drag & Drop Visual")]
        public Canvas rootCanvas;
        public Image dragGhostImage;
        private InventorySlotUI _draggingSlot;

        private InventoryManager _inventorySource;
        private int _currentSelectedSlot = 0;

        /// <summary>Trạng thái mở của túi đồ để PlayerCamera biết và tự động thả tự do chuột.</summary>
        public static bool IsBagOpen { get; private set; } = false;

        public const int TOOLBAR_SLOT_COUNT = 4;
        public const int BAG_SLOT_COUNT = 12;
        public const int TOTAL_SLOTS = TOOLBAR_SLOT_COUNT + BAG_SLOT_COUNT; // 16 ô

        /// <summary>
        /// Tìm Instance đã có sẵn trong Scene (tuyệt đối không tự động sinh GameObject bằng code).
        /// </summary>
        public static InventoryUIManager EnsureInstanceInScene()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName.IndexOf("Lobby", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                sceneName.IndexOf("Login", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return null;
            }

            return FindFirstObjectByType<InventoryUIManager>();
        }

        private void Awake()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName.IndexOf("Lobby", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                sceneName.IndexOf("Login", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                gameObject.SetActive(false);
                return;
            }

            EnsureUIStructure();

            // Làm đẹp nền túi đồ cũ nếu chưa có sprite hoặc đang là màu trắng thô
            if (inventoryBagPanel != null)
            {
                var bagImg = inventoryBagPanel.GetComponent<Image>();
                if (bagImg != null)
                {
                    var glassSpr = Resources.Load<Sprite>("UI/spr_panel_glass_neon");
                    if (glassSpr != null)
                    {
                        bagImg.sprite = glassSpr;
                        bagImg.type = Image.Type.Sliced;
                        bagImg.color = new Color(0.9f, 0.95f, 1f, 0.95f);
                    }
                }
                var bagOutline = inventoryBagPanel.GetComponent<Outline>();
                if (bagOutline != null) bagOutline.enabled = false;

                inventoryBagPanel.SetActive(false);
            }

            HideTooltip();
        }

        /// <summary>
        /// Tự động liên kết các Component đã có sẵn trong Hierarchy của Canvas nếu chưa kéo Inspector.
        /// Tuyệt đối KHÔNG tạo mới GameObject hay xóa/ẩn GameObject cũ của người khác.
        /// </summary>
        public void EnsureUIStructure()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName.IndexOf("Lobby", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                sceneName.IndexOf("Login", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return;
            }

            if (rootCanvas == null)
                rootCanvas = GetComponentInParent<Canvas>();

            // Tự động tìm Panel túi đồ nếu chưa gán
            if (inventoryBagPanel == null)
            {
                Transform t = transform.Find("Panel_InventoryGrid");
                if (t == null) t = transform.Find("BagPanel");
                if (t != null) inventoryBagPanel = t.gameObject;
            }

            // Tự động tìm Panel Toolbar nếu chưa gán
            if (toolbarPanel == null)
            {
                Transform t = transform.Find("Panel_Toolbar");
                if (t == null) t = transform.Find("ToolbarPanel");
                if (t != null) toolbarPanel = t.gameObject;
            }

            // Tự động tìm Tooltip Panel nếu chưa gán
            if (tooltipPanel == null)
            {
                Transform t = transform.Find("Panel_ItemTooltip");
                if (t == null) t = transform.Find("TooltipPanel");
                if (t != null) tooltipPanel = t.gameObject;
            }

            // Tự động gom danh sách Slot con nếu chưa gán trong Inspector
            if (slots == null || slots.Length == 0)
            {
                var childSlots = GetComponentsInChildren<InventorySlotUI>(true);
                if (childSlots != null && childSlots.Length > 0)
                {
                    slots = childSlots;
                }
            }

            // Đánh chỉ số slotIndex và gán parent manager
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

            // Tìm ghost kéo thả nếu có sẵn
            if (dragGhostImage == null)
            {
                Transform gt = transform.Find("Inventory_DragGhost");
                if (gt != null) dragGhostImage = gt.GetComponent<Image>();
            }
        }

        public void BindInventory(InventoryManager inv)
        {
            if (_inventorySource != null)
            {
                _inventorySource.OnInventoryChanged -= HandleInventoryChanged;
            }

            _inventorySource = inv;

            EnsureUIStructure();

            if (_inventorySource != null)
            {
                _inventorySource.OnInventoryChanged += HandleInventoryChanged;
                HandleInventoryChanged();
            }
        }

        private void OnDestroy()
        {
            IsBagOpen = false;
            if (_inventorySource != null)
            {
                _inventorySource.OnInventoryChanged -= HandleInventoryChanged;
            }
        }

        private void Update()
        {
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
            if (_inventorySource != null && _inventorySource.Object != null && _inventorySource.Object.IsValid && _inventorySource.SelectedSlotIndex != _currentSelectedSlot)
            {
                SetSelectedSlot(_inventorySource.SelectedSlotIndex);
            }
        }

        private bool _roleAllowsInventory = true;

        public void SetRoleVisibility(bool visible)
        {
            _roleAllowsInventory = visible;
            if (toolbarPanel != null) toolbarPanel.SetActive(visible);
            if (!visible)
            {
                CloseBag();
            }
        }

        public void CloseBag()
        {
            if (inventoryBagPanel != null) inventoryBagPanel.SetActive(false);
            IsBagOpen = false;
            EndDrag();
            HideTooltip();
        }

        public void ToggleBag()
        {
            if (!_roleAllowsInventory) return;
            if (inventoryBagPanel == null) return;

            bool nextActive = !inventoryBagPanel.activeSelf;
            inventoryBagPanel.SetActive(nextActive);
            IsBagOpen = nextActive;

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
                HideTooltip();
            }
        }

        public void SelectSlot(int index)
        {
            SetSelectedSlot(index);

            if (_inventorySource != null)
            {
                _inventorySource.SelectedSlotIndex = index;
            }
        }

        private void SetSelectedSlot(int index)
        {
            _currentSelectedSlot = index;

            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                bool isSelected = (i == index);
                slots[i].SetSelected(isSelected);
            }
        }

        // ─────────────────────────────── Tooltip ───────────────────────────────────────

        public void ShowTooltip(ItemData data, InventoryItem item, Vector3 slotWorldPos)
        {
            if (tooltipPanel == null) return;

            string itemName = data != null ? data.itemName : (!item.IsEmpty ? item.ItemId.ToString() : "");
            if (string.IsNullOrEmpty(itemName))
            {
                HideTooltip();
                return;
            }

            if (tooltipTitleText != null)
                tooltipTitleText.text = itemName;

            if (tooltipTypeText != null)
            {
                if (data != null)
                {
                    string typeStr = data.itemType switch
                    {
                        ItemType.Consumable => "VẬT PHẨM TIÊU HAO",
                        ItemType.Equipment  => "TRANG BỊ BẢO HỘ",
                        ItemType.Key        => "VẬT PHẨM NHIỆM VỤ",
                        ItemType.Weapon     => "VŨ KHÍ",
                        ItemType.Resource   => "NGUYÊN LIỆU",
                        ItemType.Ammo       => "ĐẠN DƯỢC",
                        _                   => "VẬT PHẨM"
                    };
                    tooltipTypeText.text = typeStr;
                }
                else
                {
                    tooltipTypeText.text = "VẬT PHẨM";
                }
            }

            if (tooltipDescText != null)
            {
                tooltipDescText.text = data != null && !string.IsNullOrEmpty(data.description)
                    ? data.description
                    : (item.Amount > 1 ? $"Số lượng: x{item.Amount}" : "Vật phẩm sinh tồn");
            }

            RectTransform ttRect = tooltipPanel.GetComponent<RectTransform>();
            if (ttRect != null && rootCanvas != null)
            {
                Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(null, slotWorldPos);
                RectTransform canvasRect = rootCanvas.GetComponent<RectTransform>();
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out Vector2 localPoint))
                {
                    ttRect.anchoredPosition = new Vector2(localPoint.x - 135f, localPoint.y + 20f);
                }
            }

            tooltipPanel.SetActive(true);
            tooltipPanel.transform.SetAsLastSibling();
        }

        public void HideTooltip()
        {
            if (tooltipPanel != null)
                tooltipPanel.SetActive(false);
        }

        // ─────────────────────────────── Kéo Thả (Drag & Drop) ─────────────────────────

        public void OnSlotBeginDrag(InventorySlotUI slot, Sprite sprite)
        {
            if (slot == null || slot.CurrentItem.IsEmpty) return;

            _draggingSlot = slot;

            if (dragGhostImage != null)
            {
                dragGhostImage.sprite = sprite;
                dragGhostImage.gameObject.SetActive(true);
                dragGhostImage.transform.SetAsLastSibling();
            }
        }

        public void OnSlotDrag(Vector2 screenPosition)
        {
            if (dragGhostImage != null && dragGhostImage.gameObject.activeSelf)
            {
                dragGhostImage.transform.position = screenPosition;
            }
        }

        public void OnSlotEndDrag()
        {
            EndDrag();
        }

        public void EndDrag()
        {
            _draggingSlot = null;
            if (dragGhostImage != null)
            {
                dragGhostImage.gameObject.SetActive(false);
            }
        }

        public void OnSlotDropTarget(InventorySlotUI targetSlot)
        {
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

                _inventorySource.RequestSwapItems(indexA, indexB);
            }

            EndDrag();
        }

        // ─────────────────────────────── Sử dụng vật phẩm ──────────────────────────────

        public void UseItem(int slotIndex)
        {
            if (_inventorySource != null)
            {
                _inventorySource.RequestUseItem(slotIndex);
            }
        }

        // ─────────────────────────────── Data Binding ─────────────────────────────────

        private void HandleInventoryChanged()
        {
            if (_inventorySource == null || slots == null) return;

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

            SetSelectedSlot(_currentSelectedSlot);
        }
    }
}
