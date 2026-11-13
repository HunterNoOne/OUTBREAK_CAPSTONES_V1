using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OUTBREAK.Core
{
    /// <summary>
    /// Bộ điều khiển thiết lập Voice chat & Microphone qua Vivox:
    /// - Quản lý Voice Output Volume, Microphone Input Volume, Mic Mode (Push to Talk, Toggle, Open Mic).
    /// - Quản lý phím bấm Push-to-Talk (PTT Key).
    /// - Null-safe đối với UI Slider, TMP_Dropdown và Text labels.
    /// - Tách biệt độc lập, không gây gián đoạn kết nối Vivox.
    /// </summary>
    public class VoiceSettingsController : MonoBehaviour
    {
        public const string PREF_MIC_MODE = VivoxVoiceManager.PREF_MIC_MODE;
        public const string PREF_MIC_VOLUME = VivoxVoiceManager.PREF_MIC_VOLUME;
        public const string PREF_OUTPUT_VOLUME = VivoxVoiceManager.PREF_OUTPUT_VOLUME;
        public const string PREF_PTT_KEY = VivoxVoiceManager.PREF_PTT_KEY;

        public static readonly string[] MicModeLabels = new string[]
        {
            "Giữ để nói (Push To Talk)",
            "Bật / Tắt mic (Toggle)",
            "Tự do (Open Mic / Voice Activity)"
        };

        public static readonly Key[] SupportedPTTKeys = new Key[]
        {
            Key.V,
            Key.B,
            Key.C,
            Key.T,
            Key.CapsLock,
            Key.LeftAlt,
            Key.X
        };

        public static readonly string[] PTTKeyLabels = new string[]
        {
            "Phím V",
            "Phím B",
            "Phím C",
            "Phím T",
            "Caps Lock",
            "Left Alt",
            "Phím X"
        };

        public float CurrentVoiceVolume { get; private set; } = 1.0f;
        public float CurrentMicVolume { get; private set; } = 1.0f;
        public int CurrentMicMode { get; private set; } = 0;
        public Key CurrentPTTKey { get; private set; } = Key.V;

        /// <summary>
        /// Nạp và áp dụng giá trị ban đầu cho Vivox từ PlayerPrefs.
        /// </summary>
        public void InitializeFromPrefs()
        {
            CurrentVoiceVolume = PlayerPrefs.GetFloat(PREF_OUTPUT_VOLUME, 1.0f);
            CurrentMicVolume   = PlayerPrefs.GetFloat(PREF_MIC_VOLUME, 1.0f);
            CurrentMicMode     = PlayerPrefs.GetInt(PREF_MIC_MODE, 0);

            string savedKeyStr = PlayerPrefs.GetString(PREF_PTT_KEY, Key.V.ToString());
            if (Enum.TryParse<Key>(savedKeyStr, out var parsedKey))
            {
                CurrentPTTKey = parsedKey;
            }
            else
            {
                CurrentPTTKey = Key.V;
            }

            VivoxVoiceManager.SetOutputVolume(CurrentVoiceVolume);
            VivoxVoiceManager.SetMicrophoneVolume(CurrentMicVolume);
            VivoxVoiceManager.SetPushToTalkKey(CurrentPTTKey);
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

        public void SetPushToTalkKey(Key key)
        {
            CurrentPTTKey = key;
            VivoxVoiceManager.SetPushToTalkKey(key);
        }

        public void SetPushToTalkKeyIndex(int index)
        {
            if (index >= 0 && index < SupportedPTTKeys.Length)
            {
                SetPushToTalkKey(SupportedPTTKeys[index]);
            }
        }

        /// <summary>
        /// Đồng bộ với các UI controls Voice/Mic.
        /// </summary>
        public void SyncWithUI(UnityEngine.UI.Slider voiceSlider, TextMeshProUGUI txtVoice,
                               UnityEngine.UI.Slider micSlider, TextMeshProUGUI txtMic,
                               TMP_Dropdown dropdownMicMode,
                               TMP_Dropdown dropdownPTTKey = null)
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
                dropdownMicMode.ClearOptions();
                dropdownMicMode.AddOptions(new List<string>(MicModeLabels));
                dropdownMicMode.SetValueWithoutNotify(Mathf.Clamp(CurrentMicMode, 0, MicModeLabels.Length - 1));
                dropdownMicMode.RefreshShownValue();
            }

            if (dropdownPTTKey != null)
            {
                dropdownPTTKey.ClearOptions();
                dropdownPTTKey.AddOptions(new List<string>(PTTKeyLabels));
                int keyIdx = Array.IndexOf(SupportedPTTKeys, CurrentPTTKey);
                if (keyIdx < 0) keyIdx = 0;
                dropdownPTTKey.SetValueWithoutNotify(keyIdx);
                dropdownPTTKey.RefreshShownValue();
            }
        }

        public void ResetDefaults()
        {
            CurrentVoiceVolume = 1.0f;
            CurrentMicVolume = 1.0f;
            CurrentMicMode = 0;
            CurrentPTTKey = Key.V;

            VivoxVoiceManager.SetOutputVolume(1.0f);
            VivoxVoiceManager.SetMicrophoneVolume(1.0f);
            SetMicMode(0);
            SetPushToTalkKey(Key.V);
        }
    }
}
