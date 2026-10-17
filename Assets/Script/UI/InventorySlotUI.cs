using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Outbreak.Inventory;

namespace Outbreak.UI
{
    /// <summary>
    /// Hiển thị 1 ô đồ trong Inventory theo phong cách Sci-Fi Glassmorphism.
    /// Hỗ trợ kéo thả (Drag & Drop), chọn slot, click/chuột phải dùng đồ và tooltip khi hover.
    /// </summary>
    public class InventorySlotUI : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler,
        IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("Slot Identity")]
        public int slotIndex = -1;
        [HideInInspector] public InventoryUIManager parentUIManager;

        [Header("UI Elements")]
        public Image slotIcon;
        public TextMeshProUGUI slotAmountText;
        public TextMeshProUGUI slotNameText;
        public TextMeshProUGUI slotHotkeyText;

        [Header("Visual Feedback")]
        public Image slotBgImage;
        [Tooltip("Viền phát sáng khi ô đang được chọn")]
        public Image selectionHighlight;

        [Header("State Sprites")]
        public Sprite sprNormal;
        public Sprite sprSelected;
        public Sprite sprHover;

        private InventoryItem _currentItem;
        public InventoryItem CurrentItem => _currentItem;

        private ItemData _currentData;
        public ItemData CurrentData => _currentData;

        private bool _isSelected = false;
        private bool _isHovered = false;

        private void Awake()
        {
            if (slotBgImage == null)
                slotBgImage = GetComponent<Image>();

            // Nếu slotIcon chưa gán hoặc trùng với slotBgImage (cấu trúc slot cũ của Scene), tìm Icon con
            if (slotIcon == null || slotIcon == slotBgImage)
            {
                Transform iconT = transform.Find("Icon");
                if (iconT != null)
                {
                    slotIcon = iconT.GetComponent<Image>();
                }
            }

            // Đảm bảo nền ô luôn bật và luôn nhận Raycast để sự kiện OnDrop hoạt động
            if (slotBgImage != null)
            {
                slotBgImage.enabled = true;
                slotBgImage.raycastTarget = true;
            }

            // Icon con không được cản raycast
            if (slotIcon != null)
            {
                slotIcon.preserveAspect = true;
                slotIcon.raycastTarget = false;
            }

            // Tự động gán Sprite kính mờ Sci-Fi chuẩn nếu Inspector chưa gán
            if (sprNormal == null) sprNormal = Resources.Load<Sprite>("UI/spr_panel_slot_slate");
            if (sprSelected == null) sprSelected = Resources.Load<Sprite>("UI/spr_panel_slot_cyan");
            if (sprHover == null) sprHover = Resources.Load<Sprite>("UI/spr_panel_slot_orange");

            // Tắt viền outline đen thô cũ nếu có
            var outline = GetComponent<Outline>();
            if (outline != null) outline.enabled = false;

            // Ẩn text tên đồ in đè lên icon (tên đồ sẽ hiện rõ ràng ở Tooltip khi hover chuột)
            if (slotNameText != null)
            {
                slotNameText.enabled = false;
            }

            UpdateVisualState();
        }

        public void Setup(InventoryItem item)
        {
            SetupWithData(item, null);
        }

        public void SetupWithData(InventoryItem item, ItemData data)
        {
            _currentItem = item;
            _currentData = data;

            // Luôn giữ nền ô hoạt động để nhận raycast khi thả đồ vào ô trống
            if (slotBgImage != null)
            {
                slotBgImage.enabled = true;
                slotBgImage.raycastTarget = true;
            }

            if (item.IsEmpty)
            {
                if (slotIcon != null && slotIcon != slotBgImage)
                {
                    slotIcon.sprite = null;
                    slotIcon.enabled = false;
                }
                if (slotAmountText != null) slotAmountText.text = "";
                if (slotNameText != null) slotNameText.text = "";
            }
            else
            {
                if (slotIcon != null && slotIcon != slotBgImage)
                {
                    bool hasIcon = data != null && data.icon != null;
                    slotIcon.sprite = hasIcon ? data.icon : null;
                    slotIcon.enabled = hasIcon;
                    slotIcon.color = Color.white;
                }
                else if (slotBgImage != null)
                {
                    // Slot cũ dùng chung Image nền/icon: luôn thay sprite để không giữ icon vật phẩm trước.
                    slotBgImage.sprite = data != null && data.icon != null
                        ? data.icon : sprNormal;
                }

                if (slotAmountText != null)
                    slotAmountText.text = item.Amount > 1 ? $"x{item.Amount}" : "";
                if (slotNameText != null)
                    slotNameText.text = data != null ? data.itemName : item.ItemId.ToString();
            }

            UpdateVisualState();
        }

        public void SetSelected(bool selected)
        {
            _isSelected = selected;
            UpdateVisualState();
        }

        public void SetHovered(bool hovered)
        {
            _isHovered = hovered;
            UpdateVisualState();
        }

        public void UpdateVisualState()
        {
            if (slotBgImage != null)
            {
                slotBgImage.enabled = true;
                slotBgImage.raycastTarget = true;

                bool canChangeBgSprite = (slotIcon != null && slotIcon != slotBgImage) || _currentItem.IsEmpty;
                if (canChangeBgSprite)
                {
                    if (_isSelected)
                    {
                        if (sprSelected != null) slotBgImage.sprite = sprSelected;
                    }
                    else if (_isHovered)
                    {
                        if (sprHover != null) slotBgImage.sprite = sprHover;
                    }
                    else
                    {
                        if (sprNormal != null) slotBgImage.sprite = sprNormal;
                    }
                }
                slotBgImage.color = Color.white;
            }

            if (selectionHighlight != null)
            {
                selectionHighlight.gameObject.SetActive(_isSelected);
            }
        }

        // ─────────────────────────────── Hover & Tooltip ───────────────────────────────

        public void OnPointerEnter(PointerEventData eventData)
        {
            SetHovered(true);

            if (parentUIManager != null && !_currentItem.IsEmpty)
            {
                parentUIManager.ShowTooltip(_currentData, _currentItem, transform.position);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            SetHovered(false);

            if (parentUIManager != null)
            {
                parentUIManager.HideTooltip();
            }
        }

        // ─────────────────────────────── Kéo Thả (Drag & Drop) ─────────────────────────

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_currentItem.IsEmpty) return;

            if (parentUIManager != null)
            {
                parentUIManager.HideTooltip();
                Sprite dragSprite = slotIcon != null && slotIcon.enabled ? slotIcon.sprite : null;
                parentUIManager.OnSlotBeginDrag(this, dragSprite);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_currentItem.IsEmpty) return;

            if (parentUIManager != null)
            {
                parentUIManager.OnSlotDrag(eventData.position);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (parentUIManager != null)
            {
                parentUIManager.OnSlotEndDrag();
            }
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (parentUIManager != null)
            {
                parentUIManager.OnSlotDropTarget(this);
            }
        }

        // ─────────────────────────────── Click / Sử dụng ───────────────────────────────

        public void OnPointerClick(PointerEventData eventData)
        {
            if (parentUIManager == null) return;

            if (eventData.button == PointerEventData.InputButton.Left)
            {
                // Bản công thức hoàn chỉnh là tài liệu: click trái để đọc ngay.
                if (!_currentItem.IsEmpty
                    && string.Equals(_currentItem.ItemId.ToString(),
                        Outbreak.Game.Mg4FormulaItems.Complete, System.StringComparison.OrdinalIgnoreCase))
                    parentUIManager.UseItem(slotIndex);
                else
                    parentUIManager.SelectSlot(slotIndex);
            }
            else if (eventData.button == PointerEventData.InputButton.Right)
            {
                // Chuột phải: Dùng vật phẩm
                parentUIManager.UseItem(slotIndex);
            }
        }
    }
}
