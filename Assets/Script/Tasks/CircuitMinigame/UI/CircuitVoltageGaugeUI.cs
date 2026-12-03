using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.CircuitMinigame
{
    public class CircuitVoltageGaugeUI : MonoBehaviour
    {
        [Header("Voltage Values")]
        public int currentVoltage = 0;
        public int targetVoltage = 15;
        public int maxMeterVoltage = 50;

        [Header("Spider-Man Style Digital Displays")]
        public TextMeshProUGUI voltageHeaderValueText;
        public TextMeshProUGUI targetHeaderValueText;
        public Image[] ledSegments = new Image[5];
        public TextMeshProUGUI ledStatusText;

        [Header("Legacy UI Components (Optional Backwards-Compatibility)")]
        public Slider voltageSlider;
        public Image voltageFillImage;
        public RectTransform targetMarkerLine;
        public RectTransform needlePointer;
        public Image statusLedIndicator;
        public TextMeshProUGUI currentVoltageText;
        public TextMeshProUGUI targetVoltageText;
        public TextMeshProUGUI statusMessageText;

        [Header("Color Palette (Spider-Man Sci-Fi)")]
        public Color matchedGreenColor = new Color(0.0f, 1.0f, 0.65f, 1f);
        public Color mismatchRedColor = new Color(1.0f, 0.22f, 0.25f, 1f);
        public Color offlineGrayColor = new Color(0.20f, 0.32f, 0.42f, 0.6f);
        public Color ledDimOffColor = new Color(0.08f, 0.16f, 0.22f, 0.85f);

        private float _displayedVoltage = 0f;
        private float _pulseTimer = 0f;

        private void Update()
        {
            if (Mathf.Abs(_displayedVoltage - currentVoltage) > 0.05f)
            {
                _displayedVoltage = Mathf.MoveTowards(_displayedVoltage, currentVoltage, 120f * Time.unscaledDeltaTime);
                UpdateLegacySlider(_displayedVoltage);
            }

            if (ledSegments != null && ledSegments.Length > 0 && currentVoltage == targetVoltage && currentVoltage > 0)
            {
                _pulseTimer += Time.unscaledDeltaTime * 4f;
                float alpha = 0.8f + Mathf.Sin(_pulseTimer) * 0.2f;
                Color c = matchedGreenColor;
                c.a = alpha;
                for (int i = 0; i < ledSegments.Length; i++)
                {
                    if (ledSegments[i] != null) ledSegments[i].color = c;
                }
            }
        }

        public void SetTargetVoltage(int target, int maxMeter = 50)
        {
            targetVoltage = target;
            maxMeterVoltage = Mathf.Max(maxMeter, target + 10);

            if (targetHeaderValueText != null)
            {
                targetHeaderValueText.text = $"{targetVoltage}";
            }

            if (targetVoltageText != null)
            {
                targetVoltageText.text = $"TARGET: <color=#00FFA3>{targetVoltage} V</color>";
            }

            UpdateLegacyTargetMarker();
        }

        public void UpdateGauge(CircuitEvaluationResult result)
        {
            currentVoltage = result.IsConnected ? result.CurrentVoltage : 0;

            if (voltageHeaderValueText != null)
            {
                voltageHeaderValueText.text = result.IsConnected ? $"{currentVoltage}" : "0";
            }
            if (currentVoltageText != null)
            {
                currentVoltageText.text = result.IsConnected ? $"{currentVoltage} V" : "0 V";
            }

            if (!result.IsConnected)
            {
                SetLedsState(offlineGrayColor, false);
                if (ledStatusText != null)
                {
                    ledStatusText.text = "CIRCUIT OFFLINE";
                    ledStatusText.color = offlineGrayColor;
                }
                if (voltageHeaderValueText != null) voltageHeaderValueText.color = offlineGrayColor;
                if (statusMessageText != null)
                {
                    statusMessageText.text = "CIRCUIT NOT CONNECTED TO TARGET";
                    statusMessageText.color = offlineGrayColor;
                }
            }
            else if (result.State == CircuitState.Completed)
            {
                SetLedsState(matchedGreenColor, true);
                if (ledStatusText != null)
                {
                    ledStatusText.text = "CIRCUIT COMPLETE";
                    ledStatusText.color = matchedGreenColor;
                }
                if (voltageHeaderValueText != null) voltageHeaderValueText.color = matchedGreenColor;
                if (statusMessageText != null)
                {
                    statusMessageText.text = "VOLTAGE PERFECTLY BALANCED!";
                    statusMessageText.color = matchedGreenColor;
                }
            }
            else
            {
                SetLedsState(mismatchRedColor, true);
                if (ledStatusText != null)
                {
                    ledStatusText.text = "INCORRECT VOLTAGE";
                    ledStatusText.color = mismatchRedColor;
                }
                if (voltageHeaderValueText != null) voltageHeaderValueText.color = mismatchRedColor;
                if (statusMessageText != null)
                {
                    int diff = currentVoltage - targetVoltage;
                    string sign = diff > 0 ? $"+{diff}V" : $"{diff}V";
                    statusMessageText.text = $"VOLTAGE MISMATCH ({sign}): NEED EXACT {targetVoltage}V";
                    statusMessageText.color = mismatchRedColor;
                }
            }

            UpdateLegacySlider(_displayedVoltage);
        }

        private void SetLedsState(Color color, bool active)
        {
            if (ledSegments == null) return;
            for (int i = 0; i < ledSegments.Length; i++)
            {
                if (ledSegments[i] == null) continue;
                ledSegments[i].color = active ? color : ledDimOffColor;
            }
        }

        private void UpdateLegacyTargetMarker()
        {
            if (targetMarkerLine == null || maxMeterVoltage <= 0) return;
            float ratio = Mathf.Clamp01((float)targetVoltage / maxMeterVoltage);
            RectTransform parentRt = targetMarkerLine.parent as RectTransform;
            if (parentRt != null)
            {
                float width = parentRt.rect.width;
                Vector2 pos = targetMarkerLine.anchoredPosition;
                pos.x = (ratio - 0.5f) * width;
                targetMarkerLine.anchoredPosition = pos;
            }
        }

        private void UpdateLegacySlider(float val)
        {
            float fillRatio = maxMeterVoltage > 0 ? Mathf.Clamp01(val / maxMeterVoltage) : 0f;
            if (voltageSlider != null) voltageSlider.value = fillRatio;
        }
    }
}
