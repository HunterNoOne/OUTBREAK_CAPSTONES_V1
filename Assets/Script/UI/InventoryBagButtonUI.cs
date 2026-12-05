using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.UI
{
    public sealed class InventoryBagButtonUI : MonoBehaviour
    {
        [SerializeField] private InventoryUIManager inventoryUI;
        [SerializeField] private Button button;
        [SerializeField] private Image iconImage;
        [SerializeField] private Image borderImage;
        [SerializeField] private TextMeshProUGUI keybindText;
        [SerializeField] private TextMeshProUGUI countText;
        [SerializeField] private Color normalBorderColor = new Color(0.22f, 0.74f, 0.97f, 0.45f);
        [SerializeField] private Color activeBorderColor = new Color(0f, 0.95f, 0.65f, 1f);

        private void Awake()
        {
            if (keybindText != null)
            {
                keybindText.text = "B";
            }

            if (button != null)
            {
                button.onClick.AddListener(HandleClick);
            }
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClick);
            }
        }

        public void RefreshState(bool isBagOpen, int usedBagSlots, int totalBagSlots)
        {
            if (countText != null)
            {
                countText.text = $"{usedBagSlots}/{totalBagSlots}";
            }

            if (borderImage != null)
            {
                borderImage.color = isBagOpen ? activeBorderColor : normalBorderColor;
            }
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible)
            {
                gameObject.SetActive(visible);
            }
        }

        private void HandleClick()
        {
            inventoryUI?.ToggleBag();
        }
    }
}
