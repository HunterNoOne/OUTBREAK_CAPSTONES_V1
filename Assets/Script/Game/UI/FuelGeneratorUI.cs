using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.Interaction;

namespace Outbreak.Game.UI
{
    /// <summary>
    /// Hiển thị thanh nhiên liệu (Fuel Slider) World Space ngay trên máy phát điện.
    /// Thanh tụt dần theo thời gian. Khi hết → đèn tắt, hiện cảnh báo.
    ///
    /// SETUP:
    /// 1. Tạo World Space Canvas gắn vào FuelGenerator GameObject.
    /// 2. Trong Canvas tạo: Slider + Text (thời gian) + Text (trạng thái).
    /// 3. Gán script này vào Canvas. Kéo các tham chiếu vào Inspector.
    /// </summary>
    public class FuelGeneratorUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FuelGeneratorInteractable generator;

        [Header("UI Elements")]
        [SerializeField] private GameObject uiRoot;                  // Root panel (ẩn/hiện)
        [SerializeField] private Slider fuelSlider;                  // Thanh nhiên liệu tụt dần
        [SerializeField] private Image sliderFillImage;              // Image fill để đổi màu
        [SerializeField] private TextMeshProUGUI txtTimeRemaining;   // "2m30s còn lại"
        [SerializeField] private TextMeshProUGUI txtStatus;          // "ĐANG HOẠT ĐỘNG" / "HẾT ĐIỆN"
        [SerializeField] private TextMeshProUGUI txtFuelCount;       // "Đã nạp: 1/3"

        [Header("Colors")]
        [SerializeField] private Color colorFull  = new Color(0.06f, 0.73f, 0.51f); // Xanh lá
        [SerializeField] private Color colorMid   = new Color(0.96f, 0.62f, 0.04f); // Vàng cam
        [SerializeField] private Color colorLow   = new Color(0.94f, 0.27f, 0.27f); // Đỏ

        [Header("Settings")]
        [SerializeField] private float fuelDurationSeconds = 180f;   // Phải khớp với FuelGeneratorInteractable
        [SerializeField] private bool alwaysVisible = false;          // false = chỉ hiện sau quest xong

        private void Start()
        {
            // Tự tìm generator nếu chưa gán
            if (generator == null)
                generator = GetComponentInParent<FuelGeneratorInteractable>();

            if (generator == null)
            {
                Debug.LogError("[FuelGeneratorUI] Không tìm thấy FuelGeneratorInteractable! Hãy gán vào Inspector.");
                enabled = false;
                return;
            }

            if (fuelSlider != null)
            {
                fuelSlider.minValue = 0f;
                fuelSlider.maxValue = 1f;
                fuelSlider.interactable = false;
            }
        }

        private void Update()
        {
            if (generator == null) return;

            // Guard: chỉ truy cập Networked property khi Object đã Spawned
            if (generator.Object == null || !generator.Object.IsValid) return;

            bool questDone = generator.QuestCompleted;
            bool running = generator.IsRunning;
            bool isBroken = generator.IsBroken;

            // Ẩn/hiện UI root
            bool shouldShow = alwaysVisible || questDone || isBroken;
            if (uiRoot != null && uiRoot.activeSelf != shouldShow)
                uiRoot.SetActive(shouldShow);

            if (!shouldShow) return;

            // Lấy thời gian còn lại
            float remaining = 0f;
            if (isBroken)
            {
                if (generator.Runner != null && generator.NetworkedBrokenTimer.IsRunning)
                    remaining = generator.NetworkedBrokenTimer.RemainingTime(generator.Runner) ?? 0f;
            }
            else if (generator.Object != null && generator.Object.IsValid && generator.NetworkedFuelTimer.IsRunning)
            {
                remaining = generator.NetworkedFuelTimer.RemainingTime(generator.Runner) ?? 0f;
            }

            float ratio = isBroken ? 0f : Mathf.Clamp01(remaining / fuelDurationSeconds);

            // Cập nhật Slider
            if (fuelSlider != null)
                fuelSlider.value = ratio;

            // Đổi màu fill
            if (sliderFillImage != null)
            {
                sliderFillImage.color = isBroken ? colorLow
                                     : ratio > 0.5f ? colorFull
                                     : ratio > 0.2f ? colorMid
                                     : colorLow;
            }

            // Text thời gian
            if (txtTimeRemaining != null)
            {
                if (isBroken)
                    txtTimeRemaining.text = FormatTime(remaining);
                else if (running)
                    txtTimeRemaining.text = FormatTime(remaining);
                else
                    txtTimeRemaining.text = "—";
            }

            // Text trạng thái
            if (txtStatus != null)
            {
                if (isBroken)
                {
                    txtStatus.text = "⚡ MÁY BỊ HỎNG (120s)";
                    txtStatus.color = colorLow;
                }
                else if (!questDone)
                {
                    txtStatus.text = "CẦN NẠP NHIÊN LIỆU";
                    txtStatus.color = colorLow;
                }
                else if (running)
                {
                    txtStatus.text = ratio > 0.2f ? "ĐANG HOẠT ĐỘNG" : "⚠ SẮP HẾT ĐIỆN!";
                    txtStatus.color = ratio > 0.2f ? colorFull : colorLow;
                }
                else
                {
                    txtStatus.text = "⚡ HẾT ĐIỆN";
                    txtStatus.color = colorLow;
                }
            }

            // Text số lần đã nạp
            if (txtFuelCount != null)
            {
                int total = generator.NetworkedTotalFuelAdded;
                if (!questDone)
                    txtFuelCount.text = $"Đã nạp: {Mathf.Min(total, 3)}/3";
                else
                    txtFuelCount.text = $"Tổng đã nạp: {total}";
            }
        }

        private static string FormatTime(float seconds)
        {
            int m = Mathf.FloorToInt(seconds / 60);
            int s = Mathf.FloorToInt(seconds % 60);
            return m > 0 ? $"{m}m {s:D2}s" : $"{s}s";
        }
    }
}
