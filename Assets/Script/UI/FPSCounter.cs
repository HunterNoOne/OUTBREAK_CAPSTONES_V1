using UnityEngine;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace OUTBREAK.UI
{
    /// <summary>
    /// FPSCounter — Component đếm FPS siêu nhẹ (Zero Overhead):
    /// - Hỗ trợ cả New Input System (Keyboard.current) và Legacy Input System (Input.GetKeyDown).
    /// - Không bao giờ vô hiệu hóa hoàn toàn GameObject chứa script (tránh bị tắt Update khiến không bấm được F3).
    /// - Khi ẩn: ẩn Text / CanvasRenderer nhưng vẫn lắng nghe phím F3 để bật lại ngay lập tức.
    /// - Đồng bộ 100% với cài đặt "Hiện FPS" (Settings_ShowFPS) trong Menu Settings.
    /// </summary>
    public class FPSCounter : MonoBehaviour
    {
        public const string PREF_SHOW_FPS = "Settings_ShowFPS";

        public static FPSCounter Instance { get; private set; }

        [Header("UI Reference")]
        [Tooltip("Text TextMeshProUGUI để hiển thị số FPS (để trống script sẽ tự tìm trên cùng GameObject)")]
        [SerializeField] private TextMeshProUGUI fpsText;

        [Header("Cài đặt")]
        #if ENABLE_INPUT_SYSTEM
        [Tooltip("Phím tắt New Input System (mặc định F3)")]
        [SerializeField] private Key toggleKeyNew = Key.F3;
        #endif
        [Tooltip("Phím tắt Legacy Input (mặc định F3)")]
        [SerializeField] private KeyCode toggleKeyLegacy = KeyCode.F3;

        [Tooltip("Tần suất cập nhật text (giây)")]
        [SerializeField] private float updateInterval = 0.5f;

        [Header("Màu cảnh báo hiệu năng")]
        [SerializeField] private Color colorGood     = new Color(0.22f, 0.88f, 0.45f, 1f); // Xanh lá (>= 50 FPS)
        [SerializeField] private Color colorWarning  = new Color(0.98f, 0.73f, 0.18f, 1f); // Vàng (30 - 49 FPS)
        [SerializeField] private Color colorCritical = new Color(0.96f, 0.28f, 0.28f, 1f); // Đỏ (< 30 FPS)

        private int _frameCount = 0;
        private float _timePassed = 0f;
        private bool _isVisible = true;
        private int _lastDisplayedFps = -1;

        public bool IsVisible => _isVisible;

        private void Awake()
        {
            Instance = this;

            if (fpsText == null)
            {
                fpsText = GetComponent<TextMeshProUGUI>();
            }

            // Đọc trạng thái từ PlayerPrefs
            _isVisible = PlayerPrefs.GetInt(PREF_SHOW_FPS, 1) == 1;
            ApplyVisibility(_isVisible);
        }

        private void Update()
        {
            // 1. Kiểm tra phím tắt F3 bằng cả New Input System và Legacy Input
            bool hotkeyPressed = false;

            #if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current[toggleKeyNew].wasPressedThisFrame)
            {
                hotkeyPressed = true;
            }
            #endif

            if (!hotkeyPressed)
            {
                try
                {
                    if (Input.GetKeyDown(toggleKeyLegacy))
                    {
                        hotkeyPressed = true;
                    }
                }
                catch
                {
                    // Tránh exception nếu dự án chỉ bật duy nhất New Input System
                }
            }

            if (hotkeyPressed)
            {
                SetVisibility(!_isVisible);
            }

            // Nếu đang ẩn, không tính toán gì để bảo toàn 100% hiệu năng
            if (!_isVisible) return;

            // 2. Tính toán FPS
            _frameCount++;
            _timePassed += Time.unscaledDeltaTime;

            if (_timePassed >= updateInterval)
            {
                float fps = _frameCount / _timePassed;
                int fpsInt = Mathf.RoundToInt(fps);

                if (fpsText != null && fpsInt != _lastDisplayedFps)
                {
                    _lastDisplayedFps = fpsInt;
                    fpsText.text = $"{fpsInt} FPS";
                    fpsText.color = fpsInt >= 50 ? colorGood : (fpsInt >= 30 ? colorWarning : colorCritical);
                }

                _frameCount = 0;
                _timePassed = 0f;
            }
        }

        public void SetVisibility(bool visible)
        {
            _isVisible = visible;
            PlayerPrefs.SetInt(PREF_SHOW_FPS, visible ? 1 : 0);
            ApplyVisibility(visible);
        }

        private void ApplyVisibility(bool visible)
        {
            if (fpsText != null)
            {
                // Chỉ bật/tắt component hiển thị (enabled = visible)
                // Giữ cho GameObject luôn Active để Update() tiếp tục nhận phím F3
                fpsText.enabled = visible;
            }

            _frameCount = 0;
            _timePassed = 0f;
        }
    }
}
