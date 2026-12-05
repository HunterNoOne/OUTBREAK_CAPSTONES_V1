using UnityEngine;

namespace OUTBREAK.Core
{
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

        public static void ApplySettingsFromPrefs()
        {
            int savedCap = PlayerPrefs.GetInt(PREF_FPS_CAP, (int)DEFAULT_FPS_CAP);
            bool savedVSync = PlayerPrefs.GetInt(PREF_VSYNC, DEFAULT_VSYNC ? 1 : 0) == 1;

            ApplySettings(ParseCap(savedCap), savedVSync);
        }

        public static void ApplySettings(FrameRateCap cap, bool vSyncEnabled, bool savePrefs = true)
        {
            CurrentCap = cap;
            CurrentVSync = vSyncEnabled;

            int targetRate = (int)cap;
            Application.targetFrameRate = targetRate;
            QualitySettings.vSyncCount = vSyncEnabled ? 1 : 0;

            if (savePrefs)
            {
                PlayerPrefs.SetInt(PREF_FPS_CAP, targetRate);
                PlayerPrefs.SetInt(PREF_VSYNC, vSyncEnabled ? 1 : 0);
            }
        }

        public static FrameRateCap ParseCap(int value)
        {
            return value switch
            {
                30  => FrameRateCap.FPS_30,
                60  => FrameRateCap.FPS_60,
                90  => FrameRateCap.FPS_90,
                120 => FrameRateCap.FPS_120,
                -1  => FrameRateCap.Unlimited,
                _   => FrameRateCap.FPS_30
            };
        }
    }
}
