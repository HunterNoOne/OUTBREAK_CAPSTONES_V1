using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Popup Cài Đặt (Settings Modal) phong cách Sci-Fi Glassmorphism.
    /// Điều khiển Master Volume, SFX Volume, Chế độ Toàn màn hình (Fullscreen)
    /// và lưu trữ bền vững vào PlayerPrefs.
    /// Hỗ trợ hiệu ứng mở mượt mà (Fade + Scale nhẹ 0.9 -> 1.0).
    /// </summary>
    public class LobbySettingsModal : MonoBehaviour
    {
        public const string PREF_MASTER_VOLUME = "Settings_MasterVolume";
        public const string PREF_SFX_VOLUME = "Settings_SFXVolume";
        public const string PREF_FULLSCREEN = "Settings_FullScreen";

        [Header("Modal UI Elements")]
        [SerializeField] private GameObject dimBackground;
        [SerializeField] private RectTransform dialogCard;
        [SerializeField] private CanvasGroup dialogCanvasGroup;

        [Header("Controls")]
        [SerializeField] private Slider sliderMasterVolume;
        [SerializeField] private TextMeshProUGUI txtMasterVolumeValue;
        [SerializeField] private Slider sliderSFXVolume;
        [SerializeField] private TextMeshProUGUI txtSFXVolumeValue;
        [SerializeField] private Toggle toggleFullscreen;
        [SerializeField] private Button btnClose;
        [SerializeField] private Button btnCloseX;

        private Coroutine activeAnimation;

        private void Awake()
        {
            EnsureUIStructure();
            EnsureCanvasGroup();
            LoadAndApplySettings();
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

            float sfxVol = PlayerPrefs.GetFloat(PREF_SFX_VOLUME, 1.0f);

            bool isFull = PlayerPrefs.GetInt(PREF_FULLSCREEN, Screen.fullScreen ? 1 : 0) == 1;
            Screen.fullScreen = isFull;

            if (sliderMasterVolume != null)
            {
                sliderMasterVolume.SetValueWithoutNotify(masterVol);
                UpdateMasterText(masterVol);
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
        }

        public void BindListeners()
        {
            UnbindListeners();

            if (sliderMasterVolume != null)
                sliderMasterVolume.onValueChanged.AddListener(OnMasterVolumeChanged);

            if (sliderSFXVolume != null)
                sliderSFXVolume.onValueChanged.AddListener(OnSFXVolumeChanged);

            if (toggleFullscreen != null)
                toggleFullscreen.onValueChanged.AddListener(OnFullscreenChanged);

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

            if (sliderSFXVolume != null)
                sliderSFXVolume.onValueChanged.RemoveListener(OnSFXVolumeChanged);

            if (toggleFullscreen != null)
                toggleFullscreen.onValueChanged.RemoveListener(OnFullscreenChanged);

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
            EnsureUIStructure();
            EnsureCanvasGroup();
            LoadAndApplySettings();
            BindListeners();

            gameObject.SetActive(true);

            if (dimBackground != null)
                dimBackground.SetActive(true);

            if (dialogCard != null)
                dialogCard.gameObject.SetActive(true);

            if (activeAnimation != null)
                StopCoroutine(activeAnimation);

            activeAnimation = StartCoroutine(AnimateOpen());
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

        private IEnumerator AnimateOpen()
        {
            if (dialogCard == null) yield break;

            EnsureCanvasGroup();

            float duration = 0.20f;
            float elapsed = 0f;

            dialogCard.localScale = Vector3.one * 0.9f;
            if (dialogCanvasGroup != null)
                dialogCanvasGroup.alpha = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.Sin(t * Mathf.PI * 0.5f);

                dialogCard.localScale = Vector3.LerpUnclamped(Vector3.one * 0.9f, Vector3.one, smoothT);
                if (dialogCanvasGroup != null)
                    dialogCanvasGroup.alpha = smoothT;

                yield return null;
            }

            dialogCard.localScale = Vector3.one;
            if (dialogCanvasGroup != null)
                dialogCanvasGroup.alpha = 1f;

            activeAnimation = null;
        }

        private void OnMasterVolumeChanged(float val)
        {
            AudioListener.volume = val;
            PlayerPrefs.SetFloat(PREF_MASTER_VOLUME, val);
            UpdateMasterText(val);
        }

        private void OnSFXVolumeChanged(float val)
        {
            PlayerPrefs.SetFloat(PREF_SFX_VOLUME, val);
            UpdateSFXText(val);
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

        public void SetupReferences(
            GameObject dim,
            RectTransform card,
            CanvasGroup cg,
            Slider masterSlider,
            TextMeshProUGUI masterTxt,
            Slider sfxSlider,
            TextMeshProUGUI sfxTxt,
            Toggle fullToggle,
            Button closeBtn,
            Button closeXBtn)
        {
            dimBackground = dim;
            dialogCard = card;
            dialogCanvasGroup = cg;
            sliderMasterVolume = masterSlider;
            txtMasterVolumeValue = masterTxt;
            sliderSFXVolume = sfxSlider;
            txtSFXVolumeValue = sfxTxt;
            toggleFullscreen = fullToggle;
            btnClose = closeBtn;
            btnCloseX = closeXBtn;
        }

        /// <summary>
        /// Khong render bang code: Tu dong tim va ket noi cac component co san tren Hierarchy.
        /// </summary>
        public void EnsureUIStructure()
        {
            if (dialogCard == null)
            {
                Transform card = transform.Find("Dialog_Card");
                if (card != null) dialogCard = card.GetComponent<RectTransform>();
            }

            if (dimBackground == null)
            {
                Transform dim = transform.Find("Dim_Background");
                if (dim != null) dimBackground = dim.gameObject;
            }

            if (dialogCard != null)
            {
                Image cardImg = dialogCard.GetComponent<Image>();
                if (cardImg != null && cardImg.sprite == null)
                {
                    Sprite glass = Resources.Load<Sprite>("UI/spr_panel_glass_neon");
                    if (glass != null)
                    {
                        cardImg.sprite = glass;
                        cardImg.type = Image.Type.Sliced;
                    }
                }

                if (sliderMasterVolume == null)
                {
                    Transform t = dialogCard.Find("Slider_MasterVolume");
                    if (t == null) t = dialogCard.Find("Row_MasterVolume");
                    if (t != null) sliderMasterVolume = t.GetComponentInChildren<Slider>(true);
                }

                if (txtMasterVolumeValue == null && sliderMasterVolume != null)
                {
                    txtMasterVolumeValue = sliderMasterVolume.GetComponentInChildren<TextMeshProUGUI>(true);
                }

                if (sliderSFXVolume == null)
                {
                    Transform t = dialogCard.Find("Slider_SFXVolume");
                    if (t == null) t = dialogCard.Find("Row_SFXVolume");
                    if (t != null) sliderSFXVolume = t.GetComponentInChildren<Slider>(true);
                }

                if (txtSFXVolumeValue == null && sliderSFXVolume != null)
                {
                    txtSFXVolumeValue = sliderSFXVolume.GetComponentInChildren<TextMeshProUGUI>(true);
                }

                if (toggleFullscreen == null)
                {
                    Transform t = dialogCard.Find("Toggle_Fullscreen");
                    if (t == null) t = dialogCard.Find("Row_Fullscreen");
                    if (t != null) toggleFullscreen = t.GetComponentInChildren<Toggle>(true);
                }

                if (btnCloseX == null)
                {
                    Transform t = dialogCard.Find("Btn_CloseX");
                    if (t != null) btnCloseX = t.GetComponent<Button>();
                }

                if (btnClose == null)
                {
                    Transform t = dialogCard.Find("Btn_Close");
                    if (t != null) btnClose = t.GetComponent<Button>();
                }
            }

            EnsureCanvasGroup();
            CleanUpRedundantCloseButton();
        }

        private void CleanUpRedundantCloseButton()
        {
            if (dialogCard == null) return;
            Transform cb = dialogCard.Find("Btn_Close");
            if (cb != null)
            {
                cb.gameObject.SetActive(false);
            }
        }
    }
}
