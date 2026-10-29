using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Core
{
    /// <summary>
    /// Bộ điều khiển âm lượng và âm thanh (Master, Music, SFX):
    /// - Quản lý AudioListener.volume và các loop/non-loop AudioSource trong scene.
    /// - Quản lý PlayerPrefs cho âm lượng.
    /// - Null-safe đối với UI Slider và Text hiển thị phần trăm.
    /// </summary>
    public class AudioSettingsController : MonoBehaviour
    {
        public const string PREF_MASTER_VOLUME = "Settings_MasterVolume";
        public const string PREF_MUSIC_VOLUME  = "Settings_MusicVolume";
        public const string PREF_SFX_VOLUME    = "Settings_SFXVolume";

        public const float DEFAULT_VOLUME = 1.0f;

        public float CurrentMasterVolume { get; private set; } = DEFAULT_VOLUME;
        public float CurrentMusicVolume { get; private set; } = DEFAULT_VOLUME;
        public float CurrentSFXVolume { get; private set; } = DEFAULT_VOLUME;

        public event Action<float> OnMasterVolumeChangedEvent;
        public event Action<float> OnMusicVolumeChangedEvent;
        public event Action<float> OnSFXVolumeChangedEvent;

        /// <summary>
        /// Nạp và áp dụng thiết lập âm lượng từ PlayerPrefs.
        /// </summary>
        public void InitializeFromPrefs()
        {
            CurrentMasterVolume = PlayerPrefs.GetFloat(PREF_MASTER_VOLUME, DEFAULT_VOLUME);
            CurrentMusicVolume  = PlayerPrefs.GetFloat(PREF_MUSIC_VOLUME, DEFAULT_VOLUME);
            CurrentSFXVolume    = PlayerPrefs.GetFloat(PREF_SFX_VOLUME, DEFAULT_VOLUME);

            ApplyMasterVolume(CurrentMasterVolume, savePrefs: false);
            ApplyMusicVolume(CurrentMusicVolume, savePrefs: false);
            ApplySFXVolume(CurrentSFXVolume, savePrefs: false);
        }

        public void SetMasterVolume(float val)
        {
            ApplyMasterVolume(val, savePrefs: true);
        }

        public void SetMusicVolume(float val)
        {
            ApplyMusicVolume(val, savePrefs: true);
        }

        public void SetSFXVolume(float val)
        {
            ApplySFXVolume(val, savePrefs: true);
        }

        private void ApplyMasterVolume(float val, bool savePrefs)
        {
            CurrentMasterVolume = Mathf.Clamp01(val);
            AudioListener.volume = CurrentMasterVolume;

            if (savePrefs)
            {
                PlayerPrefs.SetFloat(PREF_MASTER_VOLUME, CurrentMasterVolume);
            }
            OnMasterVolumeChangedEvent?.Invoke(CurrentMasterVolume);
        }

        private void ApplyMusicVolume(float val, bool savePrefs)
        {
            CurrentMusicVolume = Mathf.Clamp01(val);
            var sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var src in sources)
            {
                if (src != null && src.loop)
                {
                    src.volume = CurrentMusicVolume;
                }
            }

            if (savePrefs)
            {
                PlayerPrefs.SetFloat(PREF_MUSIC_VOLUME, CurrentMusicVolume);
            }
            OnMusicVolumeChangedEvent?.Invoke(CurrentMusicVolume);
        }

        private void ApplySFXVolume(float val, bool savePrefs)
        {
            CurrentSFXVolume = Mathf.Clamp01(val);
            var sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var src in sources)
            {
                if (src != null && !src.loop)
                {
                    src.volume = CurrentSFXVolume;
                }
            }

            if (savePrefs)
            {
                PlayerPrefs.SetFloat(PREF_SFX_VOLUME, CurrentSFXVolume);
            }
            OnSFXVolumeChangedEvent?.Invoke(CurrentSFXVolume);
        }

        /// <summary>
        /// Đồng bộ giá trị với UI Sliders và Text labels.
        /// </summary>
        public void SyncWithUI(Slider masterSlider, TextMeshProUGUI txtMaster,
                               Slider musicSlider, TextMeshProUGUI txtMusic,
                               Slider sfxSlider, TextMeshProUGUI txtSFX)
        {
            if (masterSlider != null)
            {
                masterSlider.SetValueWithoutNotify(CurrentMasterVolume);
            }
            if (txtMaster != null)
            {
                txtMaster.SetText($"{Mathf.RoundToInt(CurrentMasterVolume * 100f)}%");
            }

            if (musicSlider != null)
            {
                musicSlider.SetValueWithoutNotify(CurrentMusicVolume);
            }
            if (txtMusic != null)
            {
                txtMusic.SetText($"{Mathf.RoundToInt(CurrentMusicVolume * 100f)}%");
            }

            if (sfxSlider != null)
            {
                sfxSlider.SetValueWithoutNotify(CurrentSFXVolume);
            }
            if (txtSFX != null)
            {
                txtSFX.SetText($"{Mathf.RoundToInt(CurrentSFXVolume * 100f)}%");
            }
        }

        /// <summary>
        /// Khôi phục âm lượng về mặc định 100%.
        /// </summary>
        public void ResetDefaults()
        {
            PlayerPrefs.DeleteKey(PREF_MASTER_VOLUME);
            PlayerPrefs.DeleteKey(PREF_MUSIC_VOLUME);
            PlayerPrefs.DeleteKey(PREF_SFX_VOLUME);

            ApplyMasterVolume(DEFAULT_VOLUME, savePrefs: false);
            ApplyMusicVolume(DEFAULT_VOLUME, savePrefs: false);
            ApplySFXVolume(DEFAULT_VOLUME, savePrefs: false);
        }
    }
}

