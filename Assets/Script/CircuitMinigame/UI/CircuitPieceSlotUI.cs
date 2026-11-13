using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.CircuitMinigame
{
    /// <summary>
    /// Điều khiển một ô linh kiện trong Khay Ghép Mảnh phong cách Marvel's Spider-Man:
    /// - Hiển thị hình ảnh thu nhỏ của mảnh ghép (Straight, Corner, Modifier +3V).
    /// - Hiển thị số lượng khả dụng (x2, x1, x0).
    /// - Khung sáng neon khi được chọn (Selected).
    /// </summary>
    public class CircuitPieceSlotUI : MonoBehaviour
    {
        public int slotIndex;
        public CircuitPieceInventoryItem pieceItem;
        public int currentCount;

        [Header("UI Elements")]
        public Image slotBackground;
        public Image pieceWireImage;
        public Image modifierDialImage;
        public TextMeshProUGUI modifierText;
        public TextMeshProUGUI countText;
        public GameObject selectionHighlight;
        public Button clickButton;

        public event Action<int> OnSlotClicked;

        private void Awake()
        {
            if (clickButton == null) clickButton = GetComponent<Button>();
            if (clickButton != null)
            {
                clickButton.onClick.AddListener(HandleClicked);
            }
        }

        private void HandleClicked()
        {
            if (currentCount <= 0) return;
            OnSlotClicked?.Invoke(slotIndex);
        }

        public void Configure(int index, CircuitPieceInventoryItem item, int count, bool isSelected)
        {
            slotIndex = index;
            pieceItem = item;
            currentCount = count;

            // Hình dáng dây dẫn mẫu
            byte samplePorts = item.pieceType switch
            {
                CellType.Straight => (byte)(CircuitBitmask.PORT_LEFT | CircuitBitmask.PORT_RIGHT),
                CellType.Corner => (byte)(CircuitBitmask.PORT_RIGHT | CircuitBitmask.PORT_DOWN),
                CellType.TJunction => (byte)(CircuitBitmask.PORT_UP | CircuitBitmask.PORT_RIGHT | CircuitBitmask.PORT_DOWN),
                CellType.Cross => CircuitBitmask.PORT_ALL,
                CellType.VoltageModifier => (byte)(CircuitBitmask.PORT_LEFT | CircuitBitmask.PORT_RIGHT),
                _ => (byte)(CircuitBitmask.PORT_LEFT | CircuitBitmask.PORT_RIGHT)
            };

            if (pieceWireImage != null)
            {
                pieceWireImage.sprite = CircuitProceduralTextures.GetWireSpriteForPorts(samplePorts);
                pieceWireImage.color = count > 0 ? new Color(0.0f, 1.0f, 0.65f, 1f) : new Color(0.2f, 0.35f, 0.45f, 0.5f);
            }

            // Nút điều áp (nếu là VoltageModifier)
            if (item.pieceType == CellType.VoltageModifier)
            {
                if (modifierDialImage != null)
                {
                    modifierDialImage.gameObject.SetActive(true);
                    modifierDialImage.sprite = CircuitProceduralTextures.GetModifierDial();
                }
                if (modifierText != null)
                {
                    modifierText.gameObject.SetActive(true);
                    string sign = item.voltageDelta > 0 ? "+" : "";
                    modifierText.text = $"{sign}{item.voltageDelta}";
                }
            }
            else
            {
                if (modifierDialImage != null) modifierDialImage.gameObject.SetActive(false);
                if (modifierText != null) modifierText.gameObject.SetActive(false);
            }

            UpdateCount(count, isSelected);
        }

        public void UpdateCount(int count, bool isSelected)
        {
            currentCount = count;

            if (countText != null)
            {
                countText.text = $"x{count}";
                countText.color = count > 0 ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.6f);
            }

            if (clickButton != null)
            {
                clickButton.interactable = count > 0;
            }

            SetSelected(isSelected && count > 0);
        }

        public void SetSelected(bool selected)
        {
            if (selectionHighlight != null)
            {
                selectionHighlight.SetActive(selected);
            }
        }
    }
}
