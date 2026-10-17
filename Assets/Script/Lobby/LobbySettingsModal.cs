using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Popup Cài Đặt (Settings Modal) phong cách Sci-Fi Glassmorphism.
    /// Điều khiển Âm thanh tổng (Master), Nhạc nền (BGM), Hiệu ứng âm thanh (SFX),
    /// Chế độ Toàn màn hình (Fullscreen), nút TIẾP TỤC và nút THOÁT GAME.
    /// Lưu trữ bền vững vào PlayerPrefs.
    /// Hỗ trợ hiệu ứng mở mượt mà (Fade + Scale nhẹ 0.9 -> 1.0).
    /// </summary>
    public class LobbySettingsModal : MonoBehaviour
    {
        public const string PREF_MASTER_VOLUME = "Settings_MasterVolume";
        public const string PREF_MUSIC_VOLUME  = "Settings_MusicVolume";
        public const string PREF_SFX_VOLUME    = "Settings_SFXVolume";
        public const string PREF_FULLSCREEN    = "Settings_FullScreen";

        public static LobbySettingsModal Instance { get; private set; }

        [Header("Modal UI Elements")]
        [SerializeField] private GameObject dimBackground;
        [SerializeField] private RectTransform dialogCard;
        [SerializeField] private CanvasGroup dialogCanvasGroup;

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

        [Header("Action Buttons")]
        [SerializeField] private Button btnContinue;
        [SerializeField] private Button btnQuitGame;
        [SerializeField] private Button btnClose;
        [SerializeField] private Button btnCloseX;

        private Coroutine activeAnimation;
        private bool isExplicitlyOpened = false;

        private void Awake()
        {
            Instance = this;
            EnsureUIStructure();
            EnsureCanvasGroup();
            LoadAndApplySettings();
        }

        private void Start()
        {
            // Chỉ tự động ẩn nếu Modal đang bật sẵn từ trước trong Scene mà người chơi CHƯA bấm mở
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
                Transform card = transform.Find("Dialog_Card");
                if (card != null) dialogCard = card.GetComponent<RectTransform>();
            }

            if (dialogCard != null)
            {
                var cg = dialogCard.GetComponent<CanvasGroup>();
                if (cg == null)
                {
                    cg = dialogCard.gameObject.AddComponent<CanvasGroup>();
                }
                dialogCanvasGroup = cg;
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
                UpdateToggleVisual(isFull);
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

            if (btnContinue != null)
            {
                btnContinue.onClick.RemoveListener(Close);
                btnContinue.onClick.AddListener(Close);
            }

            if (btnQuitGame != null)
            {
                btnQuitGame.onClick.RemoveListener(OnQuitGameClicked);
                btnQuitGame.onClick.AddListener(OnQuitGameClicked);
            }

            if (btnCloseX != null)
            {
                btnCloseX.onClick.RemoveListener(Close);
                btnCloseX.onClick.AddListener(Close);
            }

            if (btnClose != null)
            {
                btnClose.onClick.RemoveListener(Close);
                btnClose.onClick.AddListener(Close);
            }

            if (dimBackground != null)
            {
                Button dimBtn = dimBackground.GetComponent<Button>();
                if (dimBtn != null)
                {
                    dimBtn.onClick.RemoveListener(Close);
                    dimBtn.onClick.AddListener(Close);
                }
            }
        }

        public void UnbindListeners()
        {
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

            if (btnContinue != null)
                btnContinue.onClick.RemoveListener(Close);

            if (btnQuitGame != null)
                btnQuitGame.onClick.RemoveListener(OnQuitGameClicked);

            if (btnCloseX != null)
                btnCloseX.onClick.RemoveListener(Close);

            if (btnClose != null)
                btnClose.onClick.RemoveListener(Close);

            if (dimBackground != null)
            {
                Button dimBtn = dimBackground.GetComponent<Button>();
                if (dimBtn != null)
                    dimBtn.onClick.RemoveListener(Close);
            }
        }

        public void Open()
        {
            isExplicitlyOpened = true;
            Debug.Log($"<color=#00FFA3>[LobbySettingsModal] Open() được gọi trên {gameObject.name}</color>");

            // 1. Chắc chắn kích hoạt GameObject của Modal và đưa lên lớp hiển thị trên cùng của Canvas
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            EnsureUIStructure();
            EnsureCanvasGroup();
            LoadAndApplySettings();
            BindListeners();

            if (dimBackground != null)
            {
                dimBackground.SetActive(true);
            }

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

            // Cập nhật nhãn nút Thoát Game / Rời Phòng tùy theo ngữ cảnh
            bool inRoom = LobbyCoordinator.Instance != null && LobbyCoordinator.Instance.IsInRoom;
            if (btnQuitGame != null)
            {
                var txt = btnQuitGame.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null)
                {
                    txt.text = inRoom ? "RỜI PHÒNG" : "THOÁT GAME";
                }
            }

            // Nếu không có animation hoặc dialogCard null, đảm bảo hiển thị tức thì
            if (dialogCard != null)
            {
                if (activeAnimation != null)
                    StopCoroutine(activeAnimation);

                activeAnimation = StartCoroutine(AnimateOpen());
            }
        }

        /// <summary>
        /// Đóng modal ngay lập tức 100%, lưu cài đặt bền vững và reset trạng thái an toàn.
        /// </summary>
        public void Close()
        {
            PlayerPrefs.Save();

            if (activeAnimation != null)
            {
                StopCoroutine(activeAnimation);
                activeAnimation = null;
            }

            EnsureCanvasGroup();

            if (dialogCard != null)
            {
                dialogCard.localScale = Vector3.one;
            }

            if (dialogCanvasGroup != null)
            {
                dialogCanvasGroup.alpha = 1f;
            }

            gameObject.SetActive(false);

            if (dimBackground != null)
            {
                dimBackground.SetActive(false);
            }
        }

        public void OnQuitGameClicked()
        {
            PlayerPrefs.Save();
            bool inRoom = LobbyCoordinator.Instance != null && LobbyCoordinator.Instance.IsInRoom;

            if (inRoom)
            {
                Debug.Log("<color=#FFD700>[Settings] Người chơi bấm RỜI PHÒNG -> Đang ngắt kết nối và quay lại sảnh...</color>");
                Close();
                LobbyCoordinator.Instance.LeaveRoom();
            }
            else
            {
                Debug.Log("<color=#FF4444>[Settings] Người chơi bấm THOÁT GAME -> Đang thoát trò chơi...</color>");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }

        private IEnumerator AnimateOpen()
        {
            if (dialogCard == null) yield break;

            EnsureCanvasGroup();

            float duration = 0.15f;
            float elapsed = 0f;

            dialogCard.localScale = Vector3.one * 0.95f;
            if (dialogCanvasGroup != null)
            {
                dialogCanvasGroup.alpha = 0.5f;
                dialogCanvasGroup.interactable = true;
                dialogCanvasGroup.blocksRaycasts = true;
            }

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
                if (src != null && src.loop)
                {
                    src.volume = val;
                }
            }
        }

        private void ApplySFXVolume(float val)
        {
            var sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var src in sources)
            {
                if (src != null && !src.loop)
                {
                    src.volume = val;
                }
            }
        }

        private void OnFullscreenChanged(bool isFull)
        {
            Screen.fullScreen = isFull;
            PlayerPrefs.SetInt(PREF_FULLSCREEN, isFull ? 1 : 0);
            UpdateToggleVisual(isFull);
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

        private void UpdateToggleVisual(bool isFull)
        {
            if (toggleFullscreen == null) return;
            Transform handle = toggleFullscreen.transform.Find("Handle");
            if (handle != null)
            {
                RectTransform hr = handle.GetComponent<RectTransform>();
                if (hr != null)
                {
                    hr.anchoredPosition = new Vector2(isFull ? 16f : -16f, 0f);
                }
                Image hImg = handle.GetComponent<Image>();
                if (hImg != null)
                {
                    hImg.color = isFull ? new Color(0f, 0.96f, 1f, 1f) : new Color(0.6f, 0.7f, 0.8f, 0.8f);
                }
            }

            Image bgImg = toggleFullscreen.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.color = isFull ? new Color(0.04f, 0.22f, 0.32f, 0.95f) : new Color(0.05f, 0.09f, 0.14f, 0.85f);
            }
        }

        /// <summary>
        /// Tự động tìm và kết nối các component có sẵn do Designer tạo trên Hierarchy.
        /// Tuyệt đối KHÔNG sinh GameObject UI bằng code lúc runtime.
        /// </summary>
        public void EnsureUIStructure()
        {
            if (dialogCard == null)
            {
                Transform card = transform.Find("Dialog_Card") ?? transform.Find("Card_Settings") ?? transform.Find("Panel_Settings");
                if (card != null)
                {
                    dialogCard = card.GetComponent<RectTransform>();
                }
                else
                {
                    // Nếu Modal_Settings chính là Panel chứa đồ họa & các nút, tự nhận chính nó
                    dialogCard = GetComponent<RectTransform>();
                }
            }

            if (dimBackground == null)
            {
                Transform dim = transform.Find("Dim_Background") ?? transform.Find("Overlay_Dark");
                if (dim != null) dimBackground = dim.gameObject;
            }

            if (dialogCard != null)
            {
                if (sliderMasterVolume == null)
                {
                    Transform t = dialogCard.Find("Slider_MasterVolume") ?? dialogCard.Find("Row_MasterVolume") ?? dialogCard.Find("MasterVolume");
                    if (t != null) sliderMasterVolume = t.GetComponentInChildren<Slider>(true);
                }

                if (txtMasterVolumeValue == null && sliderMasterVolume != null)
                {
                    txtMasterVolumeValue = sliderMasterVolume.GetComponentInChildren<TextMeshProUGUI>(true);
                }

                if (sliderMusicVolume == null)
                {
                    Transform t = dialogCard.Find("Slider_MusicVolume") ?? dialogCard.Find("Row_MusicVolume") ?? dialogCard.Find("MusicVolume");
                    if (t != null) sliderMusicVolume = t.GetComponentInChildren<Slider>(true);
                }

                if (txtMusicVolumeValue == null && sliderMusicVolume != null)
                {
                    txtMusicVolumeValue = sliderMusicVolume.GetComponentInChildren<TextMeshProUGUI>(true);
                }

                if (sliderSFXVolume == null)
                {
                    Transform t = dialogCard.Find("Slider_SFXVolume") ?? dialogCard.Find("Row_SFXVolume") ?? dialogCard.Find("SFXVolume");
                    if (t != null) sliderSFXVolume = t.GetComponentInChildren<Slider>(true);
                }

                if (txtSFXVolumeValue == null && sliderSFXVolume != null)
                {
                    txtSFXVolumeValue = sliderSFXVolume.GetComponentInChildren<TextMeshProUGUI>(true);
                }

                if (toggleFullscreen == null)
                {
                    Transform t = dialogCard.Find("Toggle_Fullscreen") ?? dialogCard.Find("Row_Fullscreen") ?? dialogCard.Find("Fullscreen");
                    if (t != null) toggleFullscreen = t.GetComponentInChildren<Toggle>(true);
                }

                if (btnContinue == null)
                {
                    Transform t = dialogCard.Find("Btn_Continue") ?? dialogCard.Find("Btn_Resume") ?? dialogCard.Find("Btn_Close");
                    if (t != null) btnContinue = t.GetComponent<Button>();
                }

                if (btnQuitGame == null)
                {
                    Transform t = dialogCard.Find("Btn_QuitGame") ?? dialogCard.Find("Btn_Quit") ?? dialogCard.Find("Btn_Exit");
                    if (t != null) btnQuitGame = t.GetComponent<Button>();
                }

                if (btnCloseX == null)
                {
                    Transform t = dialogCard.Find("Btn_CloseX") ?? dialogCard.Find("Btn_Close");
                    if (t != null) btnCloseX = t.GetComponent<Button>();
                }

                if (btnClose == null && btnContinue != null)
                {
                    btnClose = btnContinue;
                }
            }

            EnsureCanvasGroup();
        }
    }
}
