using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Core
{
    public class ControlsSettingsController : MonoBehaviour
    {
        public const string PREF_MOUSE_SENSITIVITY = "Settings_MouseSensitivity";
        public const string PREF_INVERT_Y          = "Settings_InvertY";

        public const float DEFAULT_SENSITIVITY = 1.0f;
        public const bool DEFAULT_INVERT_Y = false;

        [Header("Controls UI")]
        [SerializeField] private Slider sliderMouseSensitivity;
        [SerializeField] private TextMeshProUGUI txtMouseSensitivityValue;
        [SerializeField] private Toggle toggleInvertY;

        private Action<Toggle, bool> _updateToggleVisual;

        public float CurrentSensitivity { get; private set; } = DEFAULT_SENSITIVITY;
        public bool CurrentInvertY { get; private set; } = DEFAULT_INVERT_Y;

        public event Action<float> OnSensitivityChangedEvent;
        public event Action<bool> OnInvertYChangedEvent;

        public void InitializeFromPrefs()
        {
            CurrentSensitivity = PlayerPrefs.GetFloat(PREF_MOUSE_SENSITIVITY, DEFAULT_SENSITIVITY);
            CurrentInvertY     = PlayerPrefs.GetInt(PREF_INVERT_Y, DEFAULT_INVERT_Y ? 1 : 0) == 1;
        }

        public void BindUI(Action<Toggle, bool> updateToggleVisual)
        {
            UnbindUI();
            _updateToggleVisual = updateToggleVisual;

            if (sliderMouseSensitivity != null) sliderMouseSensitivity.onValueChanged.AddListener(HandleSensitivityChanged);
            if (toggleInvertY != null)          toggleInvertY.onValueChanged.AddListener(HandleInvertYChanged);
        }

        public void UnbindUI()
        {
            if (sliderMouseSensitivity != null) sliderMouseSensitivity.onValueChanged.RemoveListener(HandleSensitivityChanged);
            if (toggleInvertY != null)          toggleInvertY.onValueChanged.RemoveListener(HandleInvertYChanged);
            _updateToggleVisual = null;
        }

        public void SyncWithUI(Action<Toggle, bool> updateToggleVisual)
        {
            SyncWithUI(sliderMouseSensitivity, txtMouseSensitivityValue, toggleInvertY);
            if (toggleInvertY != null)
                updateToggleVisual?.Invoke(toggleInvertY, CurrentInvertY);
        }

        public void SyncWithUI(Slider sliderSens, TextMeshProUGUI txtSens, Toggle toggleInvert)
        {
            if (sliderSens != null)   sliderSens.SetValueWithoutNotify(CurrentSensitivity);
            if (txtSens != null)      txtSens.SetText(CurrentSensitivity.ToString("F1"));
            if (toggleInvert != null) toggleInvert.SetIsOnWithoutNotify(CurrentInvertY);
        }

        public void SetSensitivity(float val)
        {
            CurrentSensitivity = val;
            PlayerPrefs.SetFloat(PREF_MOUSE_SENSITIVITY, CurrentSensitivity);
            OnSensitivityChangedEvent?.Invoke(CurrentSensitivity);
        }

        public void SetInvertY(bool isOn)
        {
            CurrentInvertY = isOn;
            PlayerPrefs.SetInt(PREF_INVERT_Y, CurrentInvertY ? 1 : 0);
            OnInvertYChangedEvent?.Invoke(CurrentInvertY);
        }

        public void ResetDefaults()
        {
            PlayerPrefs.DeleteKey(PREF_MOUSE_SENSITIVITY);
            PlayerPrefs.DeleteKey(PREF_INVERT_Y);

            CurrentSensitivity = DEFAULT_SENSITIVITY;
            CurrentInvertY = DEFAULT_INVERT_Y;
        }

        private void HandleSensitivityChanged(float val)
        {
            SetSensitivity(val);
            txtMouseSensitivityValue?.SetText(val.ToString("F1"));
        }

        private void HandleInvertYChanged(bool isOn)
        {
            SetInvertY(isOn);
            _updateToggleVisual?.Invoke(toggleInvertY, isOn);
        }
    }
}
