using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public class VoltageSwitch : MonoBehaviour
    {
        [Header("Switch Data")]
        [Tooltip("Giá trị điện áp đóng góp (có thể âm hoặc dương)")]
        public int voltageValue = 50;

        [Tooltip("Trạng thái bật / tắt")]
        public bool isOn = false;

        [Tooltip("Tên nhãn cầu dao")]
        public string switchLabel = "MẠCH 1";

        [Header("Visual Components")]
        public Button button;
        public Image backgroundImage;
        public Image statusLed;
        public Image leverHandle;
        public Text valueText;
        public Text labelText;
        public TextMeshProUGUI valueTmp;
        public TextMeshProUGUI labelTmp;

        [Header("Colors")]
        public Color onLedColor = new Color(0.15f, 1f, 0.35f, 1f);     // Xanh neon ON
        public Color offLedColor = new Color(0.35f, 0.2f, 0.2f, 1f);    // Đỏ tối OFF
        public Color onBgColor = new Color(0.12f, 0.24f, 0.18f, 1f);     // Nền hơi xanh
        public Color offBgColor = new Color(0.12f, 0.15f, 0.18f, 1f);    // Nền xám kim loại

        public System.Action<VoltageSwitch> OnToggled;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null)
            {
                button.onClick.RemoveListener(Toggle);
                button.onClick.AddListener(Toggle);
            }
            EnsureVisuals();
            UpdateVisual();
        }

        private void OnValidate()
        {
            EnsureVisuals();
            UpdateVisual();
        }

        public void EnsureVisuals()
        {
            if (backgroundImage == null) backgroundImage = GetComponent<Image>();
            if (button == null) button = GetComponent<Button>();

            // Tìm hoặc gán Text / TMP
            if (valueTmp == null)
            {
                var tmp = transform.Find("ValueText")?.GetComponent<TextMeshProUGUI>();
                if (tmp != null) valueTmp = tmp;
            }
            if (labelTmp == null)
            {
                var tmp = transform.Find("LabelText")?.GetComponent<TextMeshProUGUI>();
                if (tmp != null) labelTmp = tmp;
            }

            if (valueText == null)
            {
                var txt = transform.Find("ValueText")?.GetComponent<Text>();
                if (txt != null) valueText = txt;
            }
            if (labelText == null)
            {
                var txt = transform.Find("LabelText")?.GetComponent<Text>();
                if (txt != null) labelText = txt;
            }

            if (statusLed == null)
            {
                var led = transform.Find("StatusLED")?.GetComponent<Image>();
                if (led != null) statusLed = led;
            }

            if (leverHandle == null)
            {
                var lever = transform.Find("LeverHandle")?.GetComponent<Image>();
                if (lever != null) leverHandle = lever;
            }
        }

        public void SetVoltageValue(int value, string label = null)
        {
            voltageValue = value;
            if (!string.IsNullOrEmpty(label))
            {
                switchLabel = label;
            }
            UpdateVisual();
        }

        public void SetState(bool state, bool triggerCallback = true)
        {
            isOn = state;
            UpdateVisual();
            if (triggerCallback)
            {
                OnToggled?.Invoke(this);
            }
        }

        public void Toggle()
        {
            SetState(!isOn, true);
        }

        public void SetInteractable(bool interactable)
        {
            if (button != null)
            {
                button.interactable = interactable;
            }
        }

        public void UpdateVisual()
        {
            // Cập nhật nhãn tên
            string nameStr = string.IsNullOrEmpty(switchLabel) ? "CẦU DAO" : switchLabel;
            if (labelTmp != null) labelTmp.text = nameStr;
            else if (labelText != null) labelText.text = nameStr;

            // Cập nhật giá trị volt (+50V hoặc -20V)
            string sign = voltageValue >= 0 ? "+" : "";
            string valStr = $"{sign}{voltageValue}V";
            Color valColor = voltageValue >= 0 ? new Color(0.4f, 0.9f, 1f, 1f) : new Color(1f, 0.6f, 0.2f, 1f);

            if (valueTmp != null)
            {
                valueTmp.text = valStr;
                valueTmp.color = valColor;
            }
            else if (valueText != null)
            {
                valueText.text = valStr;
                valueText.color = valColor;
            }

            // Đèn LED trạng thái
            if (statusLed != null)
            {
                statusLed.color = isOn ? onLedColor : offLedColor;
            }

            // Nền nút
            if (backgroundImage != null)
            {
                backgroundImage.color = isOn ? onBgColor : offBgColor;
            }

            // Cần gạt / Thanh trượt trạng thái nếu có
            if (leverHandle != null)
            {
                leverHandle.color = isOn ? onLedColor : new Color(0.6f, 0.6f, 0.65f, 1f);
                RectTransform rt = leverHandle.rectTransform;
                if (rt != null)
                {
                    // Di chuyển nhẹ cần gạt khi bật / tắt
                    Vector2 pos = rt.anchoredPosition;
                    pos.x = isOn ? 14f : -14f;
                    rt.anchoredPosition = pos;
                }
            }
        }
    }
}
