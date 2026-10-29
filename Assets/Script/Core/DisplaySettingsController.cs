using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Core
{
    /// <summary>
    /// Bộ điều khiển thiết lập hiển thị màn hình (Display Settings):
    /// - Quản lý Display Mode (Fullscreen, Windowed, Exclusive Fullscreen).
    /// - Quản lý danh sách Resolution và Refresh Rate từ Screen.resolutions.
    /// - Quản lý đếm ngược 15 giây xác nhận thay đổi hiển thị và tự động hoàn nguyên (Revert).
    /// - Độc lập, không phụ thuộc vào UI cụ thể (null-safe với các UI components).
    /// </summary>
    public class DisplaySettingsController : MonoBehaviour
    {
        public const string PREF_DISPLAY_MODE      = "Settings_DisplayMode";
        public const string PREF_RESOLUTION_WIDTH  = "Settings_ResolutionWidth";
        public const string PREF_RESOLUTION_HEIGHT = "Settings_ResolutionHeight";
        public const string PREF_REFRESH_RATE      = "Settings_RefreshRate";
        public const string PREF_FULLSCREEN        = "Settings_FullScreen";

        public static readonly string[] DisplayModeLabels = new string[]
        {
            "Toàn màn hình (Fullscreen)",
            "Cửa sổ (Windowed)",
            "Cửa sổ không viền (Borderless)"
        };

        private Resolution[] _supportedResolutions;
        private Coroutine _revertCountdownCoroutine;
        private Resolution _previousResolution;
        private FullScreenMode _previousDisplayMode;
        private bool _isPendingConfirmation = false;

        public bool IsPendingConfirmation => _isPendingConfirmation;
        public Resolution[] SupportedResolutions => _supportedResolutions;

        public event Action OnDisplaySettingsChanged;
        public event Action<int> OnCountdownTick;
        public event Action OnCountdownFinished;

        /// <summary>
        /// Nạp và áp dụng cấu hình màn hình từ PlayerPrefs.
        /// </summary>
        public void InitializeFromPrefs()
        {
            if (PlayerPrefs.HasKey(PREF_DISPLAY_MODE) && PlayerPrefs.HasKey(PREF_RESOLUTION_WIDTH) && PlayerPrefs.HasKey(PREF_RESOLUTION_HEIGHT))
            {
                int modeInt = PlayerPrefs.GetInt(PREF_DISPLAY_MODE, (int)FullScreenMode.FullScreenWindow);
                int width = PlayerPrefs.GetInt(PREF_RESOLUTION_WIDTH, Screen.currentResolution.width);
                int height = PlayerPrefs.GetInt(PREF_RESOLUTION_HEIGHT, Screen.currentResolution.height);
                FullScreenMode mode = (FullScreenMode)modeInt;

                Screen.SetResolution(width, height, mode);
            }
            else
            {
                // Mặc định ban đầu theo Fullscreen toggle nếu có
                bool isFull = PlayerPrefs.GetInt(PREF_FULLSCREEN, Screen.fullScreen ? 1 : 0) == 1;
                Screen.fullScreenMode = isFull ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            }
        }

        /// <summary>
        /// Điền danh sách Display Mode vào Dropdown uGUI/TMP.
        /// </summary>
        public void PopulateDisplayModeDropdown(TMP_Dropdown dropdown)
        {
            if (dropdown == null) return;

            dropdown.ClearOptions();
            dropdown.AddOptions(new List<string>(DisplayModeLabels));
            int modeIndex = Screen.fullScreenMode == FullScreenMode.Windowed ? 1 : (Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? 2 : 0);
            dropdown.SetValueWithoutNotify(modeIndex);
        }

        /// <summary>
        /// Điền danh sách Resolutions vào Dropdown uGUI/TMP.
        /// </summary>
        public void PopulateResolutionDropdown(TMP_Dropdown dropdown)
        {
            if (dropdown == null) return;

            dropdown.ClearOptions();
            _supportedResolutions = Screen.resolutions;
            var resOptions = new List<string>();
            int currentResIndex = 0;

            if (_supportedResolutions != null && _supportedResolutions.Length > 0)
            {
                for (int i = 0; i < _supportedResolutions.Length; i++)
                {
                    var r = _supportedResolutions[i];
                    string label = $"{r.width} x {r.height} @ {Mathf.RoundToInt((float)r.refreshRateRatio.value)}Hz";
                    resOptions.Add(label);

                    if (r.width == Screen.width && r.height == Screen.height)
                    {
                        currentResIndex = i;
                    }
                }
            }

            if (resOptions.Count == 0)
            {
                resOptions.Add($"{Screen.width} x {Screen.height}");
            }

            dropdown.AddOptions(resOptions);
            dropdown.SetValueWithoutNotify(currentResIndex);
        }

        /// <summary>
        /// Đổi Display Mode qua Dropdown index.
        /// </summary>
        public void SetDisplayModeByIndex(int index)
        {
            FullScreenMode mode;
            switch (index)
            {
                case 0: mode = FullScreenMode.FullScreenWindow; break;
                case 1: mode = FullScreenMode.Windowed; break;
                case 2: mode = FullScreenMode.ExclusiveFullScreen; break;
                default: mode = FullScreenMode.FullScreenWindow; break;
            }
            StartDisplayConfirmationCountdown(Screen.width, Screen.height, mode);
        }

        /// <summary>
        /// Đổi Resolution qua Dropdown index.
        /// </summary>
        public void SetResolutionByIndex(int index)
        {
            if (_supportedResolutions != null && index >= 0 && index < _supportedResolutions.Length)
            {
                Resolution res = _supportedResolutions[index];
                StartDisplayConfirmationCountdown(res.width, res.height, Screen.fullScreenMode);
            }
        }

        /// <summary>
        /// Bật/Tắt Fullscreen trực tiếp từ Toggle.
        /// </summary>
        public void SetFullscreenToggle(bool isFull)
        {
            FullScreenMode mode = isFull ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            Screen.fullScreenMode = mode;
            PlayerPrefs.SetInt(PREF_FULLSCREEN, isFull ? 1 : 0);
            PlayerPrefs.SetInt(PREF_DISPLAY_MODE, (int)mode);
            PlayerPrefs.Save();

            OnDisplaySettingsChanged?.Invoke();
        }

        public void StartDisplayConfirmationCountdown(int newWidth, int newHeight, FullScreenMode newMode)
        {
            if (!_isPendingConfirmation)
            {
                _previousResolution = Screen.currentResolution;
                _previousDisplayMode = Screen.fullScreenMode;
            }

            _isPendingConfirmation = true;
            Screen.SetResolution(newWidth, newHeight, newMode);

            if (_revertCountdownCoroutine != null)
                StopCoroutine(_revertCountdownCoroutine);

            _revertCountdownCoroutine = StartCoroutine(DisplayRevertCountdownRoutine(15));
            OnDisplaySettingsChanged?.Invoke();
        }

        private IEnumerator DisplayRevertCountdownRoutine(int seconds)
        {
            for (int i = seconds; i > 0; i--)
            {
                OnCountdownTick?.Invoke(i);
                yield return new WaitForSecondsRealtime(1f);
            }

            CancelDisplayChange();
            OnCountdownFinished?.Invoke();
        }

        /// <summary>
        /// Người chơi chấp nhận thay đổi hiển thị mới.
        /// </summary>
        public void ApplyDisplayChange()
        {
            if (_revertCountdownCoroutine != null)
            {
                StopCoroutine(_revertCountdownCoroutine);
                _revertCountdownCoroutine = null;
            }

            _isPendingConfirmation = false;

            PlayerPrefs.SetInt(PREF_DISPLAY_MODE, (int)Screen.fullScreenMode);
            PlayerPrefs.SetInt(PREF_RESOLUTION_WIDTH, Screen.width);
            PlayerPrefs.SetInt(PREF_RESOLUTION_HEIGHT, Screen.height);
            PlayerPrefs.SetInt(PREF_FULLSCREEN, Screen.fullScreen ? 1 : 0);
            PlayerPrefs.Save();

            OnDisplaySettingsChanged?.Invoke();
            OnCountdownFinished?.Invoke();
        }

        /// <summary>
        /// Người chơi hủy hoặc hết thời gian chờ: Khôi phục cấu hình cũ.
        /// </summary>
        public void CancelDisplayChange()
        {
            if (_revertCountdownCoroutine != null)
            {
                StopCoroutine(_revertCountdownCoroutine);
                _revertCountdownCoroutine = null;
            }

            if (_isPendingConfirmation)
            {
                _isPendingConfirmation = false;
                Screen.SetResolution(_previousResolution.width, _previousResolution.height, _previousDisplayMode);
            }

            OnDisplaySettingsChanged?.Invoke();
            OnCountdownFinished?.Invoke();
        }

        /// <summary>
        /// Gọi khi đóng cửa sổ Settings: Tự động khôi phục cấu hình nếu đang chờ xác nhận.
        /// </summary>
        public void CancelIfPending()
        {
            if (_isPendingConfirmation)
            {
                CancelDisplayChange();
            }
        }

        /// <summary>
        /// Đặt lại mặc định màn hình.
        /// </summary>
        public void ResetDefaults()
        {
            PlayerPrefs.DeleteKey(PREF_DISPLAY_MODE);
            PlayerPrefs.DeleteKey(PREF_RESOLUTION_WIDTH);
            PlayerPrefs.DeleteKey(PREF_RESOLUTION_HEIGHT);
            PlayerPrefs.DeleteKey(PREF_FULLSCREEN);

            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            OnDisplaySettingsChanged?.Invoke();
        }
    }
}

