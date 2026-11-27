using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using OUTBREAK.Core;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Popup Cài Đặt (Settings Modal) - Tinh gọn chuẩn AAA UI Orchestrator:
    /// - Quản lý vòng đời UI: Mở/Đóng, Animation Glassmorphism mượt mà, chuyển Tab.
    /// - Điều phối các hành động cấp cao: Apply, Cancel, Reset Defaults, Thoát game, Đăng xuất.
    /// - Ủy thác (Delegate) toàn bộ logic chuyên biệt cho các Controller độc lập:
    ///   • AudioSettingsController: Master, Music, SFX.
    ///   • VoiceSettingsController: Micro, Vivox voice volume, Mic mode.
    ///   • DisplaySettingsController: Resolution, Display Mode, Revert countdown 15s.
    ///   • FrameRateManager: FPS Cap 30/60/90/120/Unlimited, VSync.
    ///   • GraphicsQualityManager: HDRP Presets, Shadows, Texture, LOD, AA.
    ///   • GraphicsSettingsUIBinder: Điền danh sách Dropdowns và Cập nhật Info Card.
    ///   • ControlsSettingsController: Sensitivity, Invert Y.
    ///   • AccountSettingsController: Firebase User, UID, Nickname, Google Link.
    /// </summary>
    [RequireComponent(typeof(DisplaySettingsController))]
    [RequireComponent(typeof(AudioSettingsController))]
    [RequireComponent(typeof(VoiceSettingsController))]
    [RequireComponent(typeof(ControlsSettingsController))]
    [RequireComponent(typeof(AccountSettingsController))]
    [RequireComponent(typeof(GraphicsSettingsUIBinder))]
    public class LobbySettingsModal : MonoBehaviour
    {
        // ── Constants & Pref Keys (Bảo tồn toàn bộ để tương thích ngược 100%) ──
        public const string PREF_MASTER_VOLUME     = AudioSettingsController.PREF_MASTER_VOLUME;
        public const string PREF_MUSIC_VOLUME      = AudioSettingsController.PREF_MUSIC_VOLUME;
        public const string PREF_SFX_VOLUME        = AudioSettingsController.PREF_SFX_VOLUME;
        public const string PREF_FULLSCREEN        = DisplaySettingsController.PREF_FULLSCREEN;
        public const string PREF_VSYNC             = FrameRateManager.PREF_VSYNC;
        public const string PREF_SHOW_FPS          = "Settings_ShowFPS";
        public const string PREF_MOUSE_SENSITIVITY = ControlsSettingsController.PREF_MOUSE_SENSITIVITY;
        public const string PREF_INVERT_Y          = ControlsSettingsController.PREF_INVERT_Y;
        public const string PREF_DISPLAY_MODE      = DisplaySettingsController.PREF_DISPLAY_MODE;
        public const string PREF_RESOLUTION_WIDTH  = DisplaySettingsController.PREF_RESOLUTION_WIDTH;
        public const string PREF_RESOLUTION_HEIGHT = DisplaySettingsController.PREF_RESOLUTION_HEIGHT;
        public const string PREF_REFRESH_RATE      = DisplaySettingsController.PREF_REFRESH_RATE;
        public const string PREF_FPS_CAP           = FrameRateManager.PREF_FPS_CAP;
        public const string PREF_GRAPHICS_PRESET   = GraphicsQualityManager.PREF_GRAPHICS_PRESET;

        public static LobbySettingsModal Instance { get; private set; }

        // ── Inspector Serialized Fields (Bảo tồn nguyên vẹn các trường của Prefab) ──
        [Header("Modal Windows & Panels")]
        [SerializeField] private GameObject dimBackground;
        [SerializeField] private RectTransform dialogCard;
        [SerializeField] private CanvasGroup dialogCanvasGroup;

        [Header("Sidebar Navigation Tabs")]
        [SerializeField] private Button tabBtnAccount;
        [SerializeField] private Button tabBtnAudio;
        [SerializeField] private Button tabBtnGraphics;
        [SerializeField] private Button tabBtnControls;

        [Header("Detail Content Panels")]
        [SerializeField] private GameObject panelAccount;
        [SerializeField] private GameObject panelAudio;
        [SerializeField] private GameObject panelGraphics;
        [SerializeField] private GameObject panelControls;

        [Header("Audio Controls")]
        [SerializeField] private Slider sliderMasterVolume;
        [SerializeField] private TextMeshProUGUI txtMasterVolumeValue;
        [SerializeField] private Slider sliderMusicVolume;
        [SerializeField] private TextMeshProUGUI txtMusicVolumeValue;
        [SerializeField] private Slider sliderSFXVolume;
        [SerializeField] private TextMeshProUGUI txtSFXVolumeValue;
        [SerializeField] private Slider sliderVoiceVolume;
        [SerializeField] private TextMeshProUGUI txtVoiceVolumeValue;
        [SerializeField] private Slider sliderMicVolume;
        [SerializeField] private TextMeshProUGUI txtMicVolumeValue;
        [SerializeField] private TMP_Dropdown dropdownMicMode;

        [Header("Display Controls")]
        [SerializeField] private Toggle toggleFullscreen;
        [SerializeField] private Toggle toggleVSync;
        [SerializeField] private Toggle toggleShowFPS;
        [SerializeField] private TMP_Dropdown dropdownDisplayMode;
        [SerializeField] private TMP_Dropdown dropdownResolution;
        [SerializeField] private TMP_Dropdown dropdownFPSCap;
        [SerializeField] private TMP_Dropdown dropdownGraphicsPreset;
        [SerializeField] private TMP_Dropdown dropdownShadowQuality;
        [SerializeField] private TMP_Dropdown dropdownTextureQuality;
        [SerializeField] private TMP_Dropdown dropdownAnisotropic;
        [SerializeField] private TMP_Dropdown dropdownLODDetail;
        [SerializeField] private TMP_Dropdown dropdownAntiAliasing;
        [SerializeField] private TextMeshProUGUI txtGraphicsInfo;
        [SerializeField] private Button btnApplyDisplay;
        [SerializeField] private Button btnCancelDisplay;
        [SerializeField] private TextMeshProUGUI txtRevertCountdown;

        [Header("Controls Settings")]
        [SerializeField] private Slider sliderMouseSensitivity;
        [SerializeField] private TextMeshProUGUI txtMouseSensitivityValue;
        [SerializeField] private Toggle toggleInvertY;

        [Header("Account Elements")]
        [SerializeField] private TextMeshProUGUI txtUsername;
        [SerializeField] private TextMeshProUGUI txtPlayerUID;
        [SerializeField] private Button btnCopyUID;
        [SerializeField] private TextMeshProUGUI txtNickname;
        [SerializeField] private Button btnEditNickname;
        [SerializeField] private TextMeshProUGUI txtGoogleStatus;
        [SerializeField] private Button btnLinkGoogle;
        [SerializeField] private TextMeshProUGUI txtLinkStatus;

        [Header("Action Buttons")]
        [SerializeField] private Button btnLogout;
        [SerializeField] private Button btnQuitGame;
        [SerializeField] private Button btnResetDefault;
        [SerializeField] private Button btnContinue;
        [SerializeField] private Button btnClose;
        [SerializeField] private Button btnCloseX;

        // ── Sub-Controllers ──────────────────────────────────────────────────
        private DisplaySettingsController _displayController;
        private AudioSettingsController _audioController;
        private VoiceSettingsController _voiceController;
        private ControlsSettingsController _controlsController;
        private AccountSettingsController _accountController;
        private GraphicsSettingsUIBinder _graphicsUIBinder;

        private Coroutine activeAnimation;
        private bool isExplicitlyOpened = false;
        private int currentTabIndex = 0;

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void Awake()
        {
            Instance = this;
            InitializeSubControllers();
            EnsureUIStructure();
            EnsureCanvasGroup();
            LoadAndApplySettings();
        }

        private void Start()
        {
            if (Application.isPlaying && !isExplicitlyOpened)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            EnsureCanvasGroup();
            BindListeners();
        }

        private void OnDisable()
        {
            UnbindListeners();
        }

        private void InitializeSubControllers()
        {
            _displayController  = GetComponent<DisplaySettingsController>()  ?? gameObject.AddComponent<DisplaySettingsController>();
            _audioController    = GetComponent<AudioSettingsController>()    ?? gameObject.AddComponent<AudioSettingsController>();
            _voiceController    = GetComponent<VoiceSettingsController>()    ?? gameObject.AddComponent<VoiceSettingsController>();
            _controlsController = GetComponent<ControlsSettingsController>() ?? gameObject.AddComponent<ControlsSettingsController>();
            _accountController  = GetComponent<AccountSettingsController>()  ?? gameObject.AddComponent<AccountSettingsController>();
            _graphicsUIBinder   = GetComponent<GraphicsSettingsUIBinder>()   ?? gameObject.AddComponent<GraphicsSettingsUIBinder>();
        }

        private void EnsureCanvasGroup()
        {
            if (dialogCard == null)
            {
                Transform card = transform.Find("Dialog_Card") ?? transform.Find("Card_Settings");
                if (card != null) dialogCard = card.GetComponent<RectTransform>();
                else dialogCard = GetComponent<RectTransform>();
            }

            if (dialogCard != null && dialogCanvasGroup == null)
            {
                dialogCanvasGroup = dialogCard.GetComponent<CanvasGroup>();
                if (dialogCanvasGroup == null)
                    dialogCanvasGroup = dialogCard.gameObject.AddComponent<CanvasGroup>();
            }
        }

        // ── Load & Initialize Settings ─────────────────────────────────────────

        public void LoadAndApplySettings()
        {
            // 1. Audio & Voice
            if (_audioController != null)
            {
                _audioController.InitializeFromPrefs();
                _audioController.SyncWithUI(sliderMasterVolume, txtMasterVolumeValue,
                                            sliderMusicVolume, txtMusicVolumeValue,
                                            sliderSFXVolume, txtSFXVolumeValue);
            }

            if (_voiceController != null)
            {
                _voiceController.InitializeFromPrefs();
                _voiceController.SyncWithUI(sliderVoiceVolume, txtVoiceVolumeValue,
                                            sliderMicVolume, txtMicVolumeValue,
                                            dropdownMicMode);
            }

            // 2. Display & Graphics & FPS
            if (_displayController != null)
            {
                _displayController.InitializeFromPrefs();
            }

            bool isFull = Screen.fullScreen;
            if (toggleFullscreen != null)
            {
                toggleFullscreen.SetIsOnWithoutNotify(isFull);
                UpdateToggleVisual(toggleFullscreen, isFull);
            }

            bool isVSync = PlayerPrefs.GetInt(PREF_VSYNC, FrameRateManager.DEFAULT_VSYNC ? 1 : 0) == 1;
            int savedFPS = PlayerPrefs.GetInt(PREF_FPS_CAP, (int)FrameRateManager.DEFAULT_FPS_CAP);
            FrameRateCap cap = FrameRateManager.ParseCap(savedFPS);
            FrameRateManager.ApplySettings(cap, isVSync, savePrefs: false);

            if (toggleVSync != null)
            {
                toggleVSync.SetIsOnWithoutNotify(isVSync);
                UpdateToggleVisual(toggleVSync, isVSync);
            }

            GraphicsQualityManager.ApplySettingsFromPrefs();
            PopulateDropdownOptions();
            UpdateGraphicsInfoCard();

            bool isShowFPS = PlayerPrefs.GetInt(PREF_SHOW_FPS, 0) == 1;
            if (toggleShowFPS != null)
            {
                toggleShowFPS.SetIsOnWithoutNotify(isShowFPS);
                UpdateToggleVisual(toggleShowFPS, isShowFPS);
            }

            // 3. Controls
            if (_controlsController != null)
            {
                _controlsController.InitializeFromPrefs();
                _controlsController.SyncWithUI(sliderMouseSensitivity, txtMouseSensitivityValue, toggleInvertY);
                if (toggleInvertY != null)
                    UpdateToggleVisual(toggleInvertY, _controlsController.CurrentInvertY);
            }
        }

        // ── Event Listeners Binding ────────────────────────────────────────────

        public void BindListeners()
        {
            UnbindListeners();

            // Tabs
            if (tabBtnAccount != null)   tabBtnAccount.onClick.AddListener(() => SelectTab(0));
            if (tabBtnAudio != null)     tabBtnAudio.onClick.AddListener(() => SelectTab(1));
            if (tabBtnGraphics != null)  tabBtnGraphics.onClick.AddListener(() => SelectTab(2));
            if (tabBtnControls != null)  tabBtnControls.onClick.AddListener(() => SelectTab(3));

            // Audio & Voice Handlers
            if (sliderMasterVolume != null) sliderMasterVolume.onValueChanged.AddListener(OnMasterVolumeChanged);
            if (sliderMusicVolume != null)  sliderMusicVolume.onValueChanged.AddListener(OnMusicVolumeChanged);
            if (sliderSFXVolume != null)    sliderSFXVolume.onValueChanged.AddListener(OnSFXVolumeChanged);
            if (sliderVoiceVolume != null)  sliderVoiceVolume.onValueChanged.AddListener(OnVoiceVolumeChanged);
            if (sliderMicVolume != null)    sliderMicVolume.onValueChanged.AddListener(OnMicVolumeChanged);
            if (dropdownMicMode != null)    dropdownMicMode.onValueChanged.AddListener(OnMicModeChanged);

            // Display & Graphics
            if (toggleFullscreen != null) toggleFullscreen.onValueChanged.AddListener(OnFullscreenChanged);
            if (toggleVSync != null)      toggleVSync.onValueChanged.AddListener(OnVSyncChanged);
            if (toggleShowFPS != null)    toggleShowFPS.onValueChanged.AddListener(OnShowFPSChanged);

            if (dropdownDisplayMode != null)    dropdownDisplayMode.onValueChanged.AddListener(OnDisplayModeDropdownChanged);
            if (dropdownResolution != null)     dropdownResolution.onValueChanged.AddListener(OnResolutionDropdownChanged);
            if (dropdownFPSCap != null)         dropdownFPSCap.onValueChanged.AddListener(OnFPSCapDropdownChanged);
            if (dropdownGraphicsPreset != null) dropdownGraphicsPreset.onValueChanged.AddListener(OnGraphicsPresetDropdownChanged);
            if (dropdownShadowQuality != null)  dropdownShadowQuality.onValueChanged.AddListener(OnShadowQualityDropdownChanged);
            if (dropdownTextureQuality != null) dropdownTextureQuality.onValueChanged.AddListener(OnTextureQualityDropdownChanged);
            if (dropdownAnisotropic != null)    dropdownAnisotropic.onValueChanged.AddListener(OnAnisoDropdownChanged);
            if (dropdownLODDetail != null)      dropdownLODDetail.onValueChanged.AddListener(OnLODDetailDropdownChanged);
            if (dropdownAntiAliasing != null)   dropdownAntiAliasing.onValueChanged.AddListener(OnAntiAliasingDropdownChanged);

            if (btnApplyDisplay != null)  btnApplyDisplay.onClick.AddListener(OnApplyDisplayClicked);
            if (btnCancelDisplay != null) btnCancelDisplay.onClick.AddListener(OnCancelDisplayClicked);

            if (_displayController != null)
            {
                _displayController.OnDisplaySettingsChanged += OnDisplayControllerSettingsChanged;
                _displayController.OnCountdownTick += OnDisplayCountdownTick;
                _displayController.OnCountdownFinished += OnDisplayCountdownFinished;
            }

            // Controls
            if (sliderMouseSensitivity != null) sliderMouseSensitivity.onValueChanged.AddListener(OnMouseSensitivityChanged);
            if (toggleInvertY != null)          toggleInvertY.onValueChanged.AddListener(OnInvertYChanged);

            // Account actions
            if (btnCopyUID != null)      btnCopyUID.onClick.AddListener(OnCopyUIDClicked);
            if (btnEditNickname != null) btnEditNickname.onClick.AddListener(OnEditNicknameClicked);
            if (btnLinkGoogle != null)   btnLinkGoogle.onClick.AddListener(OnLinkGoogleClicked);

            // Footer actions
            if (btnLogout != null)        btnLogout.onClick.AddListener(OnLogoutClicked);
            if (btnQuitGame != null)      btnQuitGame.onClick.AddListener(OnQuitGameClicked);
            if (btnResetDefault != null)  btnResetDefault.onClick.AddListener(OnResetDefaultClicked);
            if (btnContinue != null)      btnContinue.onClick.AddListener(Close);
            if (btnCloseX != null)        btnCloseX.onClick.AddListener(Close);
            if (btnClose != null && btnClose != btnContinue) btnClose.onClick.AddListener(Close);

            if (dimBackground != null)
            {
                Button dimBtn = dimBackground.GetComponent<Button>();
                if (dimBtn != null) dimBtn.onClick.AddListener(Close);
            }
        }

        public void UnbindListeners()
        {
            if (tabBtnAccount != null)   tabBtnAccount.onClick.RemoveAllListeners();
            if (tabBtnAudio != null)     tabBtnAudio.onClick.RemoveAllListeners();
            if (tabBtnGraphics != null)  tabBtnGraphics.onClick.RemoveAllListeners();
            if (tabBtnControls != null)  tabBtnControls.onClick.RemoveAllListeners();

            if (sliderMasterVolume != null) sliderMasterVolume.onValueChanged.RemoveListener(OnMasterVolumeChanged);
            if (sliderMusicVolume != null)  sliderMusicVolume.onValueChanged.RemoveListener(OnMusicVolumeChanged);
            if (sliderSFXVolume != null)    sliderSFXVolume.onValueChanged.RemoveListener(OnSFXVolumeChanged);
            if (sliderVoiceVolume != null)  sliderVoiceVolume.onValueChanged.RemoveListener(OnVoiceVolumeChanged);
            if (sliderMicVolume != null)    sliderMicVolume.onValueChanged.RemoveListener(OnMicVolumeChanged);
            if (dropdownMicMode != null)    dropdownMicMode.onValueChanged.RemoveListener(OnMicModeChanged);

            if (toggleFullscreen != null) toggleFullscreen.onValueChanged.RemoveListener(OnFullscreenChanged);
            if (toggleVSync != null)      toggleVSync.onValueChanged.RemoveListener(OnVSyncChanged);
            if (toggleShowFPS != null)    toggleShowFPS.onValueChanged.RemoveListener(OnShowFPSChanged);

            if (dropdownDisplayMode != null)    dropdownDisplayMode.onValueChanged.RemoveListener(OnDisplayModeDropdownChanged);
            if (dropdownResolution != null)     dropdownResolution.onValueChanged.RemoveListener(OnResolutionDropdownChanged);
            if (dropdownFPSCap != null)         dropdownFPSCap.onValueChanged.RemoveListener(OnFPSCapDropdownChanged);
            if (dropdownGraphicsPreset != null) dropdownGraphicsPreset.onValueChanged.RemoveListener(OnGraphicsPresetDropdownChanged);
            if (dropdownShadowQuality != null)  dropdownShadowQuality.onValueChanged.RemoveListener(OnShadowQualityDropdownChanged);
            if (dropdownTextureQuality != null) dropdownTextureQuality.onValueChanged.RemoveListener(OnTextureQualityDropdownChanged);
            if (dropdownAnisotropic != null)    dropdownAnisotropic.onValueChanged.RemoveListener(OnAnisoDropdownChanged);
            if (dropdownLODDetail != null)      dropdownLODDetail.onValueChanged.RemoveListener(OnLODDetailDropdownChanged);
            if (dropdownAntiAliasing != null)   dropdownAntiAliasing.onValueChanged.RemoveListener(OnAntiAliasingDropdownChanged);

            if (btnApplyDisplay != null)  btnApplyDisplay.onClick.RemoveAllListeners();
            if (btnCancelDisplay != null) btnCancelDisplay.onClick.RemoveAllListeners();

            if (_displayController != null)
            {
                _displayController.OnDisplaySettingsChanged -= OnDisplayControllerSettingsChanged;
                _displayController.OnCountdownTick -= OnDisplayCountdownTick;
                _displayController.OnCountdownFinished -= OnDisplayCountdownFinished;
            }

            if (sliderMouseSensitivity != null) sliderMouseSensitivity.onValueChanged.RemoveListener(OnMouseSensitivityChanged);
            if (toggleInvertY != null)          toggleInvertY.onValueChanged.RemoveListener(OnInvertYChanged);

            if (btnCopyUID != null)      btnCopyUID.onClick.RemoveAllListeners();
            if (btnEditNickname != null) btnEditNickname.onClick.RemoveAllListeners();
            if (btnLinkGoogle != null)   btnLinkGoogle.onClick.RemoveAllListeners();

            if (btnLogout != null)       btnLogout.onClick.RemoveAllListeners();
            if (btnQuitGame != null)     btnQuitGame.onClick.RemoveAllListeners();
            if (btnResetDefault != null) btnResetDefault.onClick.RemoveAllListeners();
            if (btnContinue != null)     btnContinue.onClick.RemoveAllListeners();
            if (btnCloseX != null)       btnCloseX.onClick.RemoveAllListeners();
            if (btnClose != null)        btnClose.onClick.RemoveAllListeners();

            if (dimBackground != null)
            {
                Button dimBtn = dimBackground.GetComponent<Button>();
                if (dimBtn != null) dimBtn.onClick.RemoveAllListeners();
            }
        }

        // ── Tab Management ─────────────────────────────────────────────────────

        public void SelectTab(int index)
        {
            currentTabIndex = index;

            if (panelAccount != null)   panelAccount.SetActive(index == 0);
            if (panelAudio != null)     panelAudio.SetActive(index == 1);
            if (panelGraphics != null)  panelGraphics.SetActive(index == 2);
            if (panelControls != null)  panelControls.SetActive(index == 3);

            UpdateTabButtonVisual(tabBtnAccount, index == 0);
            UpdateTabButtonVisual(tabBtnAudio, index == 1);
            UpdateTabButtonVisual(tabBtnGraphics, index == 2);
            UpdateTabButtonVisual(tabBtnControls, index == 3);

            if (index == 0) RefreshAccountUI();
        }

        private void UpdateTabButtonVisual(Button btn, bool isActive)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = isActive 
                    ? new Color(0f, 0.95f, 1f, 0.35f) 
                    : new Color(0.08f, 0.13f, 0.20f, 0.85f);
            }
            var txt = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null)
            {
                txt.color = isActive ? new Color(0f, 1f, 0.85f, 1f) : new Color(0.60f, 0.72f, 0.85f, 0.85f);
            }
            var indicator = btn.transform.Find("Indicator");
            if (indicator != null)
            {
                indicator.gameObject.SetActive(isActive);
            }
        }

        // ── Open / Close Management ────────────────────────────────────────────

        public void Open()
        {
            isExplicitlyOpened = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            EnsureUIStructure();
            EnsureCanvasGroup();
            LoadAndApplySettings();
            BindListeners();

            if (dimBackground != null) dimBackground.SetActive(true);
            if (dialogCard != null)
            {
                dialogCard.gameObject.SetActive(true);
                dialogCard.localScale = Vector3.one;
            }

            if (dialogCanvasGroup != null)
            {
                dialogCanvasGroup.alpha = 1f;
                dialogCanvasGroup.interactable = true;
                dialogCanvasGroup.blocksRaycasts = true;
            }

            bool inGame = SceneManager.GetActiveScene().name.Contains("Map") || (OUTBREAK.UI.GamePauseUI.IsGamePaused);
            bool inRoom = LobbyCoordinator.Instance != null && LobbyCoordinator.Instance.IsInRoom;

            if (tabBtnAccount != null) tabBtnAccount.gameObject.SetActive(!inGame);
            if (btnLogout != null)     btnLogout.gameObject.SetActive(!inGame);

            if (btnQuitGame != null)
            {
                var txt = btnQuitGame.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null)
                {
                    if (inGame) txt.text = "LEAVE MATCH";
                    else if (inRoom) txt.text = "EXIT ROOM";
                    else txt.text = "EXIT GAME";
                }
            }

            SelectTab(inGame ? 1 : 0);

            if (dialogCard != null)
            {
                if (activeAnimation != null) StopCoroutine(activeAnimation);
                activeAnimation = StartCoroutine(AnimateOpen());
            }
        }

        public void Close()
        {
            if (_displayController != null && _displayController.IsPendingConfirmation)
            {
                _displayController.ApplyDisplayChange();
            }

            PlayerPrefs.Save();

            if (activeAnimation != null)
            {
                StopCoroutine(activeAnimation);
                activeAnimation = null;
            }

            EnsureCanvasGroup();
            if (dialogCard != null) dialogCard.localScale = Vector3.one;
            if (dialogCanvasGroup != null) dialogCanvasGroup.alpha = 1f;

            gameObject.SetActive(false);
            if (dimBackground != null) dimBackground.SetActive(false);
        }

        private IEnumerator AnimateOpen()
        {
            if (dialogCard == null) yield break;

            EnsureCanvasGroup();
            float duration = 0.14f;
            float elapsed = 0f;

            dialogCard.localScale = Vector3.one * 0.95f;
            if (dialogCanvasGroup != null) dialogCanvasGroup.alpha = 0.5f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.Sin(t * Mathf.PI * 0.5f);

                dialogCard.localScale = Vector3.LerpUnclamped(Vector3.one * 0.95f, Vector3.one, smoothT);
                if (dialogCanvasGroup != null)
                    dialogCanvasGroup.alpha = Mathf.Lerp(0.5f, 1f, smoothT);

                yield return null;
            }

            dialogCard.localScale = Vector3.one;
            if (dialogCanvasGroup != null)
            {
                dialogCanvasGroup.alpha = 1f;
                dialogCanvasGroup.interactable = true;
                dialogCanvasGroup.blocksRaycasts = true;
            }

            activeAnimation = null;
        }

        // ── Audio & Voice Delegation Handlers ──────────────────────────────────

        private void OnMasterVolumeChanged(float val)
        {
            _audioController?.SetMasterVolume(val);
            txtMasterVolumeValue?.SetText($"{Mathf.RoundToInt(val * 100f)}%");
        }

        private void OnMusicVolumeChanged(float val)
        {
            _audioController?.SetMusicVolume(val);
            txtMusicVolumeValue?.SetText($"{Mathf.RoundToInt(val * 100f)}%");
        }

        private void OnSFXVolumeChanged(float val)
        {
            _audioController?.SetSFXVolume(val);
            txtSFXVolumeValue?.SetText($"{Mathf.RoundToInt(val * 100f)}%");
        }

        private void OnVoiceVolumeChanged(float val)
        {
            _voiceController?.SetVoiceVolume(val);
            txtVoiceVolumeValue?.SetText($"{Mathf.RoundToInt(val * 100)}%");
        }

        private void OnMicVolumeChanged(float val)
        {
            _voiceController?.SetMicVolume(val);
            txtMicVolumeValue?.SetText($"{Mathf.RoundToInt(val * 100)}%");
        }

        private void OnMicModeChanged(int modeIdx)
        {
            _voiceController?.SetMicMode(modeIdx);
        }

        // ── Display & Graphics Handlers ────────────────────────────────────────

        private void OnFullscreenChanged(bool isFull)
        {
            _displayController?.SetFullscreenToggle(isFull);
            UpdateToggleVisual(toggleFullscreen, isFull);
            if (dropdownDisplayMode != null)
            {
                dropdownDisplayMode.SetValueWithoutNotify(isFull ? 0 : 1);
            }
            UpdateGraphicsInfoCard();
        }

        private void OnVSyncChanged(bool isOn)
        {
            PlayerPrefs.SetInt(PREF_VSYNC, isOn ? 1 : 0);
            FrameRateManager.ApplySettings(FrameRateManager.CurrentCap, isOn);
            UpdateToggleVisual(toggleVSync, isOn);
            UpdateGraphicsInfoCard();
        }

        private void OnShowFPSChanged(bool isOn)
        {
            PlayerPrefs.SetInt(PREF_SHOW_FPS, isOn ? 1 : 0);
            UpdateToggleVisual(toggleShowFPS, isOn);
            if (OUTBREAK.UI.FPSCounter.Instance != null)
            {
                OUTBREAK.UI.FPSCounter.Instance.SetVisibility(isOn);
            }
        }

        private void OnDisplayModeDropdownChanged(int index) => _displayController?.SetDisplayModeByIndex(index);
        private void OnResolutionDropdownChanged(int index)  => _displayController?.SetResolutionByIndex(index);

        public void OnApplyDisplayClicked()  => _displayController?.ApplyDisplayChange();
        public void OnCancelDisplayClicked()
        {
            _displayController?.CancelDisplayChange();
            PopulateDropdownOptions();
        }

        private void OnDisplayControllerSettingsChanged() => UpdateGraphicsInfoCard();

        private void OnDisplayCountdownTick(int secondsRemaining)
        {
            if (btnApplyDisplay != null) btnApplyDisplay.gameObject.SetActive(true);
            if (btnCancelDisplay != null) btnCancelDisplay.gameObject.SetActive(true);
            if (txtRevertCountdown != null)
            {
                txtRevertCountdown.gameObject.SetActive(true);
                txtRevertCountdown.text = $"<color=#FFCC00>Confirm keeping display settings? Will automatically revert after {secondsRemaining}s</color>";
            }
        }

        private void OnDisplayCountdownFinished()
        {
            if (btnApplyDisplay != null) btnApplyDisplay.gameObject.SetActive(false);
            if (btnCancelDisplay != null) btnCancelDisplay.gameObject.SetActive(false);
            if (txtRevertCountdown != null) txtRevertCountdown.gameObject.SetActive(false);
        }

        private void OnFPSCapDropdownChanged(int index)
        {
            if (index >= 0 && index < GraphicsSettingsUIBinder.FpsCapValues.Length)
            {
                int val = GraphicsSettingsUIBinder.FpsCapValues[index];
                FrameRateCap cap = FrameRateManager.ParseCap(val);
                bool currentVSync = PlayerPrefs.GetInt(PREF_VSYNC, 0) == 1;
                FrameRateManager.ApplySettings(cap, currentVSync);
                UpdateGraphicsInfoCard();
            }
        }

        private void OnGraphicsPresetDropdownChanged(int index)
        {
            GraphicsPreset preset = (GraphicsPreset)Mathf.Clamp(index, 0, 5);
            GraphicsQualityManager.ApplyPreset(preset);
            _graphicsUIBinder?.SyncQualityDropdownsWithCurrent(dropdownShadowQuality, dropdownTextureQuality, dropdownAnisotropic, dropdownLODDetail, dropdownAntiAliasing);
            UpdateGraphicsInfoCard();
        }

        private void OnShadowQualityDropdownChanged(int index)
        {
            ShadowQualityLevel level = (ShadowQualityLevel)Mathf.Clamp(index, 0, 2);
            float dist = level == ShadowQualityLevel.Low ? 20f : (level == ShadowQualityLevel.Medium ? 35f : 60f);
            GraphicsQualityManager.ApplyCustomSettings(dist, level, GraphicsQualityManager.CurrentTextureQuality, QualitySettings.lodBias, QualitySettings.anisotropicFiltering, GraphicsQualityManager.CurrentAntiAliasing);
            _graphicsUIBinder?.SyncPresetDropdownToCustom(dropdownGraphicsPreset);
            UpdateGraphicsInfoCard();
        }

        private void OnTextureQualityDropdownChanged(int index)
        {
            int mip = Mathf.Clamp(index, 0, 2);
            GraphicsQualityManager.ApplyCustomSettings(QualitySettings.shadowDistance, GraphicsQualityManager.CurrentShadowQuality, mip, QualitySettings.lodBias, QualitySettings.anisotropicFiltering, GraphicsQualityManager.CurrentAntiAliasing);
            _graphicsUIBinder?.SyncPresetDropdownToCustom(dropdownGraphicsPreset);
            UpdateGraphicsInfoCard();
        }

        private void OnAnisoDropdownChanged(int index)
        {
            AnisotropicFiltering aniso = (AnisotropicFiltering)Mathf.Clamp(index, 0, 2);
            GraphicsQualityManager.ApplyCustomSettings(QualitySettings.shadowDistance, GraphicsQualityManager.CurrentShadowQuality, GraphicsQualityManager.CurrentTextureQuality, QualitySettings.lodBias, aniso, GraphicsQualityManager.CurrentAntiAliasing);
            _graphicsUIBinder?.SyncPresetDropdownToCustom(dropdownGraphicsPreset);
            UpdateGraphicsInfoCard();
        }

        private void OnLODDetailDropdownChanged(int index)
        {
            float lod = index == 0 ? 0.6f : (index == 1 ? 1.0f : 1.5f);
            GraphicsQualityManager.ApplyCustomSettings(QualitySettings.shadowDistance, GraphicsQualityManager.CurrentShadowQuality, GraphicsQualityManager.CurrentTextureQuality, lod, QualitySettings.anisotropicFiltering, GraphicsQualityManager.CurrentAntiAliasing);
            _graphicsUIBinder?.SyncPresetDropdownToCustom(dropdownGraphicsPreset);
            UpdateGraphicsInfoCard();
        }

        private void OnAntiAliasingDropdownChanged(int index)
        {
            AntiAliasingMode aa = (AntiAliasingMode)Mathf.Clamp(index, 0, 3);
            GraphicsQualityManager.ApplyCustomSettings(QualitySettings.shadowDistance, GraphicsQualityManager.CurrentShadowQuality, GraphicsQualityManager.CurrentTextureQuality, QualitySettings.lodBias, QualitySettings.anisotropicFiltering, aa);
            _graphicsUIBinder?.SyncPresetDropdownToCustom(dropdownGraphicsPreset);
            UpdateGraphicsInfoCard();
        }

        private void PopulateDropdownOptions()
        {
            _graphicsUIBinder?.PopulateDropdownOptions(_displayController, dropdownDisplayMode, dropdownResolution, dropdownFPSCap, dropdownGraphicsPreset, dropdownShadowQuality, dropdownTextureQuality, dropdownAnisotropic, dropdownLODDetail, dropdownAntiAliasing);
        }

        private void UpdateGraphicsInfoCard()
        {
            _graphicsUIBinder?.UpdateGraphicsInfoCard(txtGraphicsInfo);
        }

        private void UpdateToggleVisual(bool isFull) => UpdateToggleVisual(toggleFullscreen, isFull);

        private void UpdateToggleVisual(Toggle toggle, bool isOn)
        {
            if (toggle == null) return;

            Transform bg = toggle.transform.Find("Background");
            if (bg != null)
            {
                RectTransform bgRT = bg.GetComponent<RectTransform>();
                if (bgRT != null)
                {
                    bgRT.sizeDelta = new Vector2(26f, 26f);
                }

                Image bgImg = bg.GetComponent<Image>();
                if (bgImg != null)
                {
                    bgImg.color = new Color(0.04f, 0.08f, 0.14f, 0.95f);
                }

                Transform check = bg.Find("Checkmark");
                if (check == null)
                {
                    Transform handle = bg.Find("Handle") ?? toggle.transform.Find("Handle");
                    if (handle != null)
                    {
                        handle.SetParent(bg, false);
                        handle.name = "Checkmark";
                        check = handle;
                    }
                }

                if (check != null)
                {
                    RectTransform cRT = check.GetComponent<RectTransform>();
                    if (cRT != null)
                    {
                        cRT.anchorMin = Vector2.zero;
                        cRT.anchorMax = Vector2.one;
                        cRT.pivot = new Vector2(0.5f, 0.5f);
                        cRT.anchoredPosition = Vector2.zero;
                        cRT.sizeDelta = new Vector2(-6f, -6f);
                    }

                    Image cImg = check.GetComponent<Image>();
                    if (cImg != null)
                    {
                        cImg.type = Image.Type.Sliced;
                        cImg.preserveAspect = false;
                        cImg.color = new Color(0f, 0.95f, 1f, 1f);
                        cImg.raycastTarget = false;
                        toggle.graphic = cImg;
                    }

                    check.gameObject.SetActive(isOn);
                }
                else
                {
                    if (toggle.graphic != null)
                    {
                        toggle.graphic.gameObject.SetActive(isOn);
                    }
                }
            }
            else
            {
                if (toggle.graphic != null)
                {
                    toggle.graphic.gameObject.SetActive(isOn);
                }
            }
        }

        // ── Controls Settings Handlers ─────────────────────────────────────────

        private void OnMouseSensitivityChanged(float val)
        {
            _controlsController?.SetSensitivity(val);
            txtMouseSensitivityValue?.SetText(val.ToString("F1"));
        }

        private void OnInvertYChanged(bool isOn)
        {
            _controlsController?.SetInvertY(isOn);
            UpdateToggleVisual(toggleInvertY, isOn);
        }

        // ── Account Settings Handlers ──────────────────────────────────────────

        public void RefreshAccountUI()
        {
            _accountController?.RefreshAccountUI(txtUsername, txtPlayerUID, txtNickname, txtGoogleStatus, btnLinkGoogle);
        }

        private void OnCopyUIDClicked()
        {
            _accountController?.CopyUIDToClipboard(txtPlayerUID, txtLinkStatus);
        }

        private void OnEditNicknameClicked()
        {
            Close();
            if (LobbyNicknameModal.Instance != null)
            {
                LobbyNicknameModal.Instance.Open();
            }
            else
            {
                var modal = FindFirstObjectByType<LobbyNicknameModal>(FindObjectsInactive.Include);
                if (modal != null) modal.Open();
            }
        }

        private void OnLinkGoogleClicked()
        {
            _accountController?.LinkGoogle(btnLinkGoogle, txtLinkStatus, RefreshAccountUI);
        }

        // ── Footer Action Handlers ─────────────────────────────────────────────

        public void OnLogoutClicked()
        {
            Close();
            if (FirebaseAuthManager.Instance != null) FirebaseAuthManager.Instance.Logout();
            SceneManager.LoadScene(FirebaseAuthManager.ResolveLoginSceneName());
        }

        public void OnQuitGameClicked()
        {
            PlayerPrefs.Save();
            bool inGame = SceneManager.GetActiveScene().name.Contains("Map") || (OUTBREAK.UI.GamePauseUI.IsGamePaused);
            bool inRoom = LobbyCoordinator.Instance != null && LobbyCoordinator.Instance.IsInRoom;

            if (inGame)
            {
                Close();
                if (NetWorkManager.Instance != null) NetWorkManager.Instance.Disconnect();
                else SceneManager.LoadScene(Application.CanStreamedLevelBeLoaded("Trieu_Lobby_V3") ? "Trieu_Lobby_V3" : "Trieu_Lobby_V2");
            }
            else if (inRoom)
            {
                Close();
                LobbyCoordinator.Instance.LeaveRoom();
            }
            else
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }

        public void OnResetDefaultClicked()
        {
            _audioController?.ResetDefaults();
            _voiceController?.ResetDefaults();
            _controlsController?.ResetDefaults();
            _displayController?.ResetDefaults();

            PlayerPrefs.DeleteKey(PREF_SHOW_FPS);
            PlayerPrefs.DeleteKey(PREF_FPS_CAP);
            PlayerPrefs.DeleteKey(PREF_GRAPHICS_PRESET);
            PlayerPrefs.DeleteKey(GraphicsQualityManager.PREF_SHADOW_QUALITY);
            PlayerPrefs.DeleteKey(GraphicsQualityManager.PREF_SHADOW_DISTANCE);
            PlayerPrefs.DeleteKey(GraphicsQualityManager.PREF_TEXTURE_QUALITY);
            PlayerPrefs.DeleteKey(GraphicsQualityManager.PREF_LOD_BIAS);
            PlayerPrefs.DeleteKey(GraphicsQualityManager.PREF_ANISO_FILTERING);
            PlayerPrefs.DeleteKey(GraphicsQualityManager.PREF_ANTI_ALIASING);

            FrameRateManager.ApplySettings(FrameRateManager.DEFAULT_FPS_CAP, FrameRateManager.DEFAULT_VSYNC);
            GraphicsQualityManager.ApplyPreset(GraphicsQualityManager.DEFAULT_PRESET);

            LoadAndApplySettings();
        }

        // ── UI Reference Wire Helper ───────────────────────────────────────────

        public void EnsureUIStructure()
        {
            if (dialogCard == null)
            {
                Transform card = transform.Find("Dialog_Card") ?? transform.Find("Card_Settings") ?? transform.Find("Panel_Settings");
                if (card != null) dialogCard = card.GetComponent<RectTransform>();
                else dialogCard = GetComponent<RectTransform>();
            }

            if (dimBackground == null)
            {
                Transform dim = transform.Find("Dim_Background") ?? transform.Find("Overlay_Dark");
                if (dim != null) dimBackground = dim.gameObject;
            }

            if (dialogCard != null)
            {
                // Sidebar Tabs
                if (tabBtnAccount == null) tabBtnAccount = dialogCard.Find("Content_Area/Sidebar_Tabs/Tab_Btn_Account")?.GetComponent<Button>();
                if (tabBtnAudio == null) tabBtnAudio = dialogCard.Find("Content_Area/Sidebar_Tabs/Tab_Btn_Audio")?.GetComponent<Button>();
                if (tabBtnGraphics == null) tabBtnGraphics = dialogCard.Find("Content_Area/Sidebar_Tabs/Tab_Btn_Graphics")?.GetComponent<Button>();
                if (tabBtnControls == null) tabBtnControls = dialogCard.Find("Content_Area/Sidebar_Tabs/Tab_Btn_Controls")?.GetComponent<Button>();

                // Panels
                if (panelAccount == null) panelAccount = dialogCard.Find("Content_Area/Panels_Container/Panel_Account")?.gameObject;
                if (panelAudio == null) panelAudio = dialogCard.Find("Content_Area/Panels_Container/Panel_Audio")?.gameObject;
                if (panelGraphics == null) panelGraphics = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics")?.gameObject;
                if (panelControls == null) panelControls = dialogCard.Find("Content_Area/Panels_Container/Panel_Controls")?.gameObject;

                // Audio
                if (sliderMasterVolume == null) sliderMasterVolume = dialogCard.GetComponentInChildren<Slider>(true);
                if (txtMasterVolumeValue == null && sliderMasterVolume != null) txtMasterVolumeValue = sliderMasterVolume.GetComponentInChildren<TextMeshProUGUI>(true);
                if (sliderVoiceVolume == null) sliderVoiceVolume = dialogCard.Find("Content_Area/Panels_Container/Panel_Audio/Content/Slider_VoiceVolume")?.GetComponent<Slider>();
                if (txtVoiceVolumeValue == null && sliderVoiceVolume != null) txtVoiceVolumeValue = sliderVoiceVolume.GetComponentInChildren<TextMeshProUGUI>(true);
                if (sliderMicVolume == null) sliderMicVolume = dialogCard.Find("Content_Area/Panels_Container/Panel_Audio/Content/Slider_MicVolume")?.GetComponent<Slider>();
                if (txtMicVolumeValue == null && sliderMicVolume != null) txtMicVolumeValue = sliderMicVolume.GetComponentInChildren<TextMeshProUGUI>(true);
                if (dropdownMicMode == null) dropdownMicMode = dialogCard.Find("Content_Area/Panels_Container/Panel_Audio/Content/Row_MicMode/Dropdown_MicMode")?.GetComponent<TMP_Dropdown>();

                // Display
                if (toggleFullscreen == null) toggleFullscreen = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Toggle_Fullscreen")?.GetComponent<Toggle>() ?? dialogCard.GetComponentInChildren<Toggle>(true);
                if (toggleVSync == null) toggleVSync = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Toggle_VSync")?.GetComponent<Toggle>();
                if (toggleShowFPS == null) toggleShowFPS = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Toggle_ShowFPS")?.GetComponent<Toggle>();
                if (dropdownDisplayMode == null) dropdownDisplayMode = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Dropdown_DisplayMode")?.GetComponent<TMP_Dropdown>();
                if (dropdownResolution == null) dropdownResolution = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Dropdown_Resolution")?.GetComponent<TMP_Dropdown>();
                if (dropdownFPSCap == null) dropdownFPSCap = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Dropdown_FPSCap")?.GetComponent<TMP_Dropdown>();
                if (dropdownGraphicsPreset == null) dropdownGraphicsPreset = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Dropdown_GraphicsPreset")?.GetComponent<TMP_Dropdown>();
                if (dropdownShadowQuality == null) dropdownShadowQuality = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Dropdown_ShadowQuality")?.GetComponent<TMP_Dropdown>();
                if (dropdownTextureQuality == null) dropdownTextureQuality = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Dropdown_TextureQuality")?.GetComponent<TMP_Dropdown>();
                if (dropdownAnisotropic == null) dropdownAnisotropic = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Dropdown_Anisotropic")?.GetComponent<TMP_Dropdown>();
                if (dropdownLODDetail == null) dropdownLODDetail = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Dropdown_LODDetail")?.GetComponent<TMP_Dropdown>();
                if (dropdownAntiAliasing == null) dropdownAntiAliasing = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Dropdown_AntiAliasing")?.GetComponent<TMP_Dropdown>();
                if (txtGraphicsInfo == null) txtGraphicsInfo = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Card_GraphicsInfo/Text")?.GetComponent<TextMeshProUGUI>();
                if (btnApplyDisplay == null) btnApplyDisplay = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Btn_ApplyDisplay")?.GetComponent<Button>();
                if (btnCancelDisplay == null) btnCancelDisplay = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Btn_CancelDisplay")?.GetComponent<Button>();
                if (txtRevertCountdown == null) txtRevertCountdown = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Txt_RevertCountdown")?.GetComponent<TextMeshProUGUI>();

                // Controls
                if (sliderMouseSensitivity == null)
                {
                    Transform s = dialogCard.Find("Content_Area/Panels_Container/Panel_Controls/Slider_MouseSensitivity");
                    if (s != null) sliderMouseSensitivity = s.GetComponent<Slider>();
                }
                if (txtMouseSensitivityValue == null && sliderMouseSensitivity != null)
                {
                    txtMouseSensitivityValue = sliderMouseSensitivity.GetComponentInChildren<TextMeshProUGUI>(true);
                }
                if (toggleInvertY == null) toggleInvertY = dialogCard.Find("Content_Area/Panels_Container/Panel_Controls/Toggle_InvertY")?.GetComponent<Toggle>();

                // Account
                if (txtUsername == null) txtUsername = dialogCard.Find("Content_Area/Panels_Container/Panel_Account/Row_Username/Txt_UsernameValue")?.GetComponent<TextMeshProUGUI>();
                if (txtPlayerUID == null) txtPlayerUID = dialogCard.Find("Content_Area/Panels_Container/Panel_Account/Row_UID/Txt_UIDValue")?.GetComponent<TextMeshProUGUI>();
                if (btnCopyUID == null) btnCopyUID = dialogCard.Find("Content_Area/Panels_Container/Panel_Account/Row_UID/Btn_CopyUID")?.GetComponent<Button>();
                if (txtNickname == null) txtNickname = dialogCard.Find("Content_Area/Panels_Container/Panel_Account/Row_Nickname/Txt_NicknameValue")?.GetComponent<TextMeshProUGUI>();
                if (btnEditNickname == null) btnEditNickname = dialogCard.Find("Content_Area/Panels_Container/Panel_Account/Row_Nickname/Btn_EditNickname")?.GetComponent<Button>();
                if (txtGoogleStatus == null) txtGoogleStatus = dialogCard.Find("Content_Area/Panels_Container/Panel_Account/Row_Google/Txt_GoogleStatus")?.GetComponent<TextMeshProUGUI>();
                if (btnLinkGoogle == null) btnLinkGoogle = dialogCard.Find("Content_Area/Panels_Container/Panel_Account/Row_Google/Btn_LinkGoogle")?.GetComponent<Button>();
                if (txtLinkStatus == null) txtLinkStatus = dialogCard.Find("Content_Area/Panels_Container/Panel_Account/Txt_LinkStatus")?.GetComponent<TextMeshProUGUI>();

                // Footer Actions
                if (btnLogout == null) btnLogout = dialogCard.Find("Footer_Action_Bar/Left_Actions/Btn_Logout")?.GetComponent<Button>();
                if (btnQuitGame == null) btnQuitGame = dialogCard.Find("Footer_Action_Bar/Left_Actions/Btn_QuitGame")?.GetComponent<Button>() ?? dialogCard.Find("Btn_QuitGame")?.GetComponent<Button>();
                if (btnResetDefault == null) btnResetDefault = dialogCard.Find("Footer_Action_Bar/Right_Actions/Btn_ResetDefault")?.GetComponent<Button>();
                if (btnContinue == null) btnContinue = dialogCard.Find("Footer_Action_Bar/Right_Actions/Btn_ApplyClose")?.GetComponent<Button>() ?? dialogCard.Find("Btn_Continue")?.GetComponent<Button>();
                if (btnCloseX == null) btnCloseX = dialogCard.Find("Header_Bar/Btn_CloseX")?.GetComponent<Button>() ?? dialogCard.Find("Btn_CloseX")?.GetComponent<Button>();
            }

            EnsureCanvasGroup();
        }
    }
}
