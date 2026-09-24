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
        private static Sprite cachedDialogBg;
        private static Sprite cachedSliderTrack;
        private static Sprite cachedSliderFill;
        private static Sprite cachedSliderHandle;
        private static Sprite cachedBtnBg;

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

        public void EnsureUIStructure()
        {
            if (dialogCard != null && sliderMasterVolume != null && btnCloseX != null)
            {
                EnsureCanvasGroup();
                CleanUpRedundantCloseButton();
                return;
            }

            // RectTransform of root Modal_Settings
            RectTransform rootRect = GetComponent<RectTransform>();
            if (rootRect == null) rootRect = gameObject.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            TMP_FontAsset font = GetComponentInParent<Canvas>()?.GetComponentInChildren<TextMeshProUGUI>(true)?.font;

            // 1. Dim Background
            if (dimBackground == null)
            {
                Transform existingDim = transform.Find("Dim_Background");
                if (existingDim != null)
                {
                    dimBackground = existingDim.gameObject;
                }
                else
                {
                    GameObject dimObj = new GameObject("Dim_Background", typeof(RectTransform));
                    dimObj.transform.SetParent(transform, false);
                    RectTransform dr = dimObj.GetComponent<RectTransform>();
                    dr.anchorMin = Vector2.zero;
                    dr.anchorMax = Vector2.one;
                    dr.offsetMin = Vector2.zero;
                    dr.offsetMax = Vector2.zero;

                    Image dimImg = dimObj.AddComponent<Image>();
                    dimImg.color = new Color(0.02f, 0.04f, 0.07f, 0.78f);

                    Button dimBtn = dimObj.AddComponent<Button>();
                    dimBtn.transition = Selectable.Transition.None;
                    dimBackground = dimObj;
                }
            }

            // 2. Dialog Card
            if (dialogCard == null)
            {
                Transform existingCard = transform.Find("Dialog_Card");
                if (existingCard != null)
                {
                    dialogCard = existingCard.GetComponent<RectTransform>();
                }
                else
                {
                    GameObject cardObj = new GameObject("Dialog_Card", typeof(RectTransform));
                    cardObj.transform.SetParent(transform, false);
                    dialogCard = cardObj.GetComponent<RectTransform>();
                    dialogCard.anchorMin = new Vector2(0.5f, 0.5f);
                    dialogCard.anchorMax = new Vector2(0.5f, 0.5f);
                    dialogCard.pivot = new Vector2(0.5f, 0.5f);
                    dialogCard.anchoredPosition = Vector2.zero;
                    dialogCard.sizeDelta = new Vector2(490f, 330f);

                    Image cardImg = cardObj.AddComponent<Image>();
                    if (cachedDialogBg == null)
                        cachedDialogBg = CreateRoundedSprite(64, 20, new Color(0.04f, 0.08f, 0.14f, 0.95f), new Color(0f, 0.85f, 1f, 0.75f), 2f);
                    cardImg.sprite = cachedDialogBg;
                    cardImg.type = Image.Type.Sliced;
                }
            }

            if (dialogCard != null)
            {
                dialogCard.sizeDelta = new Vector2(490f, 330f);
            }

            EnsureCanvasGroup();

            // 3. Header Texts
            Transform tagT = dialogCard.Find("Txt_Tag");
            if (tagT == null)
            {
                GameObject tagObj = new GameObject("Txt_Tag", typeof(RectTransform));
                tagObj.transform.SetParent(dialogCard, false);
                RectTransform tr = tagObj.GetComponent<RectTransform>();
                tr.anchorMin = new Vector2(0.5f, 1f);
                tr.anchorMax = new Vector2(0.5f, 1f);
                tr.pivot = new Vector2(0.5f, 1f);
                tr.anchoredPosition = new Vector2(0f, -22f);
                tr.sizeDelta = new Vector2(400f, 18f);

                TextMeshProUGUI tagTxt = tagObj.AddComponent<TextMeshProUGUI>();
                if (font != null) tagTxt.font = font;
                tagTxt.text = "HỆ THỐNG / SETTINGS";
                tagTxt.fontSize = 11;
                tagTxt.fontStyle = FontStyles.Bold;
                tagTxt.characterSpacing = 2f;
                tagTxt.color = new Color(0f, 0.96f, 1f, 0.9f);
                tagTxt.alignment = TextAlignmentOptions.Center;
            }

            Transform titleT = dialogCard.Find("Txt_Title");
            if (titleT == null)
            {
                GameObject titleObj = new GameObject("Txt_Title", typeof(RectTransform));
                titleObj.transform.SetParent(dialogCard, false);
                RectTransform tr = titleObj.GetComponent<RectTransform>();
                tr.anchorMin = new Vector2(0.5f, 1f);
                tr.anchorMax = new Vector2(0.5f, 1f);
                tr.pivot = new Vector2(0.5f, 1f);
                tr.anchoredPosition = new Vector2(0f, -44f);
                tr.sizeDelta = new Vector2(400f, 32f);

                TextMeshProUGUI titleTxt = titleObj.AddComponent<TextMeshProUGUI>();
                if (font != null) titleTxt.font = font;
                titleTxt.text = "CÀI ĐẶT HỆ THỐNG";
                titleTxt.fontSize = 22;
                titleTxt.fontStyle = FontStyles.Bold;
                titleTxt.color = Color.white;
                titleTxt.alignment = TextAlignmentOptions.Center;
            }

            // Close [X] Button
            Transform bx = dialogCard.Find("Btn_CloseX");
            if (bx == null)
            {
                GameObject bxObj = new GameObject("Btn_CloseX", typeof(RectTransform));
                bxObj.transform.SetParent(dialogCard, false);
                bx = bxObj.transform;
            }
            RectTransform bxr = bx.GetComponent<RectTransform>();
            bxr.anchorMin = new Vector2(1f, 1f);
            bxr.anchorMax = new Vector2(1f, 1f);
            bxr.pivot = new Vector2(1f, 1f);
            bxr.anchoredPosition = new Vector2(-16f, -16f);
            bxr.sizeDelta = new Vector2(32f, 32f);

            Image bxImg = bx.GetComponent<Image>();
            if (bxImg == null) bxImg = bx.gameObject.AddComponent<Image>();
            bxImg.sprite = CreateRoundedSprite(32, 10, new Color(0.2f, 0.08f, 0.1f, 0.85f), new Color(0.9f, 0.3f, 0.3f, 0.9f), 1.5f);
            bxImg.type = Image.Type.Sliced;

            btnCloseX = bx.GetComponent<Button>();
            if (btnCloseX == null) btnCloseX = bx.gameObject.AddComponent<Button>();

            // Xóa Text cũ nếu có để tránh cảnh báo missing glyph font chữ
            Transform oldTextChild = bx.Find("Text");
            if (oldTextChild != null)
            {
                if (Application.isPlaying) Destroy(oldTextChild.gameObject);
                else DestroyImmediate(oldTextChild.gameObject);
            }

            // Tạo icon X bằng procedural sprite chuyên dụng
            Transform iconXT = bx.Find("Icon_X");
            if (iconXT == null)
            {
                GameObject iconXObj = new GameObject("Icon_X", typeof(RectTransform), typeof(Image));
                iconXObj.transform.SetParent(bx, false);
                iconXT = iconXObj.transform;
            }
            Image iconXImg = iconXT.GetComponent<Image>();
            iconXImg.sprite = LobbyPlayerRosterModal.GetOrCreateCloseXSprite(32, Color.white);
            iconXImg.color = Color.white;
            iconXImg.raycastTarget = false;
            RectTransform ixtr = iconXT.GetComponent<RectTransform>();
            ixtr.anchorMin = Vector2.zero;
            ixtr.anchorMax = Vector2.one;
            ixtr.offsetMin = new Vector2(7f, 7f);
            ixtr.offsetMax = new Vector2(-7f, -7f);

            // Divider
            Transform divT = dialogCard.Find("Divider");
            if (divT == null)
            {
                GameObject divObj = new GameObject("Divider", typeof(RectTransform));
                divObj.transform.SetParent(dialogCard, false);
                RectTransform divR = divObj.GetComponent<RectTransform>();
                divR.anchorMin = new Vector2(0.5f, 1f);
                divR.anchorMax = new Vector2(0.5f, 1f);
                divR.pivot = new Vector2(0.5f, 1f);
                divR.anchoredPosition = new Vector2(0f, -82f);
                divR.sizeDelta = new Vector2(430f, 1.5f);

                Image divImg = divObj.AddComponent<Image>();
                divImg.color = new Color(0f, 0.9f, 1f, 0.25f);
            }

            // 4. Row 1: Master Volume
            if (sliderMasterVolume == null)
            {
                sliderMasterVolume = BuildSliderRow(dialogCard, "Row_MasterVolume", new Vector2(0f, -100f),
                    "ÂM LƯỢNG TỔNG", font, out txtMasterVolumeValue);
            }

            // 5. Row 2: SFX Volume
            if (sliderSFXVolume == null)
            {
                sliderSFXVolume = BuildSliderRow(dialogCard, "Row_SFXVolume", new Vector2(0f, -175f),
                    "HIỆU ỨNG ÂM THANH (SFX)", font, out txtSFXVolumeValue);
            }

            // 6. Row 3: Fullscreen Toggle
            if (toggleFullscreen == null)
            {
                toggleFullscreen = BuildToggleRow(dialogCard, "Row_Fullscreen", new Vector2(0f, -250f),
                    "TOÀN MÀN HÌNH", font);
            }

            // 7. Dọn dẹp nút đóng thừa: Chỉ giữ lại DUY NHẤT 1 nút icon [X] ở góc trên bên phải
            CleanUpRedundantCloseButton();
        }

        private void CleanUpRedundantCloseButton()
        {
            if (dialogCard == null) return;
            Transform cb = dialogCard.Find("Btn_Close");
            if (cb != null)
            {
                if (Application.isPlaying)
                    Destroy(cb.gameObject);
                else
                    DestroyImmediate(cb.gameObject);
            }
            btnClose = null;
        }

        private Slider BuildSliderRow(Transform parent, string rowName, Vector2 anchoredPos, string labelText,
            TMP_FontAsset font, out TextMeshProUGUI valTxtOut)
        {
            GameObject rowObj = new GameObject(rowName, typeof(RectTransform));
            rowObj.transform.SetParent(parent, false);
            RectTransform rowR = rowObj.GetComponent<RectTransform>();
            rowR.anchorMin = new Vector2(0.5f, 1f);
            rowR.anchorMax = new Vector2(0.5f, 1f);
            rowR.pivot = new Vector2(0.5f, 1f);
            rowR.anchoredPosition = anchoredPos;
            rowR.sizeDelta = new Vector2(430f, 60f);

            // Label
            GameObject lblObj = new GameObject("Label", typeof(RectTransform));
            lblObj.transform.SetParent(rowObj.transform, false);
            RectTransform lblR = lblObj.GetComponent<RectTransform>();
            lblR.anchorMin = new Vector2(0f, 1f);
            lblR.anchorMax = new Vector2(0f, 1f);
            lblR.pivot = new Vector2(0f, 1f);
            lblR.anchoredPosition = new Vector2(0f, 0f);
            lblR.sizeDelta = new Vector2(280f, 22f);

            TextMeshProUGUI lblTxt = lblObj.AddComponent<TextMeshProUGUI>();
            if (font != null) lblTxt.font = font;
            lblTxt.text = labelText;
            lblTxt.fontSize = 12.5f;
            lblTxt.fontStyle = FontStyles.Bold;
            lblTxt.color = new Color(0.85f, 0.90f, 0.95f, 0.95f);
            lblTxt.alignment = TextAlignmentOptions.Left;

            // Value text
            GameObject valObj = new GameObject("ValueText", typeof(RectTransform));
            valObj.transform.SetParent(rowObj.transform, false);
            RectTransform valR = valObj.GetComponent<RectTransform>();
            valR.anchorMin = new Vector2(1f, 1f);
            valR.anchorMax = new Vector2(1f, 1f);
            valR.pivot = new Vector2(1f, 1f);
            valR.anchoredPosition = new Vector2(0f, 0f);
            valR.sizeDelta = new Vector2(80f, 22f);

            TextMeshProUGUI valTxt = valObj.AddComponent<TextMeshProUGUI>();
            if (font != null) valTxt.font = font;
            valTxt.text = "100%";
            valTxt.fontSize = 13f;
            valTxt.fontStyle = FontStyles.Bold;
            valTxt.color = new Color(0f, 0.96f, 1f, 1f);
            valTxt.alignment = TextAlignmentOptions.Right;
            valTxtOut = valTxt;

            // Slider Component
            GameObject sliderObj = new GameObject("Slider", typeof(RectTransform));
            sliderObj.transform.SetParent(rowObj.transform, false);
            RectTransform slR = sliderObj.GetComponent<RectTransform>();
            slR.anchorMin = new Vector2(0f, 0f);
            slR.anchorMax = new Vector2(1f, 0f);
            slR.pivot = new Vector2(0.5f, 0f);
            slR.anchoredPosition = new Vector2(0f, 2f);
            slR.sizeDelta = new Vector2(0f, 26f);

            // Background
            GameObject bgObj = new GameObject("Background", typeof(RectTransform));
            bgObj.transform.SetParent(sliderObj.transform, false);
            RectTransform bgR = bgObj.GetComponent<RectTransform>();
            bgR.anchorMin = new Vector2(0f, 0.5f);
            bgR.anchorMax = new Vector2(1f, 0.5f);
            bgR.pivot = new Vector2(0.5f, 0.5f);
            bgR.anchoredPosition = Vector2.zero;
            bgR.sizeDelta = new Vector2(0f, 10f);

            Image bgImg = bgObj.AddComponent<Image>();
            if (cachedSliderTrack == null)
                cachedSliderTrack = CreateRoundedSprite(32, 5, new Color(0.06f, 0.12f, 0.18f, 0.95f), new Color(0f, 0.5f, 0.7f, 0.4f), 1f);
            bgImg.sprite = cachedSliderTrack;
            bgImg.type = Image.Type.Sliced;

            // Fill Area
            GameObject faObj = new GameObject("Fill Area", typeof(RectTransform));
            faObj.transform.SetParent(sliderObj.transform, false);
            RectTransform faR = faObj.GetComponent<RectTransform>();
            faR.anchorMin = new Vector2(0f, 0.5f);
            faR.anchorMax = new Vector2(1f, 0.5f);
            faR.pivot = new Vector2(0.5f, 0.5f);
            faR.anchoredPosition = Vector2.zero;
            faR.sizeDelta = new Vector2(-12f, 10f);

            GameObject fillObj = new GameObject("Fill", typeof(RectTransform));
            fillObj.transform.SetParent(faObj.transform, false);
            RectTransform fillR = fillObj.GetComponent<RectTransform>();
            fillR.anchorMin = Vector2.zero;
            fillR.anchorMax = Vector2.one;
            fillR.offsetMin = Vector2.zero;
            fillR.offsetMax = Vector2.zero;

            Image fillImg = fillObj.AddComponent<Image>();
            if (cachedSliderFill == null)
                cachedSliderFill = CreateRoundedSprite(32, 5, new Color(0f, 0.85f, 1f, 0.95f), new Color(0.6f, 1f, 1f, 1f), 1f);
            fillImg.sprite = cachedSliderFill;
            fillImg.type = Image.Type.Sliced;

            // Handle Slide Area
            GameObject hsaObj = new GameObject("Handle Slide Area", typeof(RectTransform));
            hsaObj.transform.SetParent(sliderObj.transform, false);
            RectTransform hsaR = hsaObj.GetComponent<RectTransform>();
            hsaR.anchorMin = new Vector2(0f, 0.5f);
            hsaR.anchorMax = new Vector2(1f, 0.5f);
            hsaR.pivot = new Vector2(0.5f, 0.5f);
            hsaR.anchoredPosition = Vector2.zero;
            hsaR.sizeDelta = new Vector2(-22f, 24f);

            GameObject handleObj = new GameObject("Handle", typeof(RectTransform));
            handleObj.transform.SetParent(hsaObj.transform, false);
            RectTransform handleR = handleObj.GetComponent<RectTransform>();
            handleR.sizeDelta = new Vector2(22f, 22f);

            Image handleImg = handleObj.AddComponent<Image>();
            if (cachedSliderHandle == null)
                cachedSliderHandle = CreateRoundedSprite(32, 16, Color.white, new Color(0f, 0.9f, 1f, 1f), 2f);
            handleImg.sprite = cachedSliderHandle;

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.fillRect = fillR;
            slider.handleRect = handleR;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            return slider;
        }

        private Toggle BuildToggleRow(Transform parent, string rowName, Vector2 anchoredPos, string labelText,
            TMP_FontAsset font)
        {
            GameObject rowObj = new GameObject(rowName, typeof(RectTransform));
            rowObj.transform.SetParent(parent, false);
            RectTransform rowR = rowObj.GetComponent<RectTransform>();
            rowR.anchorMin = new Vector2(0.5f, 1f);
            rowR.anchorMax = new Vector2(0.5f, 1f);
            rowR.pivot = new Vector2(0.5f, 1f);
            rowR.anchoredPosition = anchoredPos;
            rowR.sizeDelta = new Vector2(430f, 42f);

            // Label
            GameObject lblObj = new GameObject("Label", typeof(RectTransform));
            lblObj.transform.SetParent(rowObj.transform, false);
            RectTransform lblR = lblObj.GetComponent<RectTransform>();
            lblR.anchorMin = new Vector2(0f, 0.5f);
            lblR.anchorMax = new Vector2(0f, 0.5f);
            lblR.pivot = new Vector2(0f, 0.5f);
            lblR.anchoredPosition = new Vector2(0f, 0f);
            lblR.sizeDelta = new Vector2(280f, 30f);

            TextMeshProUGUI lblTxt = lblObj.AddComponent<TextMeshProUGUI>();
            if (font != null) lblTxt.font = font;
            lblTxt.text = labelText;
            lblTxt.fontSize = 13.5f;
            lblTxt.fontStyle = FontStyles.Bold;
            lblTxt.color = new Color(0.85f, 0.90f, 0.95f, 0.95f);
            lblTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // Toggle Capsule
            GameObject toggleObj = new GameObject("Toggle", typeof(RectTransform));
            toggleObj.transform.SetParent(rowObj.transform, false);
            RectTransform tr = toggleObj.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(1f, 0.5f);
            tr.anchorMax = new Vector2(1f, 0.5f);
            tr.pivot = new Vector2(1f, 0.5f);
            tr.anchoredPosition = new Vector2(0f, 0f);
            tr.sizeDelta = new Vector2(62f, 32f);

            Image toggleBg = toggleObj.AddComponent<Image>();
            toggleBg.sprite = CreateRoundedSprite(32, 16, new Color(0.04f, 0.22f, 0.32f, 0.95f), new Color(0f, 0.9f, 1f, 0.85f), 1.5f);
            toggleBg.type = Image.Type.Sliced;

            // Handle Dot
            GameObject handleObj = new GameObject("Handle", typeof(RectTransform));
            handleObj.transform.SetParent(toggleObj.transform, false);
            RectTransform handleR = handleObj.GetComponent<RectTransform>();
            handleR.anchorMin = new Vector2(0.5f, 0.5f);
            handleR.anchorMax = new Vector2(0.5f, 0.5f);
            handleR.pivot = new Vector2(0.5f, 0.5f);
            handleR.anchoredPosition = new Vector2(16f, 0f);
            handleR.sizeDelta = new Vector2(24f, 24f);

            Image handleImg = handleObj.AddComponent<Image>();
            handleImg.sprite = CreateRoundedSprite(32, 16, Color.white, new Color(0f, 0.96f, 1f, 1f), 2f);

            Toggle toggle = toggleObj.AddComponent<Toggle>();
            toggle.targetGraphic = toggleBg;
            toggle.isOn = Screen.fullScreen;

            return toggle;
        }

        private static Sprite CreateRoundedSprite(int size, int radius, Color fill, Color border, float borderWidth = 1.5f)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            float r = radius;
            float minC = r;
            float maxC = size - r - 1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x, minC, maxC);
                    float cy = Mathf.Clamp(y, minC, maxC);
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));

                    Color c = Color.clear;
                    if (d <= r)
                    {
                        if (borderWidth > 0f && d >= (r - borderWidth))
                        {
                            float t = Mathf.Clamp01((r - d) / 1.0f);
                            c = Color.Lerp(border, fill, t);
                        }
                        else
                        {
                            c = fill;
                        }

                        if (d > r - 1.0f)
                        {
                            float aa = Mathf.Clamp01(r - d);
                            c.a *= aa;
                        }
                    }
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }
    }
}
