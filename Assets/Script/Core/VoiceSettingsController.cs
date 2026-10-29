using System;
using TMPro;
using UnityEngine;

namespace OUTBREAK.Core
{
    /// <summary>
    /// Bộ điều khiển thiết lập Voice chat & Microphone qua Vivox:
    /// - Quản lý Voice Output Volume, Microphone Input Volume, Mic Mode (Open Mic, Push to Talk).
    /// - Null-safe đối với UI Slider, TMP_Dropdown và Text labels.
    /// - Tách biệt độc lập, không gây gián đoạn kết nối Vivox.
    /// </summary>
    public class VoiceSettingsController : MonoBehaviour
    {
        public const string PREF_MIC_MODE = VivoxVoiceManager.PREF_MIC_MODE;
        public const string PREF_MIC_VOLUME = VivoxVoiceManager.PREF_MIC_VOLUME;
        public const string PREF_OUTPUT_VOLUME = VivoxVoiceManager.PREF_OUTPUT_VOLUME;

        public float CurrentVoiceVolume { get; private set; } = 1.0f;
        public float CurrentMicVolume { get; private set; } = 1.0f;
        public int CurrentMicMode { get; private set; } = 0;

        /// <summary>
        /// Nạp và áp dụng giá trị ban đầu cho Vivox từ PlayerPrefs.
        /// </summary>
        public void InitializeFromPrefs()
        {
            CurrentVoiceVolume = PlayerPrefs.GetFloat(PREF_OUTPUT_VOLUME, 1.0f);
            CurrentMicVolume   = PlayerPrefs.GetFloat(PREF_MIC_VOLUME, 1.0f);
            CurrentMicMode     = PlayerPrefs.GetInt(PREF_MIC_MODE, 0);

            VivoxVoiceManager.SetOutputVolume(CurrentVoiceVolume);
            VivoxVoiceManager.SetMicrophoneVolume(CurrentMicVolume);
        }

        public void SetVoiceVolume(float val)
        {
            CurrentVoiceVolume = Mathf.Clamp01(val);
            VivoxVoiceManager.SetOutputVolume(CurrentVoiceVolume);
        }

        public void SetMicVolume(float val)
        {
            CurrentMicVolume = Mathf.Clamp01(val);
            VivoxVoiceManager.SetMicrophoneVolume(CurrentMicVolume);
        }

        public void SetMicMode(int modeIdx)
        {
            CurrentMicMode = modeIdx;
            if (VivoxVoiceManager.LocalInstance != null)
            {
                VivoxVoiceManager.LocalInstance.SetMicMode((VivoxVoiceManager.MicMode)modeIdx);
            }
            else
            {
                PlayerPrefs.SetInt(PREF_MIC_MODE, modeIdx);
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// Đồng bộ với các UI controls Voice/Mic.
        /// </summary>
        public void SyncWithUI(UnityEngine.UI.Slider voiceSlider, TextMeshProUGUI txtVoice,
                               UnityEngine.UI.Slider micSlider, TextMeshProUGUI txtMic,
                               TMP_Dropdown dropdownMicMode)
        {
            if (voiceSlider != null)
            {
                voiceSlider.SetValueWithoutNotify(CurrentVoiceVolume);
            }
            if (txtVoice != null)
            {
                txtVoice.SetText($"{Mathf.RoundToInt(CurrentVoiceVolume * 100)}%");
            }

            if (micSlider != null)
            {
                micSlider.SetValueWithoutNotify(CurrentMicVolume);
            }
            if (txtMic != null)
            {
                txtMic.SetText($"{Mathf.RoundToInt(CurrentMicVolume * 100)}%");
            }

            if (dropdownMicMode != null)
            {
                dropdownMicMode.SetValueWithoutNotify(CurrentMicMode);
            }
        }

        public void ResetDefaults()
        {
            CurrentVoiceVolume = 1.0f;
            CurrentMicVolume = 1.0f;
            CurrentMicMode = 0;

            VivoxVoiceManager.SetOutputVolume(1.0f);
            VivoxVoiceManager.SetMicrophoneVolume(1.0f);
            SetMicMode(0);
        }
    }
}
