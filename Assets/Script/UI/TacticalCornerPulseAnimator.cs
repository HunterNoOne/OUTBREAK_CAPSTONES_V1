using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.UI
{
    /// <summary>
    /// Hiệu ứng thở nhẹ (Corner Pulse Animation) cho 4 góc khung bản đồ chiến thuật.
    /// Visual requirements:
    /// - 4 góc khung phát sáng màu Cyan #38BDF8 và Highlight #A5F3FC.
    /// - Chu kỳ thở khoảng ~2.5 giây mượt mà với ease-in/ease-out (sin wave).
    /// - Lệch pha nhẹ giữa các góc (Top-Left 0s, Top-Right 0.6s, Bottom-Right 1.2s, Bottom-Left 1.8s).
    /// - Sử dụng Time.unscaledDeltaTime (hoạt động độc lập timeScale).
    /// - Tự động dừng khi bản đồ đóng hoặc khi component bị disable.
    /// - Không cấp phát bộ nhớ (GC = 0 byte), không tạo material mới mỗi frame.
    /// </summary>
    [DisallowMultipleComponent]
    public class TacticalCornerPulseAnimator : MonoBehaviour
    {
        [System.Serializable]
        public class CornerAccent
        {
            public Graphic graphic;
            [Range(0f, 2f)] public float phaseOffset;
        }

        [Header("Danh sách 4 góc khung")]
        [SerializeField] private CornerAccent[] corners;

        [Header("Màu sắc Pulse Tactical")]
        [SerializeField] private Color primaryCyan = new Color(0.22f, 0.74f, 0.97f, 0.35f);   // #38BDF8
        [SerializeField] private Color highlightCyan = new Color(0.65f, 0.95f, 0.99f, 0.95f); // #A5F3FC

        [Header("Thông số chu kỳ")]
        [Tooltip("Thời gian của 1 chu kỳ thở (giây)")]
        [SerializeField] private float pulseDuration = 2.5f;

        [Tooltip("Tốc độ thở")]
        private float _frequency;
        private float _timer = 0f;
        private bool _isAnimating = false;

        private void Awake()
        {
            if (pulseDuration <= 0.1f) pulseDuration = 2.5f;
            _frequency = (2f * Mathf.PI) / pulseDuration;
        }

        private void OnEnable()
        {
            _isAnimating = true;
            _timer = 0f;
            UpdatePulseVisuals();
        }

        private void OnDisable()
        {
            _isAnimating = false;
        }

        private void Update()
        {
            if (!_isAnimating) return;

            // Sử dụng Time.unscaledDeltaTime để animation mượt mà ngay cả khi tạm dừng game
            _timer += Time.unscaledDeltaTime;
            if (_timer >= pulseDuration * 100f)
            {
                _timer = Mathf.Repeat(_timer, pulseDuration);
            }

            UpdatePulseVisuals();
        }

        private void UpdatePulseVisuals()
        {
            if (corners == null || corners.Length == 0) return;

            for (int i = 0; i < corners.Length; i++)
            {
                var c = corners[i];
                if (c == null || c.graphic == null) continue;

                // Tính toán sin wave lệch pha mượt mà [0..1]
                float wave = Mathf.Sin((_timer + c.phaseOffset) * _frequency);
                // Chuyển từ [-1..1] về [0..1] với đường cong mượt (SmoothStep)
                float t = Mathf.SmoothStep(0f, 1f, (wave + 1f) * 0.5f);

                // Nội suy màu và alpha
                c.graphic.color = Color.Lerp(primaryCyan, highlightCyan, t);
            }
        }
    }
}
