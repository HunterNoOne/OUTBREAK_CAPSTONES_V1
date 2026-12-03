using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Core
{
    public class DisplaySettingsController : MonoBehaviour
    {
        public const string PREF_DISPLAY_MODE      = "Settings_DisplayMode";
        public const string PREF_RESOLUTION_WIDTH  = "Settings_ResolutionWidth";
        public const string PREF_RESOLUTION_HEIGHT = "Settings_ResolutionHeight";
        public const string PREF_REFRESH_RATE_NUM  = "Settings_RefreshRateNum";
        public const string PREF_REFRESH_RATE_DEN  = "Settings_RefreshRateDen";
        public const string PREF_REFRESH_RATE      = "Settings_RefreshRate";
        public const string PREF_FULLSCREEN        = "Settings_FullScreen";

        public static readonly string[] DisplayModeLabels =
        {
            "Full Screen(Borderless)",
            "Windowed",
            "Exclusive"
        };

        [Header("Display UI")]
        [SerializeField] private Toggle toggleFullscreen;
        [SerializeField] private TMP_Dropdown dropdownDisplayMode;
        [SerializeField] private TMP_Dropdown dropdownResolution;
        [SerializeField] private Button btnApplyDisplay;
        [SerializeField] private Button btnCancelDisplay;
        [SerializeField] private TextMeshProUGUI txtRevertCountdown;

        private readonly List<Resolution> _uniqueResolutions = new List<Resolution>();
        private Coroutine _revertCountdownCoroutine;
        private Resolution _previousResolution;
        private FullScreenMode _previousDisplayMode;
        private bool _isPendingConfirmation;

        private Action<Toggle, bool> _updateToggleVisual;
        private Action _onDisplayChanged;

        public bool IsPendingConfirmation => _isPendingConfirmation;
        public Resolution[] SupportedResolutions => _uniqueResolutions.Count > 0 ? _uniqueResolutions.ToArray() : Screen.resolutions;

        public event Action OnDisplaySettingsChanged;
        public event Action<int> OnCountdownTick;
        public event Action OnCountdownFinished;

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
                        refreshRate = new RefreshRate { numerator = num, denominator = den };
                }
                else if (PlayerPrefs.HasKey(PREF_REFRESH_RATE))
                {
                    int legacyHz = PlayerPrefs.GetInt(PREF_REFRESH_RATE, 0);
                    if (legacyHz > 0)
                        refreshRate = new RefreshRate { numerator = (uint)legacyHz, denominator = 1 };
                }

                Resolution targetRes = FindClosestSupportedResolution(width, height, refreshRate);
                Screen.SetResolution(targetRes.width, targetRes.height, mode, targetRes.refreshRateRatio);
            }
            else
            {
                bool isFull = PlayerPrefs.GetInt(PREF_FULLSCREEN, Screen.fullScreen ? 1 : 0) == 1;
                Screen.fullScreenMode = isFull ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            }
        }

        public void BindUI(Action<Toggle, bool> updateToggleVisual, Action onDisplayChanged)
        {
            UnbindUI();
            _updateToggleVisual = updateToggleVisual;
            _onDisplayChanged = onDisplayChanged;

            if (toggleFullscreen != null)    toggleFullscreen.onValueChanged.AddListener(HandleFullscreenChanged);
            if (dropdownDisplayMode != null) dropdownDisplayMode.onValueChanged.AddListener(SetDisplayModeByIndex);
            if (dropdownResolution != null)  dropdownResolution.onValueChanged.AddListener(SetResolutionByIndex);
            if (btnApplyDisplay != null)     btnApplyDisplay.onClick.AddListener(ApplyDisplayChange);
            if (btnCancelDisplay != null)    btnCancelDisplay.onClick.AddListener(HandleCancelDisplayClicked);

            OnDisplaySettingsChanged += HandleDisplaySettingsChanged;
            OnCountdownTick += HandleCountdownTick;
            OnCountdownFinished += HandleCountdownFinished;
        }

        public void UnbindUI()
        {
            if (toggleFullscreen != null)    toggleFullscreen.onValueChanged.RemoveListener(HandleFullscreenChanged);
            if (dropdownDisplayMode != null) dropdownDisplayMode.onValueChanged.RemoveListener(SetDisplayModeByIndex);
            if (dropdownResolution != null)  dropdownResolution.onValueChanged.RemoveListener(SetResolutionByIndex);
            if (btnApplyDisplay != null)     btnApplyDisplay.onClick.RemoveListener(ApplyDisplayChange);
            if (btnCancelDisplay != null)    btnCancelDisplay.onClick.RemoveListener(HandleCancelDisplayClicked);

            OnDisplaySettingsChanged -= HandleDisplaySettingsChanged;
            OnCountdownTick -= HandleCountdownTick;
            OnCountdownFinished -= HandleCountdownFinished;

            _updateToggleVisual = null;
            _onDisplayChanged = null;
        }

        public void SyncWithUI(Action<Toggle, bool> updateToggleVisual)
        {
            bool isFull = Screen.fullScreen;
            if (toggleFullscreen != null)
            {
                toggleFullscreen.SetIsOnWithoutNotify(isFull);
                updateToggleVisual?.Invoke(toggleFullscreen, isFull);
            }

            PopulateDisplayModeDropdown(dropdownDisplayMode);
            PopulateResolutionDropdown(dropdownResolution);
        }

        public void PopulateDisplayModeDropdown(TMP_Dropdown dropdown)
        {
            if (dropdown == null) return;

            dropdown.ClearOptions();
            dropdown.AddOptions(new List<string>(DisplayModeLabels));
            int modeIndex = Screen.fullScreenMode == FullScreenMode.Windowed ? 1 : (Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? 2 : 0);
            dropdown.SetValueWithoutNotify(modeIndex);
        }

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
                    if (seenKeys.Add(key)) list.Add(r);
                }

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
                    resOptions.Add(hz > 0 ? $"{r.width} x {r.height} @ {hz}Hz" : $"{r.width} x {r.height}");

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
                resOptions.Add(hz > 0 ? $"{current.width} x {current.height} @ {hz}Hz" : $"{current.width} x {current.height}");
            }

            dropdown.AddOptions(resOptions);
            dropdown.SetValueWithoutNotify(currentResIndex);
        }

        public void SetDisplayModeByIndex(int index)
        {
            FullScreenMode mode = index switch
            {
                1 => FullScreenMode.Windowed,
                2 => FullScreenMode.ExclusiveFullScreen,
                _ => FullScreenMode.FullScreenWindow
            };

            if (mode == Screen.fullScreenMode) return;
            StartDisplayConfirmationCountdown(Screen.width, Screen.height, mode, Screen.currentResolution.refreshRateRatio);
        }

        public void SetResolutionByIndex(int index)
        {
            if (index >= 0 && index < _uniqueResolutions.Count)
            {
                Resolution res = _uniqueResolutions[index];
                StartDisplayConfirmationCountdown(res.width, res.height, Screen.fullScreenMode, res.refreshRateRatio);
            }
        }

        public void ApplyResolutionDirect(int width, int height, RefreshRate refreshRate)
        {
            Screen.SetResolution(width, height, Screen.fullScreenMode, refreshRate);
            SaveDisplayPrefs(width, height, Screen.fullScreenMode, refreshRate);

            _isPendingConfirmation = false;
            StopCountdownCoroutine();

            OnDisplaySettingsChanged?.Invoke();
            OnCountdownFinished?.Invoke();
        }

        public void ApplyResolutionDirect(int width, int height)
        {
            Resolution target = FindClosestSupportedResolution(width, height, Screen.currentResolution.refreshRateRatio);
            ApplyResolutionDirect(target.width, target.height, target.refreshRateRatio);
        }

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

            StopCountdownCoroutine();
            _revertCountdownCoroutine = StartCoroutine(DisplayRevertCountdownRoutine(15));
            OnDisplaySettingsChanged?.Invoke();
        }

        public void StartDisplayConfirmationCountdown(int newWidth, int newHeight, FullScreenMode newMode)
        {
            Resolution target = FindClosestSupportedResolution(newWidth, newHeight, Screen.currentResolution.refreshRateRatio);
            StartDisplayConfirmationCountdown(target.width, target.height, newMode, target.refreshRateRatio);
        }

        public void ApplyDisplayChange()
        {
            StopCountdownCoroutine();
            _isPendingConfirmation = false;
            SaveDisplayPrefs(Screen.width, Screen.height, Screen.fullScreenMode, Screen.currentResolution.refreshRateRatio);

            OnDisplaySettingsChanged?.Invoke();
            OnCountdownFinished?.Invoke();
        }

        public void CancelDisplayChange()
        {
            StopCountdownCoroutine();

            if (_isPendingConfirmation)
            {
                _isPendingConfirmation = false;
                Screen.SetResolution(_previousResolution.width, _previousResolution.height, _previousDisplayMode, _previousResolution.refreshRateRatio);
            }

            OnDisplaySettingsChanged?.Invoke();
            OnCountdownFinished?.Invoke();
        }

        public void CancelIfPending()
        {
            if (_isPendingConfirmation) ApplyDisplayChange();
        }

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

        private void HandleFullscreenChanged(bool isFull)
        {
            SetFullscreenToggle(isFull);
            _updateToggleVisual?.Invoke(toggleFullscreen, isFull);
            if (dropdownDisplayMode != null)
                dropdownDisplayMode.SetValueWithoutNotify(isFull ? 0 : 1);
            _onDisplayChanged?.Invoke();
        }

        private void HandleCancelDisplayClicked()
        {
            CancelDisplayChange();
            SyncWithUI(_updateToggleVisual);
        }

        private void HandleDisplaySettingsChanged() => _onDisplayChanged?.Invoke();

        private void HandleCountdownTick(int secondsRemaining)
        {
            if (btnApplyDisplay != null) btnApplyDisplay.gameObject.SetActive(true);
            if (btnCancelDisplay != null) btnCancelDisplay.gameObject.SetActive(true);
            if (txtRevertCountdown != null)
            {
                txtRevertCountdown.gameObject.SetActive(true);
                txtRevertCountdown.text = $"<color=#FFCC00>Confirm keeping display settings? Will automatically revert after {secondsRemaining}s</color>";
            }
        }

        private void HandleCountdownFinished()
        {
            if (btnApplyDisplay != null) btnApplyDisplay.gameObject.SetActive(false);
            if (btnCancelDisplay != null) btnCancelDisplay.gameObject.SetActive(false);
            if (txtRevertCountdown != null) txtRevertCountdown.gameObject.SetActive(false);
        }

        private void StopCountdownCoroutine()
        {
            if (_revertCountdownCoroutine != null)
            {
                StopCoroutine(_revertCountdownCoroutine);
                _revertCountdownCoroutine = null;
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
                    double diff = Math.Abs(r.refreshRateRatio.value - targetHz);
                    if (diff < minDiff)
                    {
                        minDiff = diff;
                        bestMatch = r;
                        if (diff < 0.01) break;
                    }
                }
            }

            return minDiff < double.MaxValue ? bestMatch : Screen.currentResolution;
        }

        private IEnumerator DisplayRevertCountdownRoutine(int seconds)
        {
            for (int i = seconds; i > 0; i--)
            {
                OnCountdownTick?.Invoke(i);
                yield return new WaitForSecondsRealtime(1f);
            }

            CancelDisplayChange();
            SyncWithUI(_updateToggleVisual);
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
    }
}
