using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public class Stage2_Voltage : MonoBehaviour
    {
        public static Stage2_Voltage Instance { get; private set; }

        [Header("Voltage Settings")]
        [Tooltip("Điện áp mục tiêu chuẩn (mặc định 220V)")]
        public int targetVoltage = 220;

        [Tooltip("Điện áp tối đa của thang đo (ví dụ 320V)")]
        public int maxMeterVoltage = 320;

        [Tooltip("Thời gian cần giữ điện áp 220V ổn định để chiến thắng (giây)")]
        public float stabilizeDuration = 1.2f;

        [Tooltip("Tự động ngẫu nhiên hóa bộ số khi bật bảng")]
        public bool autoRandomizeOnEnable = true;

        [Header("Runtime State")]
        public int currentVoltage = 0;
        public bool isSolved = false;

        [Header("Switches")]
        public VoltageSwitch[] switches;

        [Header("UI Display Components")]
        public Slider voltageMeterSlider;
        public Image voltageMeterFill;
        public RectTransform targetMarkerLine;
        public RectTransform needlePointer; // Mũi tên con trỏ chỉ vạch đo
        public Slider stabilizeSlider;
        public Image statusLedIndicator;

        [Header("Text Displays")]
        public Text currentVoltageText;
        public TextMeshProUGUI currentVoltageTmp;
        public Text targetVoltageText;
        public TextMeshProUGUI targetVoltageTmp;
        public Text statusMessageText;
        public TextMeshProUGUI statusMessageTmp;
        public Text stabilizeCountdownText;
        public TextMeshProUGUI stabilizeCountdownTmp;

        [Header("Visual Colors")]
        public Color normalUnderColor = new Color(0.961f, 0.620f, 0.043f, 1f);   // #F59E0B Amber (< 220V)
        public Color balancedGreenColor = new Color(0.063f, 0.725f, 0.506f, 1f); // #10B981 Emerald (= 220V)
        public Color overloadRedColor = new Color(0.937f, 0.267f, 0.267f, 1f);   // #EF4444 Danger Red (> 220V)

        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip switchClickSound;
        public AudioClip successSound;

        // Internal timing
        private float displayedVoltage = 0f;
        private float currentStabilizeTimer = 0f;
        private float ledBlinkTimer = 0f;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this)
            {
                Destroy(this);
                return;
            }

            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            CancelInvoke(nameof(ProceedToNextStage));
            isSolved = false;
            currentStabilizeTimer = 0f;
            displayedVoltage = 0f;

            CollectSwitches();

            // Mở lại khả năng tương tác cho toàn bộ công tắc (vòng trước bị khóa khi thắng)
            if (switches != null)
            {
                foreach (var sw in switches)
                {
                    if (sw != null) sw.SetInteractable(true);
                }
            }

            if (autoRandomizeOnEnable)
            {
                GenerateSolvablePuzzle();
            }
            else
            {
                CalculateVoltage();
            }

            UpdateStaticLabels();
        }

        private void OnDisable()
        {
            CancelInvoke(nameof(ProceedToNextStage));
        }

        private void Update()
        {
            // Hiệu ứng kim đồng hồ / thanh đo nảy mượt mà (Analog Gauge feel)
            if (Mathf.Abs(displayedVoltage - currentVoltage) > 0.01f)
            {
                displayedVoltage = Mathf.MoveTowards(displayedVoltage, currentVoltage, 450f * Time.deltaTime);
                UpdateMeterVisual(displayedVoltage);
            }

            // Quá trình đếm ổn định khi đạt đúng 220V
            if (currentVoltage == targetVoltage && !isSolved)
            {
                currentStabilizeTimer += Time.deltaTime;
                float progress = Mathf.Clamp01(currentStabilizeTimer / stabilizeDuration);

                if (stabilizeSlider != null)
                {
                    stabilizeSlider.value = progress;
                }

                float timeLeft = Mathf.Max(0f, stabilizeDuration - currentStabilizeTimer);
                SetStabilizeText($"ĐANG ỔN ĐỊNH DÒNG ĐIỆN: {timeLeft:F1}s");

                if (currentStabilizeTimer >= stabilizeDuration)
                {
                    WinStage();
                }
            }
            else if (!isSolved)
            {
                // Reset tiến trình ổn định nếu bị lệch khỏi 220V
                currentStabilizeTimer = 0f;
                if (stabilizeSlider != null)
                {
                    stabilizeSlider.value = 0f;
                }
                SetStabilizeText("");
            }

            // Hiệu ứng đèn LED nhấp nháy khi quá tải
            if (currentVoltage > targetVoltage && !isSolved && statusLedIndicator != null)
            {
                ledBlinkTimer += Time.deltaTime * 6f;
                float alpha = (Mathf.Sin(ledBlinkTimer) + 1f) * 0.5f;
                Color c = overloadRedColor;
                c.a = Mathf.Lerp(0.3f, 1f, alpha);
                statusLedIndicator.color = c;
            }
        }

        public void CollectSwitches()
        {
            // Tìm tất cả các VoltageSwitch trong panel con
            Transform switchContainer = transform.Find("Container_Switches");
            if (switchContainer == null) switchContainer = transform.Find("SwitchesGrid");
            if (switchContainer == null) switchContainer = transform;

            List<VoltageSwitch> list = new List<VoltageSwitch>();
            for (int i = 0; i < switchContainer.childCount; i++)
            {
                VoltageSwitch sw = switchContainer.GetChild(i).GetComponent<VoltageSwitch>();
                if (sw != null) list.Add(sw);
            }

            // Nếu container không có thì quét đệ quy
            if (list.Count == 0)
            {
                list.AddRange(GetComponentsInChildren<VoltageSwitch>(true));
            }

            if (list.Count > 0)
            {
                switches = list.ToArray();
            }

            // Đăng ký callback cho từng switch
            if (switches != null)
            {
                foreach (var sw in switches)
                {
                    if (sw != null)
                    {
                        sw.OnToggled -= OnSwitchToggled;
                        sw.OnToggled += OnSwitchToggled;
                    }
                }
            }
        }

        private void OnSwitchToggled(VoltageSwitch sw)
        {
            if (isSolved) return;

            PlaySound(switchClickSound);
            CalculateVoltage();
        }

        public void CalculateVoltage()
        {
            if (switches == null || switches.Length == 0) return;

            int sum = 0;
            foreach (var sw in switches)
            {
                if (sw != null && sw.isOn)
                {
                    sum += sw.voltageValue;
                }
            }

            currentVoltage = sum;
            UpdateStatusFeedback();
        }

        private void UpdateMeterVisual(float displayVal)
        {
            // Cập nhật số điện áp hiện tại
            string voltStr = $"{Mathf.RoundToInt(displayVal)} V";
            if (currentVoltageTmp != null) currentVoltageTmp.text = voltStr;
            if (currentVoltageText != null) currentVoltageText.text = voltStr;

            // Cập nhật Slider hoặc Image Fill
            float fillRatio = Mathf.Clamp01(displayVal / maxMeterVoltage);
            if (voltageMeterSlider != null)
            {
                voltageMeterSlider.value = fillRatio;
            }
            if (voltageMeterFill != null)
            {
                voltageMeterFill.fillAmount = fillRatio;
            }

            // Di chuyển mũi tên kim đo (Needle Pointer) nếu có
            if (needlePointer != null)
            {
                RectTransform parentRt = needlePointer.parent as RectTransform;
                if (parentRt != null)
                {
                    float width = parentRt.rect.width;
                    Vector2 pos = needlePointer.anchoredPosition;
                    pos.x = (fillRatio - 0.5f) * width;
                    needlePointer.anchoredPosition = pos;
                }
            }
        }

        private void UpdateStatusFeedback()
        {
            // Định vị vạch chỉ thị đích 220V trên Slider
            if (targetMarkerLine != null)
            {
                float markerRatio = Mathf.Clamp01((float)targetVoltage / maxMeterVoltage);
                // Đặt vị trí x theo tỷ lệ nếu nằm trong khung
                RectTransform parentRt = targetMarkerLine.parent as RectTransform;
                if (parentRt != null)
                {
                    float width = parentRt.rect.width;
                    Vector2 pos = targetMarkerLine.anchoredPosition;
                    pos.x = (markerRatio - 0.5f) * width;
                    targetMarkerLine.anchoredPosition = pos;
                }
            }

            // Đồng bộ màu số Volt theo trạng thái phát quang
            Color activeColor = currentVoltage < targetVoltage ? normalUnderColor :
                               (currentVoltage > targetVoltage ? overloadRedColor : balancedGreenColor);
            if (currentVoltageTmp != null) currentVoltageTmp.color = activeColor;
            if (currentVoltageText != null) currentVoltageText.color = activeColor;

            // Trạng thái 1: THIẾU TẢI (< 220V)
            if (currentVoltage < targetVoltage)
            {
                int diff = targetVoltage - currentVoltage;
                SetStatusText($"THIẾU ĐIỆN ÁP: CẦN THÊM +{diff}V ĐỂ ĐẠT 220V", normalUnderColor);

                if (voltageMeterFill != null) voltageMeterFill.color = normalUnderColor;
                if (statusLedIndicator != null) statusLedIndicator.color = normalUnderColor;
            }
            // Trạng thái 2: QUÁ TẢI (> 220V)
            else if (currentVoltage > targetVoltage)
            {
                int diff = currentVoltage - targetVoltage;
                SetStatusText($"CẢNH BÁO: QUÁ TẢI +{diff}V! NGUY CƠ CHÁY NỔ MÁY PHÁT!", overloadRedColor);

                if (voltageMeterFill != null) voltageMeterFill.color = overloadRedColor;
                if (statusLedIndicator != null) statusLedIndicator.color = overloadRedColor;
            }
            // Trạng thái 3: CÂN BẰNG CHUẨN (= 220V)
            else
            {
                SetStatusText("ĐIỆN ÁP CHUẨN XÁC 220V! ĐANG DUY TRÌ ỔN ĐỊNH...", balancedGreenColor);

                if (voltageMeterFill != null) voltageMeterFill.color = balancedGreenColor;
                if (statusLedIndicator != null) statusLedIndicator.color = balancedGreenColor;
            }
        }

        private void SetStatusText(string message, Color color)
        {
            if (statusMessageTmp != null)
            {
                statusMessageTmp.text = message;
                statusMessageTmp.color = color;
            }
            if (statusMessageText != null)
            {
                statusMessageText.text = message;
                statusMessageText.color = color;
            }
        }

        private void SetStabilizeText(string text)
        {
            if (stabilizeCountdownTmp != null) stabilizeCountdownTmp.text = text;
            if (stabilizeCountdownText != null) stabilizeCountdownText.text = text;
        }

        private void UpdateStaticLabels()
        {
            string targetStr = $"MỤC TIÊU: {targetVoltage} V";
            if (targetVoltageTmp != null) targetVoltageTmp.text = targetStr;
            if (targetVoltageText != null) targetVoltageText.text = targetStr;
        }

        /// <summary>
        /// Sinh bộ câu đố điện áp luôn đảm bảo có ít nhất 1 nghiệm đúng 220V.
        /// </summary>
        public void GenerateSolvablePuzzle()
        {
            if (switches == null || switches.Length == 0) return;

            // 5 Bộ tổ hợp cân bằng mẫu phong phú, giải trong 10-25s
            int[][] presets = new int[][]
            {
                new int[] { 100, 80, 40, 60, -30, -50 },  // 100 + 80 + 40 = 220
                new int[] { 120, 70, 50, 30, -20, 90 },   // 120 + 70 + 30 = 220
                new int[] { 150, 90, 40, -20, 30, -40 },  // 150 + 90 - 20 = 220
                new int[] { 80, 80, 60, 50, -30, 110 },   // 80 + 80 + 60 = 220
                new int[] { 110, 110, 40, -40, 70, -20 }  // 110 + 110 = 220
            };

            int selectedPresetIndex = Random.Range(0, presets.Length);
            int[] chosenPreset = presets[selectedPresetIndex];

            // Gán giá trị cho từng switch
            for (int i = 0; i < switches.Length; i++)
            {
                if (switches[i] == null) continue;
                switches[i].SetInteractable(true);
                int val = (i < chosenPreset.Length) ? chosenPreset[i] : (Random.Range(1, 5) * 20);
                string label = $"MẠCH #{i + 1}";
                switches[i].SetVoltageValue(val, label);

                // Ban đầu tắt hết hoặc bật ngẫu nhiên sao cho tổng != 220
                switches[i].SetState(false, false);
            }

            // Bật ngẫu nhiên 1 hoặc 2 switch ban đầu để tạo đề bài sinh động (miễn sao tổng != 220)
            int randomIdx = Random.Range(0, switches.Length);
            switches[randomIdx].SetState(true, false);

            CalculateVoltage();

            Debug.Log($"<color=cyan>[Stage2_Voltage]</color> Đã sinh bài toán Cân Bằng Điện Áp (Preset #{selectedPresetIndex + 1}). Tổng ban đầu: {currentVoltage}V.");
        }

        private void WinStage()
        {
            if (isSolved) return;
            isSolved = true;

            SetStatusText("<color=#10B981><b>HOÀN THÀNH VÒNG 2! ĐÃ CÂN BẰNG ĐIỆN ÁP 220V THÀNH CÔNG!</b></color>", balancedGreenColor);
            SetStabilizeText("ĐÃ KHÓA ỔN ĐỊNH!");
            PlaySound(successSound);

            Debug.Log("<color=green><b>[GeneratorPuzzle]</b> VÒNG 2 THÀNH CÔNG! ĐIỆN ÁP 220V ĐÃ CÂN BẰNG!</color>");

            // Khóa các công tắc
            if (switches != null)
            {
                foreach (var sw in switches)
                {
                    if (sw != null) sw.SetInteractable(false);
                }
            }

            // Tự động chuyển sang Vòng 3 sau 1.2s
            CancelInvoke(nameof(ProceedToNextStage));
            Invoke(nameof(ProceedToNextStage), 1.2f);
        }

        private void ProceedToNextStage()
        {
            GeneratorPuzzleManager.Instance?.CompleteCurrentStage();
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        /// <summary>
        /// Nút hỗ trợ giải nhanh trong Editor / Test
        /// </summary>
        public void AutoSolveForTest()
        {
            if (switches == null || switches.Length == 0) return;

            // Tìm tổ hợp subset sum = 220
            int n = switches.Length;
            bool found = false;

            for (int mask = 1; mask < (1 << n); mask++)
            {
                int sum = 0;
                for (int i = 0; i < n; i++)
                {
                    if ((mask & (1 << i)) != 0)
                    {
                        sum += switches[i].voltageValue;
                    }
                }

                if (sum == targetVoltage)
                {
                    for (int i = 0; i < n; i++)
                    {
                        bool active = (mask & (1 << i)) != 0;
                        switches[i].SetState(active, false);
                    }
                    found = true;
                    break;
                }
            }

            CalculateVoltage();

            if (found)
            {
                Debug.Log("<color=green>[Stage2_Voltage]</color> Đã tự động kích hoạt tổ hợp đạt đúng 220V!");
            }
            else
            {
                Debug.LogWarning("[Stage2_Voltage] Không tìm thấy tổ hợp 220V cho bộ số hiện tại.");
            }
        }
    }
}
