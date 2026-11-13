using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Core
{
    /// <summary>
    /// Bộ điều khiển thiết lập chuột và điều khiển (Controls Settings):
    /// - Quản lý Mouse Sensitivity và Invert Y.
    /// - Quản lý lưu/nạp PlayerPrefs tương thích.
    /// - Null-safe đối với UI Slider, Toggle và Text labels.
    /// </summary>
    public class ControlsSettingsController : MonoBehaviour
    {
        public const string PREF_MOUSE_SENSITIVITY = "Settings_MouseSensitivity";
        public const string PREF_INVERT_Y          = "Settings_InvertY";

        public const float DEFAULT_SENSITIVITY = 1.0f;
        public const bool DEFAULT_INVERT_Y = false;

        public float CurrentSensitivity { get; private set; } = DEFAULT_SENSITIVITY;
        public bool CurrentInvertY { get; private set; } = DEFAULT_INVERT_Y;

        public event Action<float> OnSensitivityChangedEvent;
        public event Action<bool> OnInvertYChangedEvent;

        /// <summary>
        /// Nạp và áp dụng giá trị từ PlayerPrefs.
        /// </summary>
        public void InitializeFromPrefs()
        {
            CurrentSensitivity = PlayerPrefs.GetFloat(PREF_MOUSE_SENSITIVITY, DEFAULT_SENSITIVITY);
            CurrentInvertY     = PlayerPrefs.GetInt(PREF_INVERT_Y, DEFAULT_INVERT_Y ? 1 : 0) == 1;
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

        public void SyncWithUI(Slider sliderSens, TextMeshProUGUI txtSens, Toggle toggleInvert)
        {
            if (sliderSens != null)
            {
                sliderSens.SetValueWithoutNotify(CurrentSensitivity);
            }
            if (txtSens != null)
            {
                txtSens.SetText(CurrentSensitivity.ToString("F1"));
            }
            if (toggleInvert != null)
            {
                toggleInvert.SetIsOnWithoutNotify(CurrentInvertY);
            }
        }

        public void ResetDefaults()
        {
            PlayerPrefs.DeleteKey(PREF_MOUSE_SENSITIVITY);
            PlayerPrefs.DeleteKey(PREF_INVERT_Y);

            CurrentSensitivity = DEFAULT_SENSITIVITY;
            CurrentInvertY = DEFAULT_INVERT_Y;
        }
    }
}

