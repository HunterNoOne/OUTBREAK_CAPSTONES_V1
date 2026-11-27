using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public class Stage3_Frequency : MonoBehaviour
    {
        public static Stage3_Frequency Instance { get; private set; }

        [Header("Target Frequency (Sóng Chuẩn Lưới)")]
        [Tooltip("Tần số mục tiêu (Hz)")]
        public float targetDisplayHz = 50.0f;

        [Tooltip("Biên độ mục tiêu (Pixel)")]
        public float targetAmplitude = 38.0f;

        [Header("Player Settings (Sóng Máy Phát)")]
        public float playerDisplayHz = 35.0f;
        public float playerAmplitude = 20.0f;

        [Header("Tolerances (Dung Sai Cho Phép)")]
        public float frequencyTolerance = 0.8f; // Cho phép lệch +-0.8 Hz
        public float amplitudeTolerance = 3.5f; // Cho phép lệch +-3.5 px

        [Header("Stabilization")]
        public float stabilizeDuration = 1.2f;
        public bool isSolved = false;
        private float currentStabilizeTimer = 0f;

        [Header("Wave Renderers")]
        public UIWaveformRenderer targetWaveRenderer;
        public UIWaveformRenderer playerWaveRenderer;

        [Header("Controls")]
        public Slider frequencySlider;
        public Slider amplitudeSlider;
        public Button freqMinusBtn;
        public Button freqPlusBtn;
        public Button ampMinusBtn;
        public Button ampPlusBtn;

        [Header("Text Displays")]
        public TextMeshProUGUI playerFrequencyTmp;
        public TextMeshProUGUI targetFrequencyTmp;
        public TextMeshProUGUI playerAmplitudeTmp;
        public TextMeshProUGUI syncPercentTmp;
        public TextMeshProUGUI statusMessageTmp;
        public TextMeshProUGUI stabilizeCountdownTmp;
        public Slider stabilizeSlider;
        public Image syncStatusLed;

        [Header("Colors")]
        public Color targetWaveColor = new Color(0.220f, 0.741f, 0.973f, 0.70f); // #38BDF8 Primary Cyan
        public Color playerOffColor = new Color(0.937f, 0.267f, 0.267f, 0.95f);  // #EF4444 Danger Red
        public Color playerNearColor = new Color(0.961f, 0.620f, 0.043f, 0.95f); // #F59E0B Amber
        public Color playerSyncColor = new Color(0.063f, 0.725f, 0.506f, 1f);    // #10B981 Emerald

        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip sliderTickSound;
        public AudioClip lockToneSound;
        public AudioClip generatorStartSound;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this)
            {
                Destroy(this);
                return;
            }

            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            AutoWireComponents();
            RegisterButtonListeners();
        }

        private void OnEnable()
        {
            CancelInvoke(nameof(ProceedComplete));
            isSolved = false;
            currentStabilizeTimer = 0f;

            AutoWireComponents();
            RegisterButtonListeners();

            // Mở lại khả năng tương tác cho tất cả controls (vòng trước bị khóa khi thắng)
            if (frequencySlider != null) frequencySlider.interactable = true;
            if (amplitudeSlider != null) amplitudeSlider.interactable = true;
            if (freqMinusBtn != null) freqMinusBtn.interactable = true;
            if (freqPlusBtn != null) freqPlusBtn.interactable = true;
            if (ampMinusBtn != null) ampMinusBtn.interactable = true;
            if (ampPlusBtn != null) ampPlusBtn.interactable = true;

            GenerateSolvablePuzzle();
            UpdateVisuals();
        }

        private void OnDisable()
        {
            CancelInvoke(nameof(ProceedComplete));
        }

        private void RegisterButtonListeners()
        {
            if (freqMinusBtn != null)
            {
                freqMinusBtn.onClick.RemoveAllListeners();
                freqMinusBtn.onClick.AddListener(() => AdjustFrequency(-0.5f));
            }
            if (freqPlusBtn != null)
            {
                freqPlusBtn.onClick.RemoveAllListeners();
                freqPlusBtn.onClick.AddListener(() => AdjustFrequency(0.5f));
            }
            if (ampMinusBtn != null)
            {
                ampMinusBtn.onClick.RemoveAllListeners();
                ampMinusBtn.onClick.AddListener(() => AdjustAmplitude(-2.0f));
            }
            if (ampPlusBtn != null)
            {
                ampPlusBtn.onClick.RemoveAllListeners();
                ampPlusBtn.onClick.AddListener(() => AdjustAmplitude(2.0f));
            }

            if (frequencySlider != null)
            {
                frequencySlider.onValueChanged.RemoveAllListeners();
                frequencySlider.onValueChanged.AddListener(OnFreqSliderChanged);
            }
            if (amplitudeSlider != null)
            {
                amplitudeSlider.onValueChanged.RemoveAllListeners();
                amplitudeSlider.onValueChanged.AddListener(OnAmpSliderChanged);
            }
        }

        public void AutoWireComponents()
        {
            if (targetWaveRenderer == null)
            {
                Transform t = transform.Find("Panel_Oscilloscope/Wave_Target");
                if (t != null) targetWaveRenderer = t.GetComponent<UIWaveformRenderer>();
            }
            if (playerWaveRenderer == null)
            {
                Transform t = transform.Find("Panel_Oscilloscope/Wave_Player");
                if (t != null) playerWaveRenderer = t.GetComponent<UIWaveformRenderer>();
            }

            if (frequencySlider == null)
            {
                Transform t = transform.Find("Panel_Controls/Slider_Frequency");
                if (t != null) frequencySlider = t.GetComponent<Slider>();
            }
            if (amplitudeSlider == null)
            {
                Transform t = transform.Find("Panel_Controls/Slider_Amplitude");
                if (t != null) amplitudeSlider = t.GetComponent<Slider>();
            }

            if (stabilizeSlider == null)
            {
                Transform t = transform.Find("Slider_Stabilize");
                if (t != null) stabilizeSlider = t.GetComponent<Slider>();
            }
        }

        public void GenerateSolvablePuzzle()
        {
            // Các tần số chuẩn công nghiệp (50Hz hoặc 60Hz)
            float[] standardFrequencies = new float[] { 50.0f, 60.0f, 50.0f };
            targetDisplayHz = standardFrequencies[Random.Range(0, standardFrequencies.Length)];
            targetAmplitude = Random.Range(35.0f, 45.0f);

            // Khởi tạo vị trí của người chơi bị lệch để bắt đầu chỉnh
            playerDisplayHz = targetDisplayHz - Random.Range(10.0f, 18.0f);
            playerAmplitude = targetAmplitude - Random.Range(12.0f, 18.0f);

            if (frequencySlider != null)
            {
                frequencySlider.minValue = 30.0f;
                frequencySlider.maxValue = 70.0f;
                frequencySlider.value = playerDisplayHz;
            }

            if (amplitudeSlider != null)
            {
                amplitudeSlider.minValue = 15.0f;
                amplitudeSlider.maxValue = 65.0f;
                amplitudeSlider.value = playerAmplitude;
            }

            if (targetFrequencyTmp != null)
            {
                targetFrequencyTmp.text = $"{targetDisplayHz:F1} Hz";
            }

            Debug.Log($"<color=cyan>[Stage3_Frequency]</color> Bắt đầu Vòng 3. Mục tiêu: {targetDisplayHz}Hz, Biên độ: {targetAmplitude:F0}px.");
        }

        private void OnFreqSliderChanged(float val)
        {
            playerDisplayHz = Mathf.Round(val * 10f) / 10f; // Làm tròn 0.1 Hz
            PlayTickSound();
            UpdateVisuals();
        }

        private void OnAmpSliderChanged(float val)
        {
            playerAmplitude = Mathf.Round(val);
            PlayTickSound();
            UpdateVisuals();
        }

        public void AdjustFrequency(float delta)
        {
            if (isSolved) return;
            playerDisplayHz = Mathf.Clamp(playerDisplayHz + delta, 30.0f, 70.0f);
            if (frequencySlider != null) frequencySlider.value = playerDisplayHz;
            PlayTickSound();
            UpdateVisuals();
        }

        public void AdjustAmplitude(float delta)
        {
            if (isSolved) return;
            playerAmplitude = Mathf.Clamp(playerAmplitude + delta, 15.0f, 65.0f);
            if (amplitudeSlider != null) amplitudeSlider.value = playerAmplitude;
            PlayTickSound();
            UpdateVisuals();
        }

        private void Update()
        {
            // Tính toán sai số
            float diffHz = Mathf.Abs(playerDisplayHz - targetDisplayHz);
            float diffAmp = Mathf.Abs(playerAmplitude - targetAmplitude);

            bool isMatched = (diffHz <= frequencyTolerance) && (diffAmp <= amplitudeTolerance);

            // Khi đạt đồng bộ pha chuẩn
            if (isMatched && !isSolved)
            {
                // Đồng bộ pha cuộn sống động (hút pha vào nhau)
                if (targetWaveRenderer != null && playerWaveRenderer != null)
                {
                    playerWaveRenderer.phase = Mathf.Lerp(playerWaveRenderer.phase, targetWaveRenderer.phase, 12f * Time.deltaTime);
                }

                currentStabilizeTimer += Time.deltaTime;
                float progress = Mathf.Clamp01(currentStabilizeTimer / stabilizeDuration);

                if (stabilizeSlider != null) stabilizeSlider.value = progress;

                float timeLeft = Mathf.Max(0f, stabilizeDuration - currentStabilizeTimer);
                if (stabilizeCountdownTmp != null)
                {
                    stabilizeCountdownTmp.text = $"SYNCHRONIZING WITH GRID: {timeLeft:F1}s";
                }

                if (currentStabilizeTimer >= stabilizeDuration)
                {
                    WinStage();
                }
            }
            else if (!isSolved)
            {
                currentStabilizeTimer = 0f;
                if (stabilizeSlider != null) stabilizeSlider.value = 0f;
                if (stabilizeCountdownTmp != null) stabilizeCountdownTmp.text = "";
            }
        }

        private void UpdateVisuals()
        {
            // 1. Cập nhật Text
            if (playerFrequencyTmp != null) playerFrequencyTmp.text = $"{playerDisplayHz:F1} Hz";
            if (playerAmplitudeTmp != null) playerAmplitudeTmp.text = $"{Mathf.RoundToInt(playerAmplitude)} V";

            // 2. Chuyển đổi Hz sang chu kỳ sóng vẽ trên Canvas
            // 50Hz tương đương 5.0 chu kỳ sóng
            float targetCycles = (targetDisplayHz / 10.0f);
            float playerCycles = (playerDisplayHz / 10.0f);

            if (targetWaveRenderer != null)
            {
                targetWaveRenderer.frequency = targetCycles;
                targetWaveRenderer.amplitude = targetAmplitude;
                targetWaveRenderer.color = targetWaveColor;
            }

            if (playerWaveRenderer != null)
            {
                playerWaveRenderer.frequency = playerCycles;
                playerWaveRenderer.amplitude = playerAmplitude;
            }

            // 3. Tính % Đồng Bộ (Sync Percentage)
            float diffHz = Mathf.Abs(playerDisplayHz - targetDisplayHz);
            float diffAmp = Mathf.Abs(playerAmplitude - targetAmplitude);

            float hzAccuracy = Mathf.Clamp01(1f - (diffHz / 20.0f));
            float ampAccuracy = Mathf.Clamp01(1f - (diffAmp / 30.0f));
            float syncPercent = Mathf.Clamp((hzAccuracy * 0.7f + ampAccuracy * 0.3f) * 100f, 0f, 100f);

            if (syncPercentTmp != null)
            {
                syncPercentTmp.text = $"{Mathf.RoundToInt(syncPercent)}%";
            }

            // 4. Đổi màu đường sóng người chơi theo mức độ khớp
            bool isMatched = (diffHz <= frequencyTolerance) && (diffAmp <= amplitudeTolerance);

            if (isMatched)
            {
                if (playerWaveRenderer != null) playerWaveRenderer.color = playerSyncColor;
                if (syncStatusLed != null) syncStatusLed.color = playerSyncColor;
                SetStatus("PHASE LOCKED! SYNCHRONIZING WITH GRID...", playerSyncColor);
            }
            else if (syncPercent >= 80f)
            {
                if (playerWaveRenderer != null) playerWaveRenderer.color = playerNearColor;
                if (syncStatusLed != null) syncStatusLed.color = playerNearColor;
                SetStatus("NEAR SYNCHRONIZATION: FINE-TUNE SETTINGS...", playerNearColor);
            }
            else
            {
                if (playerWaveRenderer != null) playerWaveRenderer.color = playerOffColor;
                if (syncStatusLed != null) syncStatusLed.color = playerOffColor;
                SetStatus("UNSYNCHRONIZED: ADJUST FREQUENCY & AMPLITUDE", playerOffColor);
            }
        }

        private void SetStatus(string message, Color color)
        {
            if (statusMessageTmp != null)
            {
                statusMessageTmp.text = message;
                statusMessageTmp.color = color;
            }
        }

        private void WinStage()
        {
            if (isSolved) return;
            isSolved = true;

            SetStatus("<b>SYNCHRONIZATION COMPLETE! GENERATOR ACTIVATED!</b>", playerSyncColor);
            if (stabilizeCountdownTmp != null) stabilizeCountdownTmp.text = "GRID SYNCHRONIZED (100%)";

            PlaySound(generatorStartSound != null ? generatorStartSound : lockToneSound);

            Debug.Log("<color=green><b>[GeneratorPuzzle]</b> VÒNG 3 THÀNH CÔNG! ĐÃ HOÀN THÀNH TOÀN BỘ PUZZLE MÁY PHÁT ĐIỆN!</color>");

            // Khóa controls
            if (frequencySlider != null) frequencySlider.interactable = false;
            if (amplitudeSlider != null) amplitudeSlider.interactable = false;
            if (freqMinusBtn != null) freqMinusBtn.interactable = false;
            if (freqPlusBtn != null) freqPlusBtn.interactable = false;
            if (ampMinusBtn != null) ampMinusBtn.interactable = false;
            if (ampPlusBtn != null) ampPlusBtn.interactable = false;

            // Chuyển sang hoàn thành minigame
            CancelInvoke(nameof(ProceedComplete));
            Invoke(nameof(ProceedComplete), 1.5f);
        }

        private void ProceedComplete()
        {
            GeneratorPuzzleManager.Instance?.CompleteCurrentStage();
        }

        private void PlayTickSound()
        {
            PlaySound(sliderTickSound);
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        /// <summary>
        /// Tự động kéo giá trị về khớp 100% để test nhanh
        /// </summary>
        public void AutoSolveForTest()
        {
            playerDisplayHz = targetDisplayHz;
            playerAmplitude = targetAmplitude;

            if (frequencySlider != null) frequencySlider.value = playerDisplayHz;
            if (amplitudeSlider != null) amplitudeSlider.value = playerAmplitude;

            UpdateVisuals();
            Debug.Log("<color=green>[Stage3_Frequency]</color> Đã tự động chỉnh sóng khớp 100%!");
        }
    }
}
