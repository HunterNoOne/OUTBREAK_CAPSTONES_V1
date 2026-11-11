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

        // Design System Palette Tokens
        private static readonly Color TokenTextPrimary   = new Color(0.863f, 0.898f, 0.922f, 1.00f); // #DCE5EB
        private static readonly Color TokenTextSecondary = new Color(0.518f, 0.573f, 0.651f, 1.00f); // #8492A6
        private static readonly Color TokenAccentActive  = new Color(0.145f, 0.851f, 0.804f, 1.00f); // #25D9CD
        private static readonly Color TokenBorderDefault = new Color(0.118f, 0.161f, 0.231f, 0.40f); // #1E293B (40%)
        private static readonly Color TokenBorderEmpty   = new Color(0.118f, 0.161f, 0.231f, 0.15f); // #1E293B (15%)

        private bool _isSelected = false;
        private bool _isHovered = false;

        private void Awake()
        {
            EnsureSlotVisualElements();

            // Tự động gán Sprite kính mờ Sci-Fi chuẩn nếu Inspector chưa gán
            if (sprNormal == null) sprNormal = Resources.Load<Sprite>("UI/spr_panel_slot_slate");
            if (sprSelected == null) sprSelected = Resources.Load<Sprite>("UI/spr_panel_slot_cyan");
            if (sprHover == null) sprHover = Resources.Load<Sprite>("UI/spr_panel_slot_orange");

            // Chuyển Outline sang viền mảnh 1px chuẩn Design System
            var outline = GetComponent<Outline>();
            if (outline == null) outline = gameObject.AddComponent<Outline>();
            outline.enabled = true;
            outline.effectDistance = new Vector2(1f, -1f);
            outline.effectColor = TokenBorderEmpty;

            // Ẩn text tên đồ in đè lên icon (tên đồ sẽ hiện rõ ràng ở Tooltip khi hover chuột)
            if (slotNameText != null)
            {
                slotNameText.enabled = false;
            }

            UpdateVisualState();
        }

        /// <summary>
        /// Chuẩn hóa tỷ lệ khung ô 80x80 px, icon 52x52 px lọt lòng (Padding 14px),
        /// phím tắt ở góc trên-trái và số lượng (Stack Count) ở góc dưới-phải.
        /// </summary>
        public void EnsureSlotVisualElements()
        {
            try
            {
                const float SLOT_SIZE = 80f;
                const float ICON_SIZE = 52f;

                // 1. Kích thước Ô Slot (Khung nền): cố định 80x80 px
                RectTransform slotRT = GetComponent<RectTransform>();
                if (slotRT != null)
                {
                    slotRT.sizeDelta = new Vector2(SLOT_SIZE, SLOT_SIZE);
                }

                var le = GetComponent<LayoutElement>();
                if (le != null)
                {
                    le.preferredWidth = SLOT_SIZE;
                    le.preferredHeight = SLOT_SIZE;
                }

                if (slotBgImage == null)
                    slotBgImage = GetComponent<Image>();

                if (slotBgImage != null)
                {
                    slotBgImage.enabled = true;
                    slotBgImage.raycastTarget = true;
                }

                // 2. Icon bên trong (Img_ItemIcon): 52x52 px, Center (0.5, 0.5), Pivot (0.5, 0.5)
                Transform containerT = transform.Find("IconContainer");
                if (containerT != null)
                {
                    RectTransform cr = containerT.GetComponent<RectTransform>();
                    if (cr != null)
                    {
                        cr.anchorMin = new Vector2(0.5f, 0.5f);
                        cr.anchorMax = new Vector2(0.5f, 0.5f);
                        cr.pivot     = new Vector2(0.5f, 0.5f);
                        cr.anchoredPosition = Vector2.zero;
                        cr.sizeDelta = new Vector2(ICON_SIZE, ICON_SIZE);
                    }
                }

                if (slotIcon == null || slotIcon == slotBgImage)
                {
                    Transform iconT = transform.Find("IconContainer/Img_ItemIcon")
                                   ?? transform.Find("Img_ItemIcon")
                                   ?? transform.Find("Icon")
                                   ?? transform.Find("ItemIcon");

                    if (iconT != null)
                    {
                        slotIcon = iconT.GetComponent<Image>();
                    }
                    else
                    {
                        GameObject iconObj = new GameObject("Img_ItemIcon", typeof(RectTransform), typeof(Image));
                        iconObj.transform.SetParent(containerT != null ? containerT : transform, false);
                        slotIcon = iconObj.GetComponent<Image>();
                    }
                }

                if (slotIcon != null && slotIcon != slotBgImage)
                {
                    RectTransform iconRT = slotIcon.GetComponent<RectTransform>();
                    if (iconRT != null)
                    {
                        iconRT.anchorMin = new Vector2(0.5f, 0.5f);
                        iconRT.anchorMax = new Vector2(0.5f, 0.5f);
                        iconRT.pivot     = new Vector2(0.5f, 0.5f);
                        iconRT.anchoredPosition = Vector2.zero;
                        iconRT.sizeDelta = new Vector2(ICON_SIZE, ICON_SIZE);
                    }
                    slotIcon.preserveAspect = true;
                    slotIcon.raycastTarget = false;
                }

                // 3. Text số phím tắt Txt_KeyNumber (Góc TRÊN - TRÁI, cách lề 6px)
                if (slotHotkeyText == null)
                {
                    Transform hkT = transform.Find("Txt_KeyNumber") ?? transform.Find("HotkeyText");
                    if (hkT != null)
                    {
                        slotHotkeyText = hkT.GetComponent<TextMeshProUGUI>();
                    }
                    else if (slotIndex >= 0 && slotIndex < InventoryUIManager.TOOLBAR_SLOT_COUNT)
                    {
                        GameObject hkObj = new GameObject("Txt_KeyNumber", typeof(RectTransform), typeof(TextMeshProUGUI));
                        hkObj.transform.SetParent(transform, false);
                        slotHotkeyText = hkObj.GetComponent<TextMeshProUGUI>();
                    }
                }

                if (slotHotkeyText != null)
                {
                    bool isToolbar = slotIndex >= 0 && slotIndex < InventoryUIManager.TOOLBAR_SLOT_COUNT;
                    slotHotkeyText.gameObject.SetActive(isToolbar);

                    if (isToolbar)
                    {
                        RectTransform hkRT = slotHotkeyText.GetComponent<RectTransform>();
                        if (hkRT != null)
                        {
                            hkRT.anchorMin = new Vector2(0f, 1f);
                            hkRT.anchorMax = new Vector2(0f, 1f);
                            hkRT.pivot     = new Vector2(0f, 1f);
                            hkRT.anchoredPosition = new Vector2(6f, -6f);
                            hkRT.sizeDelta = new Vector2(24f, 24f);
                        }
                        slotHotkeyText.fontSize = 12f;
                        slotHotkeyText.fontStyle = _isSelected ? FontStyles.Bold : FontStyles.Normal;
                        slotHotkeyText.color = _isSelected ? TokenAccentActive : TokenTextSecondary;
                        slotHotkeyText.alignment = TextAlignmentOptions.TopLeft;
                        slotHotkeyText.raycastTarget = false;
                        slotHotkeyText.text = (slotIndex + 1).ToString();
                    }
                }

                // 4. Text số lượng Txt_StackCount (Góc DƯỚI - PHẢI)
                if (slotAmountText == null)
                {
                    Transform amtT = transform.Find("Txt_StackCount") ?? transform.Find("AmountText");
                    if (amtT != null)
                    {
                        slotAmountText = amtT.GetComponent<TextMeshProUGUI>();
                    }
                    else
                    {
                        GameObject amtObj = new GameObject("Txt_StackCount", typeof(RectTransform), typeof(TextMeshProUGUI));
                        amtObj.transform.SetParent(transform, false);
                        slotAmountText = amtObj.GetComponent<TextMeshProUGUI>();
                    }
                }

                if (slotAmountText != null)
                {
                    RectTransform amtRT = slotAmountText.GetComponent<RectTransform>();
                    if (amtRT != null)
                    {
                        amtRT.anchorMin = new Vector2(1f, 0f);
                        amtRT.anchorMax = new Vector2(1f, 0f);
                        amtRT.pivot     = new Vector2(1f, 0f);
                        amtRT.anchoredPosition = new Vector2(-6f, 6f);
                        amtRT.sizeDelta = new Vector2(44f, 22f);
                    }
                    slotAmountText.fontSize = 12f;
                    slotAmountText.fontStyle = FontStyles.Bold;
                    slotAmountText.color = TokenTextPrimary;
                    slotAmountText.alignment = TextAlignmentOptions.BottomRight;
                    slotAmountText.raycastTarget = false;

                    // Tạo bóng đổ/viền chữ an toàn không bao giờ ném NullReferenceException
                    var shadow = slotAmountText.GetComponent<Shadow>();
                    if (shadow == null)
                    {
                        shadow = slotAmountText.gameObject.AddComponent<Shadow>();
                    }
                    if (shadow != null)
                    {
                        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
                        shadow.effectDistance = new Vector2(1.2f, -1.2f);
                        shadow.useGraphicAlpha = true;
                    }

                    // Thử áp dụng outline TMP an toàn nếu fontMaterial đã sẵn sàng
                    try
                    {
                        if (slotAmountText.fontSharedMaterial != null)
                        {
                            slotAmountText.outlineWidth = 0.25f;
                            slotAmountText.outlineColor = new Color32(0, 0, 0, 230);
                        }
                    }
                    catch
                    {
                        // Bỏ qua nếu TMP Material chưa khởi tạo xong ở frame đầu
                    }
                }

                // Đảm bảo các graphic con không cản raycast
                var allGraphics = GetComponentsInChildren<Graphic>(true);
                foreach (var g in allGraphics)
                {
                    if (g != null && g != slotBgImage)
                    {
                        g.raycastTarget = false;
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[InventorySlotUI] EnsureSlotVisualElements error on {gameObject.name}: {ex.Message}");
            }
        }

        public void Setup(InventoryItem item)
        {
            SetupWithData(item, null);
        }

        public void SetupWithData(InventoryItem item, ItemData data)
        {
            _currentItem = item;
            _currentData = data;

            EnsureSlotVisualElements();

            if (item.IsEmpty)
            {
                if (slotIcon != null && slotIcon != slotBgImage)
                {
                    slotIcon.sprite = null;
                    slotIcon.enabled = false;
                }
                if (slotAmountText != null)
                {
                    slotAmountText.text = "";
                    slotAmountText.gameObject.SetActive(false);
                }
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
                    slotIcon.preserveAspect = true;
                }
                else if (slotBgImage != null)
                {
                    // Slot cũ dùng chung Image nền/icon: luôn thay sprite để không giữ icon vật phẩm trước.
                    slotBgImage.sprite = data != null && data.icon != null
                        ? data.icon : sprNormal;
                }

                if (slotAmountText != null)
                {
                    slotAmountText.gameObject.SetActive(true);
                    slotAmountText.text = item.Amount > 0 ? $"x{item.Amount}" : "";
                }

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
            bool isEmpty = _currentItem.IsEmpty;

            if (slotBgImage != null)
            {
                slotBgImage.enabled = true;
                slotBgImage.raycastTarget = true;

                bool canChangeBgSprite = (slotIcon != null && slotIcon != slotBgImage) || isEmpty;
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

                // Áp dụng độ trong suốt theo chuẩn Design System:
                // - Ô trống: nền Alpha 40% (tránh chói mắt 12 ô)
                // - Ô có đồ hoặc đang chọn: nền Alpha 75% - 90%
                float targetAlpha = _isSelected ? 0.92f : (_isHovered ? 0.85f : (isEmpty ? 0.42f : 0.75f));
                slotBgImage.color = new Color(1f, 1f, 1f, targetAlpha);
            }

            // Cập nhật viền mảnh 1px chuẩn Design System
            var outline = GetComponent<Outline>();
            if (outline != null)
            {
                outline.enabled = true;
                outline.effectDistance = new Vector2(1f, -1f);
                if (_isSelected)
                    outline.effectColor = TokenAccentActive; // #25D9CD (100%)
                else if (_isHovered)
                    outline.effectColor = new Color(0.145f, 0.851f, 0.804f, 0.65f);
                else if (!isEmpty)
                    outline.effectColor = TokenBorderDefault; // #1E293B (40%)
                else
                    outline.effectColor = TokenBorderEmpty;   // #1E293B (15%)
            }

            // Cập nhật màu số phím tắt (1-4) trên Hotbar: #25D9CD khi chọn, #8492A6 khi không chọn
            if (slotHotkeyText != null && slotIndex >= 0 && slotIndex < InventoryUIManager.TOOLBAR_SLOT_COUNT)
            {
                slotHotkeyText.color = _isSelected ? TokenAccentActive : TokenTextSecondary;
                slotHotkeyText.fontStyle = _isSelected ? FontStyles.Bold : FontStyles.Normal;
            }

            if (selectionHighlight != null)
            {
                selectionHighlight.gameObject.SetActive(_isSelected);
                selectionHighlight.color = TokenAccentActive;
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

            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool isShift = kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);

            // 1. Shift + Click hoặc Double Click chuột trái: Di chuyển nhanh (Quick Move)
            if (isShift || eventData.clickCount >= 2)
            {
                if (!_currentItem.IsEmpty)
                {
                    parentUIManager.QuickMoveItem(slotIndex);
                    return;
                }
            }

            // 2. Click chuột trái: Chọn slot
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
            // 3. Click chuột phải:
            else if (eventData.button == PointerEventData.InputButton.Right)
            {
                if (!_currentItem.IsEmpty)
                {
                    // Nếu là ô trong túi (Bag 4-15), chuột phải tự động đưa lên Toolbar nếu không phải đồ tiêu hao tức thì
                    if (slotIndex >= InventoryUIManager.TOOLBAR_SLOT_COUNT && _currentData != null && _currentData.actionType != ItemActionType.Consumable)
                    {
                        parentUIManager.QuickMoveItem(slotIndex);
                    }
                    else
                    {
                        // Dùng vật phẩm
                        parentUIManager.UseItem(slotIndex);
                    }
                }
            }
        }
    }
}
