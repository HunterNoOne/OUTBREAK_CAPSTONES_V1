using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Popup Cài Đặt (Settings Modal) phong cách Sci-Fi Glassmorphism chuẩn AAA.
    /// Bố cục 2 cột (Master-Detail): Cột Tab danh mục bên trái + Khung nội dung chi tiết bên phải.
    /// Bao gồm 4 mục: TÀI KHOẢN, ÂM THANH, ĐỒ HỌA, ĐIỀU KHIỂN.
    /// Có đầy đủ nút ĐĂNG XUẤT và THOÁT GAME / RỜI PHÒNG / RỜI TRẬN.
    /// Thích ứng theo ngữ cảnh (Ẩn mục tài khoản khi đang trong trận).
    /// Tuyệt đối KHÔNG sinh GameObject bằng code lúc runtime (100% Prefab & Inspector editable).
    /// </summary>
    public class LobbySettingsModal : MonoBehaviour
    {
        public const string PREF_MASTER_VOLUME     = "Settings_MasterVolume";
        public const string PREF_MUSIC_VOLUME      = "Settings_MusicVolume";
        public const string PREF_SFX_VOLUME        = "Settings_SFXVolume";
        public const string PREF_FULLSCREEN        = "Settings_FullScreen";
        public const string PREF_VSYNC             = "Settings_VSync";
        public const string PREF_SHOW_FPS          = "Settings_ShowFPS";
        public const string PREF_MOUSE_SENSITIVITY = "Settings_MouseSensitivity";
        public const string PREF_INVERT_Y          = "Settings_InvertY";

        public static LobbySettingsModal Instance { get; private set; }

        [Header("Modal UI Elements")]
        [SerializeField] private GameObject dimBackground;
        [SerializeField] private RectTransform dialogCard;
        [SerializeField] private CanvasGroup dialogCanvasGroup;

        [Header("Sidebar Tabs")]
        [SerializeField] private Button tabBtnAccount;
        [SerializeField] private Button tabBtnAudio;
        [SerializeField] private Button tabBtnGraphics;
        [SerializeField] private Button tabBtnControls;

        [Header("Tab Panels")]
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

        [Header("Voice Chat Controls (Tùy chọn)")]
        [SerializeField] private Slider sliderVoiceVolume;
        [SerializeField] private TextMeshProUGUI txtVoiceVolumeValue;
        [SerializeField] private Slider sliderMicVolume;
        [SerializeField] private TextMeshProUGUI txtMicVolumeValue;
        [SerializeField] private TMP_Dropdown dropdownMicMode;

        [Header("Display Controls")]
        [SerializeField] private Toggle toggleFullscreen;
        [SerializeField] private Toggle toggleVSync;
        [SerializeField] private Toggle toggleShowFPS;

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

        private Coroutine activeAnimation;
        private bool isExplicitlyOpened = false;
        private int currentTabIndex = 0;

        private void Awake()
        {
            Instance = this;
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

        public void LoadAndApplySettings()
        {
            float masterVol = PlayerPrefs.GetFloat(PREF_MASTER_VOLUME, 1.0f);
            AudioListener.volume = masterVol;

            float musicVol = PlayerPrefs.GetFloat(PREF_MUSIC_VOLUME, 1.0f);
            ApplyMusicVolume(musicVol);

            float sfxVol = PlayerPrefs.GetFloat(PREF_SFX_VOLUME, 1.0f);
            ApplySFXVolume(sfxVol);

            bool isFull = PlayerPrefs.GetInt(PREF_FULLSCREEN, Screen.fullScreen ? 1 : 0) == 1;
            Screen.fullScreen = isFull;

            float sensitivity = PlayerPrefs.GetFloat(PREF_MOUSE_SENSITIVITY, 1.5f);

            if (sliderMasterVolume != null)
            {
                sliderMasterVolume.SetValueWithoutNotify(masterVol);
                UpdateMasterText(masterVol);
            }

            if (sliderMusicVolume != null)
            {
                sliderMusicVolume.SetValueWithoutNotify(musicVol);
                UpdateMusicText(musicVol);
            }

            if (sliderSFXVolume != null)
            {
                sliderSFXVolume.SetValueWithoutNotify(sfxVol);
                UpdateSFXText(sfxVol);
            }

            if (toggleFullscreen != null)
            {
                toggleFullscreen.SetIsOnWithoutNotify(isFull);
                UpdateToggleVisual(toggleFullscreen, isFull);
            }

            bool isVSync = PlayerPrefs.GetInt(PREF_VSYNC, 1) == 1;
            QualitySettings.vSyncCount = isVSync ? 1 : 0;
            if (toggleVSync != null)
            {
                toggleVSync.SetIsOnWithoutNotify(isVSync);
                UpdateToggleVisual(toggleVSync, isVSync);
            }

            bool isShowFPS = PlayerPrefs.GetInt(PREF_SHOW_FPS, 0) == 1;
            if (toggleShowFPS != null)
            {
                toggleShowFPS.SetIsOnWithoutNotify(isShowFPS);
                UpdateToggleVisual(toggleShowFPS, isShowFPS);
            }

            if (sliderMouseSensitivity != null)
            {
                sliderMouseSensitivity.SetValueWithoutNotify(sensitivity);
                UpdateSensitivityText(sensitivity);
            }

            bool isInvertY = PlayerPrefs.GetInt(PREF_INVERT_Y, 0) == 1;
            if (toggleInvertY != null)
            {
                toggleInvertY.SetIsOnWithoutNotify(isInvertY);
                UpdateToggleVisual(toggleInvertY, isInvertY);
            }

            // Voice Chat Settings
            float voiceVol = PlayerPrefs.GetFloat(VivoxVoiceManager.PREF_OUTPUT_VOLUME, 1.0f);
            float micVol = PlayerPrefs.GetFloat(VivoxVoiceManager.PREF_MIC_VOLUME, 1.0f);
            int micMode = PlayerPrefs.GetInt(VivoxVoiceManager.PREF_MIC_MODE, 0);

            if (sliderVoiceVolume != null)
            {
                sliderVoiceVolume.SetValueWithoutNotify(voiceVol);
                if (txtVoiceVolumeValue != null) txtVoiceVolumeValue.text = $"{Mathf.RoundToInt(voiceVol * 100)}%";
            }
            if (sliderMicVolume != null)
            {
                sliderMicVolume.SetValueWithoutNotify(micVol);
                if (txtMicVolumeValue != null) txtMicVolumeValue.text = $"{Mathf.RoundToInt(micVol * 100)}%";
            }
            if (dropdownMicMode != null)
            {
                dropdownMicMode.SetValueWithoutNotify(micMode);
            }
        }

        public void BindListeners()
        {
            UnbindListeners();

            // Tabs
            if (tabBtnAccount != null)   tabBtnAccount.onClick.AddListener(() => SelectTab(0));
            if (tabBtnAudio != null)     tabBtnAudio.onClick.AddListener(() => SelectTab(1));
            if (tabBtnGraphics != null)  tabBtnGraphics.onClick.AddListener(() => SelectTab(2));
            if (tabBtnControls != null)  tabBtnControls.onClick.AddListener(() => SelectTab(3));

            // Controls
            if (sliderMasterVolume != null)
                sliderMasterVolume.onValueChanged.AddListener(OnMasterVolumeChanged);

            if (sliderMusicVolume != null)
                sliderMusicVolume.onValueChanged.AddListener(OnMusicVolumeChanged);

            if (sliderSFXVolume != null)
                sliderSFXVolume.onValueChanged.AddListener(OnSFXVolumeChanged);

            if (sliderVoiceVolume != null)
                sliderVoiceVolume.onValueChanged.AddListener(OnVoiceVolumeChanged);

            if (sliderMicVolume != null)
                sliderMicVolume.onValueChanged.AddListener(OnMicVolumeChanged);

            if (dropdownMicMode != null)
                dropdownMicMode.onValueChanged.AddListener(OnMicModeChanged);

            if (toggleFullscreen != null)
                toggleFullscreen.onValueChanged.AddListener(OnFullscreenChanged);

            if (toggleVSync != null)
                toggleVSync.onValueChanged.AddListener(OnVSyncChanged);

            if (toggleShowFPS != null)
                toggleShowFPS.onValueChanged.AddListener(OnShowFPSChanged);

            if (sliderMouseSensitivity != null)
                sliderMouseSensitivity.onValueChanged.AddListener(OnMouseSensitivityChanged);

            if (toggleInvertY != null)
                toggleInvertY.onValueChanged.AddListener(OnInvertYChanged);

            // Account actions
            if (btnCopyUID != null)
                btnCopyUID.onClick.AddListener(OnCopyUIDClicked);

            if (btnEditNickname != null)
                btnEditNickname.onClick.AddListener(OnEditNicknameClicked);

            if (btnLinkGoogle != null)
                btnLinkGoogle.onClick.AddListener(OnLinkGoogleClicked);

            // Footer actions
            if (btnLogout != null)
                btnLogout.onClick.AddListener(OnLogoutClicked);

            if (btnQuitGame != null)
                btnQuitGame.onClick.AddListener(OnQuitGameClicked);

            if (btnResetDefault != null)
                btnResetDefault.onClick.AddListener(OnResetDefaultClicked);

            if (btnContinue != null)
                btnContinue.onClick.AddListener(Close);

            if (btnCloseX != null)
                btnCloseX.onClick.AddListener(Close);

            if (btnClose != null && btnClose != btnContinue)
                btnClose.onClick.AddListener(Close);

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

            if (sliderMasterVolume != null)
                sliderMasterVolume.onValueChanged.RemoveListener(OnMasterVolumeChanged);

            if (sliderMusicVolume != null)
                sliderMusicVolume.onValueChanged.RemoveListener(OnMusicVolumeChanged);

            if (sliderSFXVolume != null)
                sliderSFXVolume.onValueChanged.RemoveListener(OnSFXVolumeChanged);

            if (sliderVoiceVolume != null)
                sliderVoiceVolume.onValueChanged.RemoveListener(OnVoiceVolumeChanged);

            if (sliderMicVolume != null)
                sliderMicVolume.onValueChanged.RemoveListener(OnMicVolumeChanged);

            if (dropdownMicMode != null)
                dropdownMicMode.onValueChanged.RemoveListener(OnMicModeChanged);

            if (toggleFullscreen != null)
                toggleFullscreen.onValueChanged.RemoveListener(OnFullscreenChanged);
            if (toggleVSync != null)
                toggleVSync.onValueChanged.RemoveListener(OnVSyncChanged);
            if (toggleShowFPS != null)
                toggleShowFPS.onValueChanged.RemoveListener(OnShowFPSChanged);

            if (sliderMouseSensitivity != null)
                sliderMouseSensitivity.onValueChanged.RemoveListener(OnMouseSensitivityChanged);
            if (toggleInvertY != null)
                toggleInvertY.onValueChanged.RemoveListener(OnInvertYChanged);

            if (btnCopyUID != null) btnCopyUID.onClick.RemoveAllListeners();
            if (btnEditNickname != null) btnEditNickname.onClick.RemoveAllListeners();
            if (btnLinkGoogle != null) btnLinkGoogle.onClick.RemoveAllListeners();

            if (btnLogout != null) btnLogout.onClick.RemoveAllListeners();
            if (btnQuitGame != null) btnQuitGame.onClick.RemoveAllListeners();
            if (btnResetDefault != null) btnResetDefault.onClick.RemoveAllListeners();
            if (btnContinue != null) btnContinue.onClick.RemoveAllListeners();
            if (btnCloseX != null) btnCloseX.onClick.RemoveAllListeners();
            if (btnClose != null) btnClose.onClick.RemoveAllListeners();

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

            if (index == 0)
            {
                RefreshAccountUI();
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
            if (indicator != null)
            {
                indicator.gameObject.SetActive(isActive);
            }
        }

        // ── Open / Close ───────────────────────────────────────────────────────

        public void Open()
        {
            isExplicitlyOpened = true;
            Debug.Log($"<color=#00FFA3>[LobbySettingsModal] Open() được gọi trên {gameObject.name}</color>");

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

            // Kiểm tra ngữ cảnh: Trong trận vs Ngoài sảnh
            bool inGame = SceneManager.GetActiveScene().name.Contains("Map") || (OUTBREAK.UI.GamePauseUI.IsGamePaused);
            bool inRoom = LobbyCoordinator.Instance != null && LobbyCoordinator.Instance.IsInRoom;

            // Trong trận thì ẩn Tab Tài khoản và nút Đăng xuất
            if (tabBtnAccount != null)
            {
                tabBtnAccount.gameObject.SetActive(!inGame);
            }
            if (btnLogout != null)
            {
                btnLogout.gameObject.SetActive(!inGame);
            }

            // Đổi nhãn nút Thoát / Rời đi
            if (btnQuitGame != null)
            {
                var txt = btnQuitGame.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null)
                {
                    if (inGame) txt.text = "RỜI TRẬN ĐẤU";
                    else if (inRoom) txt.text = "RỜI PHÒNG";
                    else txt.text = "THOÁT GAME";
                }
            }

            // Mở tab mặc định
            if (inGame)
            {
                SelectTab(1); // Mặc định mở Tab Âm thanh khi trong trận
            }
            else
            {
                SelectTab(0); // Mặc định mở Tab Tài khoản khi ở sảnh
            }

            if (dialogCard != null)
            {
                if (activeAnimation != null) StopCoroutine(activeAnimation);
                activeAnimation = StartCoroutine(AnimateOpen());
            }
        }

        public void Close()
        {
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

        // ── Audio Settings ─────────────────────────────────────────────────────

        private void OnMasterVolumeChanged(float val)
        {
            AudioListener.volume = val;
            PlayerPrefs.SetFloat(PREF_MASTER_VOLUME, val);
            UpdateMasterText(val);
        }

        private void OnMusicVolumeChanged(float val)
        {
            PlayerPrefs.SetFloat(PREF_MUSIC_VOLUME, val);
            UpdateMusicText(val);
            ApplyMusicVolume(val);
        }

        private void OnSFXVolumeChanged(float val)
        {
            PlayerPrefs.SetFloat(PREF_SFX_VOLUME, val);
            UpdateSFXText(val);
            ApplySFXVolume(val);
        }

        private void OnVoiceVolumeChanged(float val)
        {
            VivoxVoiceManager.SetOutputVolume(val);
            if (txtVoiceVolumeValue != null) txtVoiceVolumeValue.text = $"{Mathf.RoundToInt(val * 100)}%";
        }

        private void OnMicVolumeChanged(float val)
        {
            VivoxVoiceManager.SetMicrophoneVolume(val);
            if (txtMicVolumeValue != null) txtMicVolumeValue.text = $"{Mathf.RoundToInt(val * 100)}%";
        }

        private void OnMicModeChanged(int modeIdx)
        {
            if (VivoxVoiceManager.LocalInstance != null)
            {
                VivoxVoiceManager.LocalInstance.SetMicMode((VivoxVoiceManager.MicMode)modeIdx);
            }
            else
            {
                PlayerPrefs.SetInt(VivoxVoiceManager.PREF_MIC_MODE, modeIdx);
                PlayerPrefs.Save();
            }
        }

        private void ApplyMusicVolume(float val)
        {
            var sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var src in sources)
            {
                if (src != null && src.loop) src.volume = val;
            }
        }

        private void ApplySFXVolume(float val)
        {
            var sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var src in sources)
            {
                if (src != null && !src.loop) src.volume = val;
            }
        }

        private void UpdateMasterText(float val)
        {
            if (txtMasterVolumeValue != null)
                txtMasterVolumeValue.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        private void UpdateMusicText(float val)
        {
            if (txtMusicVolumeValue != null)
                txtMusicVolumeValue.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        private void UpdateSFXText(float val)
        {
            if (txtSFXVolumeValue != null)
                txtSFXVolumeValue.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        // ── Display Settings ───────────────────────────────────────────────────

        private void OnFullscreenChanged(bool isFull)
        {
            Screen.fullScreen = isFull;
            PlayerPrefs.SetInt(PREF_FULLSCREEN, isFull ? 1 : 0);
            UpdateToggleVisual(toggleFullscreen, isFull);
        }

        private void OnVSyncChanged(bool isOn)
        {
            QualitySettings.vSyncCount = isOn ? 1 : 0;
            PlayerPrefs.SetInt(PREF_VSYNC, isOn ? 1 : 0);
            UpdateToggleVisual(toggleVSync, isOn);
        }

        private void OnShowFPSChanged(bool isOn)
        {
            PlayerPrefs.SetInt(PREF_SHOW_FPS, isOn ? 1 : 0);
            UpdateToggleVisual(toggleShowFPS, isOn);
        }

        private void UpdateToggleVisual(bool isFull)
        {
            UpdateToggleVisual(toggleFullscreen, isFull);
        }

        private void UpdateToggleVisual(Toggle toggle, bool isOn)
        {
            if (toggle == null) return;
            Transform handle = toggle.transform.Find("Background/Handle") ?? toggle.transform.Find("Handle");
            if (handle != null)
            {
                RectTransform hr = handle.GetComponent<RectTransform>();
                if (hr != null) hr.anchoredPosition = new Vector2(isOn ? 16f : -16f, 0f);
                Image hImg = handle.GetComponent<Image>();
                if (hImg != null)
                    hImg.color = isOn ? new Color(0f, 0.96f, 1f, 1f) : new Color(0.6f, 0.7f, 0.8f, 0.8f);
            }

            Transform bg = toggle.transform.Find("Background");
            Image bgImg = bg != null ? bg.GetComponent<Image>() : toggle.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.color = isOn ? new Color(0.04f, 0.22f, 0.32f, 0.95f) : new Color(0.05f, 0.09f, 0.14f, 0.85f);
            }
        }

        // ── Controls Settings ──────────────────────────────────────────────────

        private void OnMouseSensitivityChanged(float val)
        {
            PlayerPrefs.SetFloat(PREF_MOUSE_SENSITIVITY, val);
            UpdateSensitivityText(val);
        }

        private void OnInvertYChanged(bool isOn)
        {
            PlayerPrefs.SetInt(PREF_INVERT_Y, isOn ? 1 : 0);
            UpdateToggleVisual(toggleInvertY, isOn);
        }

        private void UpdateSensitivityText(float val)
        {
            if (txtMouseSensitivityValue != null)
                txtMouseSensitivityValue.text = val.ToString("F1");
        }

        // ── Account Settings ───────────────────────────────────────────────────

        public void RefreshAccountUI()
        {
            string username = GameSession.CurrentUser?.username;
            if (string.IsNullOrEmpty(username)) username = "Chưa đăng nhập";
            if (txtUsername != null) txtUsername.text = username;

            string uid = GameSession.CurrentUser?.uid;
            if (string.IsNullOrEmpty(uid)) uid = "---";
            if (txtPlayerUID != null) txtPlayerUID.text = uid;

            string nick = PlayerProfileManager.GetNickname();
            if (string.IsNullOrEmpty(nick)) nick = username;
            if (txtNickname != null) txtNickname.text = nick;

            // Kiểm tra trạng thái liên kết Google
            if (FirebaseAuthManager.Instance != null && FirebaseAuthManager.Instance.IsGoogleLinked(out string linkedEmail))
            {
                if (txtGoogleStatus != null)
                {
                    txtGoogleStatus.text = $"<color=#00FFA3>[ĐÃ BẢO VỆ] {linkedEmail}</color>";
                }
                if (btnLinkGoogle != null)
                {
                    btnLinkGoogle.interactable = false;
                    var btnText = btnLinkGoogle.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null) btnText.text = "ĐÃ LIÊN KẾT";
                }
            }
            else
            {
                if (txtGoogleStatus != null)
                {
                    txtGoogleStatus.text = "<color=#FFA07A>[CHƯA LIÊN KẾT] Dễ mất dữ liệu</color>";
                }
                if (btnLinkGoogle != null)
                {
                    btnLinkGoogle.interactable = true;
                    var btnText = btnLinkGoogle.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null) btnText.text = "LIÊN KẾT GOOGLE";
                }
            }
        }

        private void OnCopyUIDClicked()
        {
            string uid = txtPlayerUID ? txtPlayerUID.text : "";
            if (!string.IsNullOrEmpty(uid) && uid != "---")
            {
                GUIUtility.systemCopyBuffer = uid;
                if (txtLinkStatus != null)
                {
                    txtLinkStatus.text = "<color=#00FFA3>Đã sao chép UID vào bộ nhớ tạm!</color>";
                }
            }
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
                if (modal != null)
                {
                    modal.Open();
                }
            }
        }

        private void OnLinkGoogleClicked()
        {
            if (FirebaseAuthManager.Instance == null) return;

            if (txtLinkStatus != null)
                txtLinkStatus.text = "<color=#00E5FF>Đang mở trình duyệt để liên kết Google...</color>";

            if (btnLinkGoogle != null) btnLinkGoogle.interactable = false;

            FirebaseAuthManager.Instance.LinkGoogleAccount((success, message) =>
            {
                if (success)
                {
                    if (txtLinkStatus != null)
                        txtLinkStatus.text = $"<color=#00FFA3>Liên kết thành công: {message}</color>";
                    RefreshAccountUI();
                }
                else
                {
                    if (txtLinkStatus != null)
                        txtLinkStatus.text = $"<color=#FF4444>Liên kết thất bại: {message}</color>";
                    if (btnLinkGoogle != null) btnLinkGoogle.interactable = true;
                }
            });
        }

        // ── Action Handlers ────────────────────────────────────────────────────

        public void OnLogoutClicked()
        {
            Debug.Log("<color=#FFA500>[Settings] Người chơi bấm ĐĂNG XUẤT -> Quay về màn hình Login...</color>");
            Close();

            if (FirebaseAuthManager.Instance != null)
                FirebaseAuthManager.Instance.Logout();

            SceneManager.LoadScene("Trieu_Login");
        }

        public void OnQuitGameClicked()
        {
            PlayerPrefs.Save();
            bool inGame = SceneManager.GetActiveScene().name.Contains("Map") || (OUTBREAK.UI.GamePauseUI.IsGamePaused);
            bool inRoom = LobbyCoordinator.Instance != null && LobbyCoordinator.Instance.IsInRoom;

            if (inGame)
            {
                Debug.Log("<color=#FF5555>[Settings] Đang rời trận về Sảnh...</color>");
                Close();
                if (NetWorkManager.Instance != null)
                {
                    NetWorkManager.Instance.Disconnect();
                }
                else
                {
                    string fallbackScene = Application.CanStreamedLevelBeLoaded("Trieu_Lobby_V2") ? "Trieu_Lobby_V2" : "Phuc_Lobby_V2";
                    SceneManager.LoadScene(fallbackScene);
                }
            }
            else if (inRoom)
            {
                Debug.Log("<color=#FFD700>[Settings] Đang rời phòng...</color>");
                Close();
                LobbyCoordinator.Instance.LeaveRoom();
            }
            else
            {
                Debug.Log("<color=#FF4444>[Settings] Đang thoát trò chơi...</color>");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }

        public void OnResetDefaultClicked()
        {
            PlayerPrefs.DeleteKey(PREF_MASTER_VOLUME);
            PlayerPrefs.DeleteKey(PREF_MUSIC_VOLUME);
            PlayerPrefs.DeleteKey(PREF_SFX_VOLUME);
            PlayerPrefs.DeleteKey(PREF_FULLSCREEN);
            PlayerPrefs.DeleteKey(PREF_VSYNC);
            PlayerPrefs.DeleteKey(PREF_SHOW_FPS);
            PlayerPrefs.DeleteKey(PREF_MOUSE_SENSITIVITY);
            PlayerPrefs.DeleteKey(PREF_INVERT_Y);
            LoadAndApplySettings();
        }

        // ── References Wire Helper ─────────────────────────────────────────────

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

                // Display
                if (toggleFullscreen == null) toggleFullscreen = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Toggle_Fullscreen")?.GetComponent<Toggle>() ?? dialogCard.GetComponentInChildren<Toggle>(true);
                if (toggleVSync == null) toggleVSync = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Toggle_VSync")?.GetComponent<Toggle>();
                if (toggleShowFPS == null) toggleShowFPS = dialogCard.Find("Content_Area/Panels_Container/Panel_Graphics/Toggle_ShowFPS")?.GetComponent<Toggle>();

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
