using System.Collections;
using OUTBREAK.Core;
using OUTBREAK.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    [RequireComponent(typeof(DisplaySettingsController))]
    [RequireComponent(typeof(AudioSettingsController))]
    [RequireComponent(typeof(VoiceSettingsController))]
    [RequireComponent(typeof(ControlsSettingsController))]
    [RequireComponent(typeof(AccountSettingsController))]
    [RequireComponent(typeof(GraphicsSettingsUIBinder))]
    public class LobbySettingsModal : MonoBehaviour
    {
        public const string PREF_MASTER_VOLUME     = AudioSettingsController.PREF_MASTER_VOLUME;
        public const string PREF_MUSIC_VOLUME      = AudioSettingsController.PREF_MUSIC_VOLUME;
        public const string PREF_SFX_VOLUME        = AudioSettingsController.PREF_SFX_VOLUME;
        public const string PREF_FULLSCREEN        = DisplaySettingsController.PREF_FULLSCREEN;
        public const string PREF_VSYNC             = FrameRateManager.PREF_VSYNC;
        public const string PREF_SHOW_FPS          = GraphicsSettingsUIBinder.PREF_SHOW_FPS;
        public const string PREF_MOUSE_SENSITIVITY = ControlsSettingsController.PREF_MOUSE_SENSITIVITY;
        public const string PREF_INVERT_Y          = ControlsSettingsController.PREF_INVERT_Y;
        public const string PREF_DISPLAY_MODE      = DisplaySettingsController.PREF_DISPLAY_MODE;
        public const string PREF_RESOLUTION_WIDTH  = DisplaySettingsController.PREF_RESOLUTION_WIDTH;
        public const string PREF_RESOLUTION_HEIGHT = DisplaySettingsController.PREF_RESOLUTION_HEIGHT;
        public const string PREF_REFRESH_RATE      = DisplaySettingsController.PREF_REFRESH_RATE;
        public const string PREF_FPS_CAP           = FrameRateManager.PREF_FPS_CAP;
        public const string PREF_GRAPHICS_PRESET   = GraphicsQualityManager.PREF_GRAPHICS_PRESET;

        public static LobbySettingsModal Instance { get; private set; }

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

        [Header("Action Buttons")]
        [SerializeField] private Button btnLogout;
        [SerializeField] private Button btnQuitGame;
        [SerializeField] private Button btnResetDefault;
        [SerializeField] private Button btnContinue;
        [SerializeField] private Button btnClose;
        [SerializeField] private Button btnCloseX;

        private DisplaySettingsController _displayController;
        private AudioSettingsController _audioController;
        private VoiceSettingsController _voiceController;
        private ControlsSettingsController _controlsController;
        private AccountSettingsController _accountController;
        private GraphicsSettingsUIBinder _graphicsUIBinder;

        private Coroutine activeAnimation;
        private bool isExplicitlyOpened;
        private Vector3 _baseDialogScale = Vector3.one;
        private bool _baseScaleCaptured;

        private void Awake()
        {
            Instance = this;
            CaptureBaseDialogScale();
            InitializeSubControllers();
            LoadAndApplySettings();
        }

        private void CaptureBaseDialogScale()
        {
            if (!_baseScaleCaptured && dialogCard != null && dialogCard.localScale != Vector3.zero)
            {
                _baseDialogScale = dialogCard.localScale;
                _baseScaleCaptured = true;
            }
        }

        private void Start()
        {
            if (Application.isPlaying && !isExplicitlyOpened)
                gameObject.SetActive(false);
        }

        private void OnEnable() => BindListeners();
        private void OnDisable() => UnbindListeners();

        private void InitializeSubControllers()
        {
            _displayController  = GetComponent<DisplaySettingsController>();
            _audioController    = GetComponent<AudioSettingsController>();
            _voiceController    = GetComponent<VoiceSettingsController>();
            _controlsController = GetComponent<ControlsSettingsController>();
            _accountController  = GetComponent<AccountSettingsController>();
            _graphicsUIBinder   = GetComponent<GraphicsSettingsUIBinder>();
        }

        public void LoadAndApplySettings()
        {
            if (_audioController != null)
            {
                _audioController.InitializeFromPrefs();
                _audioController.SyncWithUI();
            }

            if (_voiceController != null)
            {
                _voiceController.InitializeFromPrefs();
                _voiceController.SyncWithUI();
            }

            _displayController?.InitializeFromPrefs();
            _graphicsUIBinder?.InitializeFromPrefs();
            _graphicsUIBinder?.SyncWithUI(_displayController, UpdateToggleVisual);

            if (_controlsController != null)
            {
                _controlsController.InitializeFromPrefs();
                _controlsController.SyncWithUI(UpdateToggleVisual);
            }
        }

        public void BindListeners()
        {
            UnbindListeners();

            if (tabBtnAccount != null)  tabBtnAccount.onClick.AddListener(() => SelectTab(0));
            if (tabBtnAudio != null)    tabBtnAudio.onClick.AddListener(() => SelectTab(1));
            if (tabBtnGraphics != null) tabBtnGraphics.onClick.AddListener(() => SelectTab(2));
            if (tabBtnControls != null) tabBtnControls.onClick.AddListener(() => SelectTab(3));

            _audioController?.BindUI();
            _voiceController?.BindUI();
            _displayController?.BindUI(UpdateToggleVisual, OnDisplaySettingsUpdated);
            _graphicsUIBinder?.BindUI(UpdateToggleVisual);
            _controlsController?.BindUI(UpdateToggleVisual);
            _accountController?.BindUI(OnEditNicknameClicked);

            if (btnLogout != null)       btnLogout.onClick.AddListener(OnLogoutClicked);
            if (btnQuitGame != null)     btnQuitGame.onClick.AddListener(OnQuitGameClicked);
            if (btnResetDefault != null) btnResetDefault.onClick.AddListener(OnResetDefaultClicked);
            if (btnContinue != null)     btnContinue.onClick.AddListener(Close);
            if (btnCloseX != null)       btnCloseX.onClick.AddListener(Close);
            if (btnClose != null && btnClose != btnContinue) btnClose.onClick.AddListener(Close);

            if (dimBackground != null)
            {
                Button dimBtn = dimBackground.GetComponent<Button>();
                if (dimBtn != null) dimBtn.onClick.AddListener(Close);
            }
        }

        public void UnbindListeners()
        {
            if (tabBtnAccount != null)  tabBtnAccount.onClick.RemoveAllListeners();
            if (tabBtnAudio != null)    tabBtnAudio.onClick.RemoveAllListeners();
            if (tabBtnGraphics != null) tabBtnGraphics.onClick.RemoveAllListeners();
            if (tabBtnControls != null) tabBtnControls.onClick.RemoveAllListeners();

            _audioController?.UnbindUI();
            _voiceController?.UnbindUI();
            _displayController?.UnbindUI();
            _graphicsUIBinder?.UnbindUI();
            _controlsController?.UnbindUI();
            _accountController?.UnbindUI();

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

        public void SelectTab(int index)
        {
            if (panelAccount != null)  panelAccount.SetActive(index == 0);
            if (panelAudio != null)    panelAudio.SetActive(index == 1);
            if (panelGraphics != null) panelGraphics.SetActive(index == 2);
            if (panelControls != null) panelControls.SetActive(index == 3);

            UpdateTabButtonVisual(tabBtnAccount, index == 0);
            UpdateTabButtonVisual(tabBtnAudio, index == 1);
            UpdateTabButtonVisual(tabBtnGraphics, index == 2);
            UpdateTabButtonVisual(tabBtnControls, index == 3);

            if (index == 0) RefreshAccountUI();
        }

        public void Open()
        {
            isExplicitlyOpened = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            LoadAndApplySettings();
            BindListeners();

            if (dimBackground != null) dimBackground.SetActive(true);
            if (dialogCard != null)
            {
                dialogCard.gameObject.SetActive(true);
                dialogCard.localScale = _baseDialogScale;
            }

            if (dialogCanvasGroup != null)
            {
                dialogCanvasGroup.alpha = 1f;
                dialogCanvasGroup.interactable = true;
                dialogCanvasGroup.blocksRaycasts = true;
            }

            bool inGame = SceneManager.GetActiveScene().name.Contains("Map") || GamePauseUI.IsGamePaused;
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
                _displayController.ApplyDisplayChange();

            PlayerPrefs.Save();

            if (activeAnimation != null)
            {
                StopCoroutine(activeAnimation);
                activeAnimation = null;
            }

            if (dialogCard != null) dialogCard.localScale = _baseDialogScale;
            if (dialogCanvasGroup != null) dialogCanvasGroup.alpha = 1f;

            gameObject.SetActive(false);
            if (dimBackground != null) dimBackground.SetActive(false);
            LobbyCoordinator.Instance?.SetPanelsHiddenForModal(false);
        }

        public void OnApplyDisplayClicked() => _displayController?.ApplyDisplayChange();

        public void OnCancelDisplayClicked()
        {
            _displayController?.CancelDisplayChange();
            _graphicsUIBinder?.SyncWithUI(_displayController, UpdateToggleVisual);
        }

        public void RefreshAccountUI() => _accountController?.RefreshAccountUI();

        public void OnLogoutClicked()
        {
            Close();
            if (FirebaseAuthManager.Instance != null) FirebaseAuthManager.Instance.Logout();
            OUTBREAK.Game.LoadingScreenManager.LoadSceneAsyncSafe("Trieu_Login_V2");
        }

        public void OnQuitGameClicked()
        {
            PlayerPrefs.Save();
            bool inGame = SceneManager.GetActiveScene().name.Contains("Map") || GamePauseUI.IsGamePaused;
            bool inRoom = LobbyCoordinator.Instance != null && LobbyCoordinator.Instance.IsInRoom;

            if (inGame)
            {
                Close();
                if (NetWorkManager.Instance != null) NetWorkManager.Instance.Disconnect();
                else
                {
                    string lobbyTarget = Application.CanStreamedLevelBeLoaded("Trieu_Lobby_V3") ? "Trieu_Lobby_V3" : "Phuc_Lobby_V2";
                    OUTBREAK.Game.LoadingScreenManager.LoadSceneAsyncSafe(lobbyTarget);
                }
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
            _graphicsUIBinder?.ResetDefaults();

            LoadAndApplySettings();
        }

        private void OnDisplaySettingsUpdated() => _graphicsUIBinder?.UpdateGraphicsInfoCard();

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
            if (indicator != null) indicator.gameObject.SetActive(isActive);
        }

        private IEnumerator AnimateOpen()
        {
            if (dialogCard == null) yield break;

            const float duration = 0.14f;
            float elapsed = 0f;

            CaptureBaseDialogScale();
            dialogCard.localScale = _baseDialogScale * 0.95f;
            if (dialogCanvasGroup != null) dialogCanvasGroup.alpha = 0.5f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.Sin(t * Mathf.PI * 0.5f);

                dialogCard.localScale = Vector3.LerpUnclamped(_baseDialogScale * 0.95f, _baseDialogScale, smoothT);
                if (dialogCanvasGroup != null) dialogCanvasGroup.alpha = Mathf.Lerp(0.5f, 1f, smoothT);
                yield return null;
            }

            dialogCard.localScale = _baseDialogScale;
            if (dialogCanvasGroup != null)
            {
                dialogCanvasGroup.alpha = 1f;
                dialogCanvasGroup.interactable = true;
                dialogCanvasGroup.blocksRaycasts = true;
            }

            activeAnimation = null;
        }

        private void UpdateToggleVisual(Toggle toggle, bool isOn)
        {
            if (toggle == null) return;

            Transform bg = toggle.transform.Find("Background");
            if (bg != null)
            {
                RectTransform bgRT = bg.GetComponent<RectTransform>();
                if (bgRT != null) bgRT.sizeDelta = new Vector2(26f, 26f);

                Image bgImg = bg.GetComponent<Image>();
                if (bgImg != null) bgImg.color = new Color(0.04f, 0.08f, 0.14f, 0.95f);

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
                    return;
                }
            }

            if (toggle.graphic != null)
                toggle.graphic.gameObject.SetActive(isOn);
        }
    }
}
