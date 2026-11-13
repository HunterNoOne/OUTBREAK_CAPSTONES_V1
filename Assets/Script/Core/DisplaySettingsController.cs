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
        public const string PREF_REFRESH_RATE_NUM  = "Settings_RefreshRateNum";
        public const string PREF_REFRESH_RATE_DEN  = "Settings_RefreshRateDen";
        public const string PREF_REFRESH_RATE      = "Settings_RefreshRate";
        public const string PREF_FULLSCREEN        = "Settings_FullScreen";

        public static readonly string[] DisplayModeLabels = new string[]
        {
            "Toàn màn hình (Borderless)",
            "Cửa sổ (Windowed)",
            "Toàn màn hình độc quyền (Exclusive)"
        };

        private List<Resolution> _uniqueResolutions = new List<Resolution>();
        private Coroutine _revertCountdownCoroutine;
        private Resolution _previousResolution;
        private FullScreenMode _previousDisplayMode;
        private bool _isPendingConfirmation = false;

        public bool IsPendingConfirmation => _isPendingConfirmation;
        public Resolution[] SupportedResolutions => _uniqueResolutions != null && _uniqueResolutions.Count > 0 ? _uniqueResolutions.ToArray() : Screen.resolutions;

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

                RefreshRate refreshRate = Screen.currentResolution.refreshRateRatio;
                if (PlayerPrefs.HasKey(PREF_REFRESH_RATE_NUM) && PlayerPrefs.HasKey(PREF_REFRESH_RATE_DEN))
                {
                    uint num = (uint)PlayerPrefs.GetInt(PREF_REFRESH_RATE_NUM, (int)refreshRate.numerator);
                    uint den = (uint)PlayerPrefs.GetInt(PREF_REFRESH_RATE_DEN, (int)refreshRate.denominator);
                    if (den > 0)
                    {
                        refreshRate = new RefreshRate { numerator = num, denominator = den };
                    }
                }
                else if (PlayerPrefs.HasKey(PREF_REFRESH_RATE))
                {
                    int legacyHz = PlayerPrefs.GetInt(PREF_REFRESH_RATE, 0);
                    if (legacyHz > 0)
                    {
                        refreshRate = new RefreshRate { numerator = (uint)legacyHz, denominator = 1 };
                    }
                }

                // Kiểm tra xem mode này có trong danh sách hỗ trợ không; nếu không, fallback an toàn về mode gần nhất
                Resolution targetRes = FindClosestSupportedResolution(width, height, refreshRate);
                Screen.SetResolution(targetRes.width, targetRes.height, mode, targetRes.refreshRateRatio);
            }
            else
            {
                // Mặc định ban đầu theo Fullscreen toggle nếu có
                bool isFull = PlayerPrefs.GetInt(PREF_FULLSCREEN, Screen.fullScreen ? 1 : 0) == 1;
                Screen.fullScreenMode = isFull ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            }
        }

        private Resolution FindClosestSupportedResolution(int width, int height, RefreshRate targetRate)
        {
            Resolution[] all = Screen.resolutions;
            if (all == null || all.Length == 0)
            {
                Resolution cur = Screen.currentResolution;
                cur.width = width;
                cur.height = height;
                cur.refreshRateRatio = targetRate;
                return cur;
            }

            Resolution bestMatch = all[0];
            double targetHz = targetRate.denominator > 0 ? (double)targetRate.numerator / targetRate.denominator : 60.0;
            double minDiff = double.MaxValue;

            for (int i = 0; i < all.Length; i++)
            {
                Resolution r = all[i];
                if (r.width == width && r.height == height)
                {
                    double hz = r.refreshRateRatio.value;
                    double diff = Math.Abs(hz - targetHz);
                    if (diff < minDiff)
                    {
                        minDiff = diff;
                        bestMatch = r;
                        if (diff < 0.01) break; // Khớp chính xác
                    }
                }
            }

            // Nếu tìm thấy đúng width x height
            if (minDiff < double.MaxValue)
            {
                return bestMatch;
            }

            // Nếu độ phân giải cũ không còn tồn tại trên màn hình mới, tìm theo tỷ lệ gần nhất hoặc fallback về currentResolution
            return Screen.currentResolution;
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
        /// Hiển thị đầy đủ tất cả các cặp Width x Height @ RefreshRate hỗ trợ.
        /// Sắp xếp tăng dần theo Width, Height, Refresh Rate và loại bỏ trùng lặp.
        /// </summary>
        public void PopulateResolutionDropdown(TMP_Dropdown dropdown)
        {
            if (dropdown == null) return;

            dropdown.ClearOptions();
            _uniqueResolutions.Clear();

            Resolution[] allRes = Screen.resolutions;
            var resOptions = new List<string>();
            int currentResIndex = 0;

            if (allRes != null && allRes.Length > 0)
            {
                var list = new List<Resolution>();
                var seenKeys = new HashSet<string>();

                for (int i = 0; i < allRes.Length; i++)
                {
                    Resolution r = allRes[i];
                    int hz = Mathf.RoundToInt((float)r.refreshRateRatio.value);
                    string key = $"{r.width}x{r.height}@{hz}Hz";
                    if (!seenKeys.Contains(key))
                    {
                        seenKeys.Add(key);
                        list.Add(r);
                    }
                }

                // Sắp xếp tăng dần theo width, height, sau đó theo refreshRateRatio.value
                list.Sort((a, b) =>
                {
                    if (a.width != b.width) return a.width.CompareTo(b.width);
                    if (a.height != b.height) return a.height.CompareTo(b.height);
                    return a.refreshRateRatio.value.CompareTo(b.refreshRateRatio.value);
                });

                _uniqueResolutions.AddRange(list);

                int currentW = Screen.width;
                int currentH = Screen.height;
                double currentHz = Screen.currentResolution.refreshRateRatio.value;
                double bestMatchDiff = double.MaxValue;

                for (int i = 0; i < _uniqueResolutions.Count; i++)
                {
                    Resolution r = _uniqueResolutions[i];
                    int hz = Mathf.RoundToInt((float)r.refreshRateRatio.value);
                    string label = hz > 0 ? $"{r.width} x {r.height} @ {hz}Hz" : $"{r.width} x {r.height}";
                    resOptions.Add(label);

                    if (r.width == currentW && r.height == currentH)
                    {
                        double diff = Math.Abs(r.refreshRateRatio.value - currentHz);
                        if (diff < bestMatchDiff)
                        {
                            bestMatchDiff = diff;
                            currentResIndex = i;
                        }
                    }
                }
            }

            if (resOptions.Count == 0)
            {
                Resolution current = Screen.currentResolution;
                _uniqueResolutions.Add(current);
                int hz = Mathf.RoundToInt((float)current.refreshRateRatio.value);
                string label = hz > 0 ? $"{current.width} x {current.height} @ {hz}Hz" : $"{current.width} x {current.height}";
                resOptions.Add(label);
            }

            dropdown.AddOptions(resOptions);
            dropdown.SetValueWithoutNotify(currentResIndex);
        }

        /// <summary>
        /// Đổi Display Mode qua Dropdown index. Bắt đầu đếm ngược xác nhận 15s.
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

            if (mode == Screen.fullScreenMode) return;

            StartDisplayConfirmationCountdown(Screen.width, Screen.height, mode, Screen.currentResolution.refreshRateRatio);
        }

        /// <summary>
        /// Đổi Resolution qua Dropdown index. Bắt đầu đếm ngược xác nhận 15s.
        /// </summary>
        public void SetResolutionByIndex(int index)
        {
            if (_uniqueResolutions != null && index >= 0 && index < _uniqueResolutions.Count)
            {
                Resolution res = _uniqueResolutions[index];
                StartDisplayConfirmationCountdown(res.width, res.height, Screen.fullScreenMode, res.refreshRateRatio);
            }
        }

        /// <summary>
        /// Áp dụng độ phân giải trực tiếp và lưu PlayerPrefs.
        /// </summary>
        public void ApplyResolutionDirect(int width, int height, RefreshRate refreshRate)
        {
            Screen.SetResolution(width, height, Screen.fullScreenMode, refreshRate);

            SaveDisplayPrefs(width, height, Screen.fullScreenMode, refreshRate);

            _isPendingConfirmation = false;
            if (_revertCountdownCoroutine != null)
            {
                StopCoroutine(_revertCountdownCoroutine);
                _revertCountdownCoroutine = null;
            }

            OnDisplaySettingsChanged?.Invoke();
            OnCountdownFinished?.Invoke();
        }

        public void ApplyResolutionDirect(int width, int height)
        {
            Resolution target = FindClosestSupportedResolution(width, height, Screen.currentResolution.refreshRateRatio);
            ApplyResolutionDirect(target.width, target.height, target.refreshRateRatio);
        }

        /// <summary>
        /// Bật/Tắt Fullscreen trực tiếp từ Toggle.
        /// </summary>
        public void SetFullscreenToggle(bool isFull)
        {
            FullScreenMode mode = isFull ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (mode == Screen.fullScreenMode) return;

            StartDisplayConfirmationCountdown(Screen.width, Screen.height, mode, Screen.currentResolution.refreshRateRatio);
        }

        public void StartDisplayConfirmationCountdown(int newWidth, int newHeight, FullScreenMode newMode, RefreshRate newRate)
        {
            if (!_isPendingConfirmation)
            {
                _previousResolution = Screen.currentResolution;
                _previousResolution.width = Screen.width;
                _previousResolution.height = Screen.height;
                _previousDisplayMode = Screen.fullScreenMode;
            }

            _isPendingConfirmation = true;
            Screen.SetResolution(newWidth, newHeight, newMode, newRate);

            if (_revertCountdownCoroutine != null)
                StopCoroutine(_revertCountdownCoroutine);

            _revertCountdownCoroutine = StartCoroutine(DisplayRevertCountdownRoutine(15));
            OnDisplaySettingsChanged?.Invoke();
        }

        public void StartDisplayConfirmationCountdown(int newWidth, int newHeight, FullScreenMode newMode)
        {
            Resolution target = FindClosestSupportedResolution(newWidth, newHeight, Screen.currentResolution.refreshRateRatio);
            StartDisplayConfirmationCountdown(target.width, target.height, newMode, target.refreshRateRatio);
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

            SaveDisplayPrefs(Screen.width, Screen.height, Screen.fullScreenMode, Screen.currentResolution.refreshRateRatio);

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
                Screen.SetResolution(_previousResolution.width, _previousResolution.height, _previousDisplayMode, _previousResolution.refreshRateRatio);
            }

            OnDisplaySettingsChanged?.Invoke();
            OnCountdownFinished?.Invoke();
        }

        private void SaveDisplayPrefs(int width, int height, FullScreenMode mode, RefreshRate refreshRate)
        {
            PlayerPrefs.SetInt(PREF_DISPLAY_MODE, (int)mode);
            PlayerPrefs.SetInt(PREF_RESOLUTION_WIDTH, width);
            PlayerPrefs.SetInt(PREF_RESOLUTION_HEIGHT, height);
            PlayerPrefs.SetInt(PREF_FULLSCREEN, mode != FullScreenMode.Windowed ? 1 : 0);
            PlayerPrefs.SetInt(PREF_REFRESH_RATE_NUM, (int)refreshRate.numerator);
            PlayerPrefs.SetInt(PREF_REFRESH_RATE_DEN, (int)refreshRate.denominator);
            PlayerPrefs.SetInt(PREF_REFRESH_RATE, Mathf.RoundToInt((float)refreshRate.value));
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Gọi khi đóng cửa sổ Settings: Tự động lưu thiết lập nếu người chơi đang chọn.
        /// </summary>
        public void CancelIfPending()
        {
            if (_isPendingConfirmation)
            {
                ApplyDisplayChange();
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
            PlayerPrefs.DeleteKey(PREF_REFRESH_RATE_NUM);
            PlayerPrefs.DeleteKey(PREF_REFRESH_RATE_DEN);
            PlayerPrefs.DeleteKey(PREF_REFRESH_RATE);
            PlayerPrefs.DeleteKey(PREF_FULLSCREEN);

            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            Resolution native = Screen.currentResolution;
            Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow, native.refreshRateRatio);
            OnDisplaySettingsChanged?.Invoke();
        }
    }
}

