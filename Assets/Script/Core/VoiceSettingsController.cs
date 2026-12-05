using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OUTBREAK.Core
{
    public class VoiceSettingsController : MonoBehaviour
    {
        public const string PREF_MIC_MODE      = VivoxVoiceManager.PREF_MIC_MODE;
        public const string PREF_MIC_VOLUME    = VivoxVoiceManager.PREF_MIC_VOLUME;
        public const string PREF_OUTPUT_VOLUME = VivoxVoiceManager.PREF_OUTPUT_VOLUME;
        public const string PREF_PTT_KEY       = VivoxVoiceManager.PREF_PTT_KEY;

        public static readonly string[] MicModeLabels =
        {
            "Push To Talk",
            "Toggle ON/OFF",
            "Open Mic Voice Acitivity"
        };

        public static readonly Key[] SupportedPTTKeys =
        {
            Key.V,
            Key.B,
            Key.C,
            Key.T,
            Key.CapsLock,
            Key.LeftAlt,
            Key.X
        };

        public static readonly string[] PTTKeyLabels =
        {
            "Key V",
            "Key B",
            "Key C",
            "Key T",
            "Caps Lock",
            "Left Alt",
            "Key X"
        };

        [Header("Voice UI")]
        [SerializeField] private Slider sliderVoiceVolume;
        [SerializeField] private TextMeshProUGUI txtVoiceVolumeValue;
        [SerializeField] private Slider sliderMicVolume;
        [SerializeField] private TextMeshProUGUI txtMicVolumeValue;
        [SerializeField] private TMP_Dropdown dropdownMicMode;

        public float CurrentVoiceVolume { get; private set; } = 1.0f;
        public float CurrentMicVolume { get; private set; } = 1.0f;
        public int CurrentMicMode { get; private set; } = 0;
        public Key CurrentPTTKey { get; private set; } = Key.V;

        public void InitializeFromPrefs()
        {
            CurrentVoiceVolume = PlayerPrefs.GetFloat(PREF_OUTPUT_VOLUME, 1.0f);
            CurrentMicVolume   = PlayerPrefs.GetFloat(PREF_MIC_VOLUME, 1.0f);
            CurrentMicMode     = PlayerPrefs.GetInt(PREF_MIC_MODE, 0);

            string savedKeyStr = PlayerPrefs.GetString(PREF_PTT_KEY, Key.V.ToString());
            CurrentPTTKey = Enum.TryParse<Key>(savedKeyStr, out var parsedKey) ? parsedKey : Key.V;

            VivoxVoiceManager.SetOutputVolume(CurrentVoiceVolume);
            VivoxVoiceManager.SetMicrophoneVolume(CurrentMicVolume);
            VivoxVoiceManager.SetPushToTalkKey(CurrentPTTKey);
        }

        public void BindUI()
        {
            UnbindUI();
            if (sliderVoiceVolume != null) sliderVoiceVolume.onValueChanged.AddListener(HandleVoiceVolumeChanged);
            if (sliderMicVolume != null)   sliderMicVolume.onValueChanged.AddListener(HandleMicVolumeChanged);
            if (dropdownMicMode != null)   dropdownMicMode.onValueChanged.AddListener(SetMicMode);
        }

        public void UnbindUI()
        {
            if (sliderVoiceVolume != null) sliderVoiceVolume.onValueChanged.RemoveListener(HandleVoiceVolumeChanged);
            if (sliderMicVolume != null)   sliderMicVolume.onValueChanged.RemoveListener(HandleMicVolumeChanged);
            if (dropdownMicMode != null)   dropdownMicMode.onValueChanged.RemoveListener(SetMicMode);
        }

        public void SyncWithUI()
        {
            SyncWithUI(sliderVoiceVolume, txtVoiceVolumeValue,
                       sliderMicVolume, txtMicVolumeValue,
                       dropdownMicMode);
        }

        public void SyncWithUI(Slider voiceSlider, TextMeshProUGUI txtVoice,
                               Slider micSlider, TextMeshProUGUI txtMic,
                               TMP_Dropdown micModeDropdown,
                               TMP_Dropdown dropdownPTTKey = null)
        {
            if (voiceSlider != null) voiceSlider.SetValueWithoutNotify(CurrentVoiceVolume);
            if (txtVoice != null)    txtVoice.SetText($"{Mathf.RoundToInt(CurrentVoiceVolume * 100)}%");

            if (micSlider != null)   micSlider.SetValueWithoutNotify(CurrentMicVolume);
            if (txtMic != null)      txtMic.SetText($"{Mathf.RoundToInt(CurrentMicVolume * 100)}%");

            if (micModeDropdown != null)
            {
                micModeDropdown.ClearOptions();
                micModeDropdown.AddOptions(new List<string>(MicModeLabels));
                micModeDropdown.SetValueWithoutNotify(Mathf.Clamp(CurrentMicMode, 0, MicModeLabels.Length - 1));
                micModeDropdown.RefreshShownValue();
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
                SetPushToTalkKey(SupportedPTTKeys[index]);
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

        private void HandleVoiceVolumeChanged(float val)
        {
            SetVoiceVolume(val);
            txtVoiceVolumeValue?.SetText($"{Mathf.RoundToInt(val * 100)}%");
        }

        private void HandleMicVolumeChanged(float val)
        {
            SetMicVolume(val);
            txtMicVolumeValue?.SetText($"{Mathf.RoundToInt(val * 100)}%");
        }
    }
}
