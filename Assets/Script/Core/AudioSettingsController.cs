using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Core
{
    public class AudioSettingsController : MonoBehaviour
    {
        public const string PREF_MASTER_VOLUME = "Settings_MasterVolume";
        public const string PREF_MUSIC_VOLUME  = "Settings_MusicVolume";
        public const string PREF_SFX_VOLUME    = "Settings_SFXVolume";

        public const float DEFAULT_VOLUME = 1.0f;

        [Header("Audio UI")]
        [SerializeField] private Slider sliderMasterVolume;
        [SerializeField] private TextMeshProUGUI txtMasterVolumeValue;
        [SerializeField] private Slider sliderMusicVolume;
        [SerializeField] private TextMeshProUGUI txtMusicVolumeValue;
        [SerializeField] private Slider sliderSFXVolume;
        [SerializeField] private TextMeshProUGUI txtSFXVolumeValue;

        public float CurrentMasterVolume { get; private set; } = DEFAULT_VOLUME;
        public float CurrentMusicVolume { get; private set; } = DEFAULT_VOLUME;
        public float CurrentSFXVolume { get; private set; } = DEFAULT_VOLUME;

        public event Action<float> OnMasterVolumeChangedEvent;
        public event Action<float> OnMusicVolumeChangedEvent;
        public event Action<float> OnSFXVolumeChangedEvent;

        public void InitializeFromPrefs()
        {
            CurrentMasterVolume = PlayerPrefs.GetFloat(PREF_MASTER_VOLUME, DEFAULT_VOLUME);
            CurrentMusicVolume  = PlayerPrefs.GetFloat(PREF_MUSIC_VOLUME, DEFAULT_VOLUME);
            CurrentSFXVolume    = PlayerPrefs.GetFloat(PREF_SFX_VOLUME, DEFAULT_VOLUME);

            ApplyMasterVolume(CurrentMasterVolume, savePrefs: false);
            ApplyMusicVolume(CurrentMusicVolume, savePrefs: false);
            ApplySFXVolume(CurrentSFXVolume, savePrefs: false);
        }

        public void BindUI()
        {
            UnbindUI();
            if (sliderMasterVolume != null) sliderMasterVolume.onValueChanged.AddListener(HandleMasterVolumeChanged);
            if (sliderMusicVolume != null)  sliderMusicVolume.onValueChanged.AddListener(HandleMusicVolumeChanged);
            if (sliderSFXVolume != null)    sliderSFXVolume.onValueChanged.AddListener(HandleSFXVolumeChanged);
        }

        public void UnbindUI()
        {
            if (sliderMasterVolume != null) sliderMasterVolume.onValueChanged.RemoveListener(HandleMasterVolumeChanged);
            if (sliderMusicVolume != null)  sliderMusicVolume.onValueChanged.RemoveListener(HandleMusicVolumeChanged);
            if (sliderSFXVolume != null)    sliderSFXVolume.onValueChanged.RemoveListener(HandleSFXVolumeChanged);
        }

        public void SyncWithUI()
        {
            SyncWithUI(sliderMasterVolume, txtMasterVolumeValue,
                       sliderMusicVolume, txtMusicVolumeValue,
                       sliderSFXVolume, txtSFXVolumeValue);
        }

        public void SyncWithUI(Slider masterSlider, TextMeshProUGUI txtMaster,
                               Slider musicSlider, TextMeshProUGUI txtMusic,
                               Slider sfxSlider, TextMeshProUGUI txtSFX)
        {
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(CurrentMasterVolume);
            if (txtMaster != null)    txtMaster.SetText($"{Mathf.RoundToInt(CurrentMasterVolume * 100f)}%");

            if (musicSlider != null)  musicSlider.SetValueWithoutNotify(CurrentMusicVolume);
            if (txtMusic != null)     txtMusic.SetText($"{Mathf.RoundToInt(CurrentMusicVolume * 100f)}%");

            if (sfxSlider != null)    sfxSlider.SetValueWithoutNotify(CurrentSFXVolume);
            if (txtSFX != null)       txtSFX.SetText($"{Mathf.RoundToInt(CurrentSFXVolume * 100f)}%");
        }

        public void SetMasterVolume(float val) => ApplyMasterVolume(val, savePrefs: true);
        public void SetMusicVolume(float val)  => ApplyMusicVolume(val, savePrefs: true);
        public void SetSFXVolume(float val)    => ApplySFXVolume(val, savePrefs: true);

        public void ResetDefaults()
        {
            PlayerPrefs.DeleteKey(PREF_MASTER_VOLUME);
            PlayerPrefs.DeleteKey(PREF_MUSIC_VOLUME);
            PlayerPrefs.DeleteKey(PREF_SFX_VOLUME);

            ApplyMasterVolume(DEFAULT_VOLUME, savePrefs: false);
            ApplyMusicVolume(DEFAULT_VOLUME, savePrefs: false);
            ApplySFXVolume(DEFAULT_VOLUME, savePrefs: false);
        }

        private void HandleMasterVolumeChanged(float val)
        {
            SetMasterVolume(val);
            txtMasterVolumeValue?.SetText($"{Mathf.RoundToInt(val * 100f)}%");
        }

        private void HandleMusicVolumeChanged(float val)
        {
            SetMusicVolume(val);
            txtMusicVolumeValue?.SetText($"{Mathf.RoundToInt(val * 100f)}%");
        }

        private void HandleSFXVolumeChanged(float val)
        {
            SetSFXVolume(val);
            txtSFXVolumeValue?.SetText($"{Mathf.RoundToInt(val * 100f)}%");
        }

        private void ApplyMasterVolume(float val, bool savePrefs)
        {
            CurrentMasterVolume = Mathf.Clamp01(val);
            AudioListener.volume = CurrentMasterVolume;

            if (savePrefs)
                PlayerPrefs.SetFloat(PREF_MASTER_VOLUME, CurrentMasterVolume);

            OnMasterVolumeChangedEvent?.Invoke(CurrentMasterVolume);
        }

        private void ApplyMusicVolume(float val, bool savePrefs)
        {
            CurrentMusicVolume = Mathf.Clamp01(val);
            var sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var src in sources)
            {
                if (src != null && src.loop)
                    src.volume = CurrentMusicVolume;
            }

            if (savePrefs)
                PlayerPrefs.SetFloat(PREF_MUSIC_VOLUME, CurrentMusicVolume);

            OnMusicVolumeChangedEvent?.Invoke(CurrentMusicVolume);
        }

        private void ApplySFXVolume(float val, bool savePrefs)
        {
            CurrentSFXVolume = Mathf.Clamp01(val);
            var sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var src in sources)
            {
                if (src != null && !src.loop)
                    src.volume = CurrentSFXVolume;
            }

            if (savePrefs)
                PlayerPrefs.SetFloat(PREF_SFX_VOLUME, CurrentSFXVolume);

            OnSFXVolumeChangedEvent?.Invoke(CurrentSFXVolume);
        }
    }
}
