using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Outbreak.Inventory;

namespace Outbreak.UI
{
    /// <summary>
    /// Hiển thị 1 ô đồ trong Inventory.
    /// Hỗ trợ kéo thả (Drag & Drop) để sắp xếp vị trí đồ và click/chuột phải để sử dụng vật phẩm.
    /// </summary>
    public class InventorySlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler
    {
        [Header("Slot Identity")]
        public int slotIndex = -1;
        [HideInInspector] public InventoryUIManager parentUIManager;

        [Header("UI Elements")]
        public Image slotIcon;
        public TextMeshProUGUI slotAmountText;
        public TextMeshProUGUI slotNameText;

        [Tooltip("Overlay tô đen khi ô đang được chọn (SelectionHighlight child)")]
        public Image selectionHighlight;

        private InventoryItem _currentItem;
        public InventoryItem CurrentItem => _currentItem;

        private static readonly Color _selectedBg = new Color(0f, 0f, 0f, 0.55f);

        public void Setup(InventoryItem item)
        {
            _currentItem = item;

            if (item.IsEmpty)
            {
                if (slotIcon != null)
                {
                    slotIcon.sprite = null;
                    slotIcon.enabled = false;
                }
                if (slotAmountText != null) slotAmountText.text = "";
                if (slotNameText != null) slotNameText.text = "";
            }
            else
            {
                if (slotIcon != null)
                    slotIcon.enabled = true;

                if (slotAmountText != null)
                    slotAmountText.text = item.Amount > 1 ? $"x{item.Amount}" : "";
                if (slotNameText != null)
                    slotNameText.text = item.ItemId.ToString();
            }
        }

        public void SetSelected(bool selected)
        {
            if (selectionHighlight != null)
            {
                selectionHighlight.gameObject.SetActive(selected);
            }
            else
            {
                var bg = GetComponent<Image>();
                if (bg != null)
                    bg.color = selected ? _selectedBg : Color.white;
            }
        }

        public void SetupWithData(InventoryItem item, ItemData data)
        {
            Setup(item);

            if (!item.IsEmpty && data != null)
            {
                if (slotIcon != null && data.icon != null)
                {
                    slotIcon.sprite = data.icon;
                    slotIcon.enabled = true;
                }
                if (slotNameText != null)
                    slotNameText.text = data.itemName;
            }
        }

        // ─────────────────────────────── Kéo Thả (Drag & Drop) ─────────────────────────

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_currentItem.IsEmpty) return;

            if (parentUIManager != null)
            {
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
                // Chọn ô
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
