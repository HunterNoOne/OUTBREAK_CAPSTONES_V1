using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.Inventory;

namespace Outbreak.UI
{
    /// <summary>
    /// Hiển thị 1 ô đồ trong Inventory.
    /// Hỗ trợ highlight khi được chọn và load icon từ ItemDatabase.
    /// </summary>
    public class InventorySlotUI : MonoBehaviour
    {
        public Image slotIcon;
        public TextMeshProUGUI slotAmountText;
        public TextMeshProUGUI slotNameText;

        [Tooltip("Overlay tô đen khi ô đang được chọn (SelectionHighlight child)")]
        public Image selectionHighlight;

        // Màu nền khi được chọn
        private static readonly Color _selectedBg = new Color(0f, 0f, 0f, 0.55f);

        public void Setup(InventoryItem item)
        {
            if (item.IsEmpty)
            {
                if (slotIcon != null)
                {
                    slotIcon.sprite  = null;
                    slotIcon.enabled = false;
                }
                if (slotAmountText != null) slotAmountText.text = "";
                if (slotNameText != null)   slotNameText.text   = "";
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

        /// <summary>
        /// Gọi từ InventoryUIManager khi người chơi chọn ô này (phím 1-4).
        /// </summary>
        public void SetSelected(bool selected)
        {
            if (selectionHighlight != null)
            {
                selectionHighlight.gameObject.SetActive(selected);
            }
            else
            {
                // Fallback: đổi màu nền Image của chính slot
                var bg = GetComponent<Image>();
                if (bg != null)
                    bg.color = selected ? _selectedBg : Color.white;
            }
        }

        /// <summary>
        /// Gọi sau khi ItemDatabase có sẵn để load đúng icon và name.
        /// </summary>
        public void SetupWithData(InventoryItem item, ItemData data)
        {
            Setup(item);

            if (!item.IsEmpty && data != null)
            {
                if (slotIcon != null && data.icon != null)
                {
                    slotIcon.sprite  = data.icon;
                    slotIcon.enabled = true;
                }
                if (slotNameText != null)
                    slotNameText.text = data.itemName;
            }
        }
    }
}
