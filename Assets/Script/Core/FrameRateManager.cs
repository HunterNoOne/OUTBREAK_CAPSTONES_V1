using UnityEngine;

namespace OUTBREAK.Core
{
    /// <summary>
    /// Các mức giới hạn FPS mục tiêu được hỗ trợ.
    /// </summary>
    public enum FrameRateCap
    {
        FPS_30 = 30,
        FPS_60 = 60,
        FPS_90 = 90,
        FPS_120 = 120,
        Unlimited = -1
    }


    public static class FrameRateManager
    {
        public const string PREF_FPS_CAP = "Settings_FPSCap";
        public const string PREF_VSYNC   = "Settings_VSync";

        public const FrameRateCap DEFAULT_FPS_CAP = FrameRateCap.FPS_30;
        public const bool DEFAULT_VSYNC = false;

        public static FrameRateCap CurrentCap { get; private set; } = DEFAULT_FPS_CAP;
        public static bool CurrentVSync { get; private set; } = DEFAULT_VSYNC;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeFrameRate()
        {
            ApplySettingsFromPrefs();
        }

        /// <summary>
        /// Nạp thiết lập đã lưu trong PlayerPrefs và áp dụng ngay lập tức.
        /// </summary>
        public static void ApplySettingsFromPrefs()
        {
            int savedCap = PlayerPrefs.GetInt(PREF_FPS_CAP, (int)DEFAULT_FPS_CAP);
            bool savedVSync = PlayerPrefs.GetInt(PREF_VSYNC, DEFAULT_VSYNC ? 1 : 0) == 1;

            FrameRateCap cap = ParseCap(savedCap);
            ApplySettings(cap, savedVSync);
        }

        /// <summary>
        /// Áp dụng mức FPS Cap và trạng thái VSync mới, đồng thời lưu vào PlayerPrefs.
        /// </summary>
        public static void ApplySettings(FrameRateCap cap, bool vSyncEnabled, bool savePrefs = true)
        {
            CurrentCap = cap;
            CurrentVSync = vSyncEnabled;

            int targetRate = (int)cap;

            if (targetRate == (int)FrameRateCap.Unlimited)
            {
                // Khi chọn Unlimited:
                // - Đặt Application.targetFrameRate = -1 để Unity render tự do tối đa phần cứng.
                // - Nếu VSync bật, GPU sẽ giới hạn theo tần số quét màn hình (Refresh Rate).
                // - Nếu VSync tắt, FPS sẽ Uncapped hoàn toàn.
                Application.targetFrameRate = -1;
                QualitySettings.vSyncCount = vSyncEnabled ? 1 : 0;
            }
            else
            {
                // Khi chọn một mức FPS hữu hạn (30, 60, 90, 120):
                // - Đặt Application.targetFrameRate bằng mức FPS đã chọn.
                // - Để targetFrameRate có hiệu lực tuyệt đối và không bị VSync của màn hình ghi đè,
                //   vSyncCount được cấu hình = 0.
                //   (Nếu người dùng chủ động tích VSync, vSyncCount = 1 vẫn được bật, và targetFrameRate đóng vai trò trần phụ).
                Application.targetFrameRate = targetRate;
                QualitySettings.vSyncCount = vSyncEnabled ? 1 : 0;
            }

            if (savePrefs)
            {
                PlayerPrefs.SetInt(PREF_FPS_CAP, targetRate);
                PlayerPrefs.SetInt(PREF_VSYNC, vSyncEnabled ? 1 : 0);
            }

            #if UNITY_EDITOR
            Debug.Log($"[FrameRateManager] Target FPS: {(targetRate == -1 ? "Unlimited" : targetRate.ToString())} | VSync: {(vSyncEnabled ? "ON" : "OFF")} | vSyncCount: {QualitySettings.vSyncCount}");
            #endif
        }

        public static FrameRateCap ParseCap(int value)
        {
            switch (value)
            {
                case 30:  return FrameRateCap.FPS_30;
                case 60:  return FrameRateCap.FPS_60;
                case 90:  return FrameRateCap.FPS_90;
                case 120: return FrameRateCap.FPS_120;
                case -1:  return FrameRateCap.Unlimited;
                default:  return FrameRateCap.FPS_30;
            }
        }
    }
}
