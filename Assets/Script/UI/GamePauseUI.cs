using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Fusion;
using OUTBREAK.Lobby;

namespace OUTBREAK.UI
{
    /// <summary>
    /// Menu Tạm Dừng (In-Game Pause Menu) phong cách Sci-Fi Glassmorphism.
    /// - Nhấn phím ESC: Bật/Tắt Menu Pause ở giữa màn hình; tạm thời mở khóa con trỏ chuột để thao tác.
    /// - Canvas riêng biệt với Override Sorting = true và Sort Order = 999 (đè lên toàn bộ HUD game, Stamina, Item bar).
    /// - Canvas Scaler: Scale With Screen Size, 1920x1080, Match = 0.5.
    /// - Dim Background Overlay màu đen mờ (Color = Black, Alpha = 0.78, phủ full màn hình Stretch all).
    /// - Panel_PauseMenu: Middle - Center (Min: 0.5, 0.5; Max: 0.5, 0.5; Pivot: 0.5, 0.5), PosX = 0, PosY = 0, Size: 400x460px.
    /// - 3 Nút chức năng pill (Rộng 300px, Cao 40px, Spacing 10px):
    ///   1. Btn_Resume ("TIẾP TỤC"): Đóng menu, khóa lại chuột vào tâm ngắm gameplay.
    ///   2. Btn_Settings ("CÀI ĐẶT"): Bật popup chỉnh âm lượng (Master/SFX) và đồ họa (LobbySettingsModal).
    ///   3. Btn_LeaveMatch ("RỜI TRẬN"): Nền đỏ/cam cảnh báo #D32F2F viền đỏ neon, ngắt kết nối an toàn và chuyển về Dat_Lobby.
    /// </summary>
    public class GamePauseUI : MonoBehaviour
    {
        public static bool IsGamePaused { get; private set; } = false;

        [Header("UI References")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject dimBackground;
        [SerializeField] private RectTransform pauseCard;
        [SerializeField] private CanvasGroup pauseCanvasGroup;
        [SerializeField] private Button btnResume;
        [SerializeField] private Button btnSettings;
        [SerializeField] private Button btnLeaveMatch;
        [SerializeField] private LobbySettingsModal settingsModal;

        private bool isPaused = false;
        private Coroutine activeAnimation;

        private static Sprite cachedCardBg;
        private static Sprite cachedBtnResumeBg;
        private static Sprite cachedBtnSettingsBg;
        private static Sprite cachedBtnLeaveBg;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsurePauseUIInScene()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName.Contains("Lobby") || sceneName.Contains("Login"))
                return;

            if (FindFirstObjectByType<GamePauseUI>() == null)
            {
                GameObject managerGO = new GameObject("[Auto]_GamePauseUI_Manager");
                GamePauseUI pauseUI = managerGO.AddComponent<GamePauseUI>();
                pauseUI.EnsureUIStructure();
                Debug.Log($"<color=#00F5FF>[GamePauseUI] Tự động khởi tạo In-Game Pause Menu trên scene: {sceneName}</color>");
            }
        }

        private void Awake()
        {
            EnsureUIStructure();
            EnsureCanvasGroup();

            if (pausePanel != null)
                pausePanel.SetActive(false);

            if (dimBackground != null)
                dimBackground.SetActive(false);

            IsGamePaused = false;
            isPaused = false;
        }

        private void Start()
        {
            BindListeners();
        }

        private void OnDestroy()
        {
            IsGamePaused = false;
            isPaused = false;
        }

        private void Update()
        {
            bool escPressed = false;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                escPressed = true;
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!escPressed && Input.GetKeyDown(KeyCode.Escape))
                escPressed = true;
#endif

            if (escPressed)
            {
                if (settingsModal != null && settingsModal.gameObject.activeSelf)
                {
                    settingsModal.Close();
                    return;
                }

                TogglePause();
            }
        }

        public void TogglePause()
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }

        public void PauseGame()
        {
            EnsureUIStructure();
            EnsureCanvasGroup();

            isPaused = true;
            IsGamePaused = true;

            SetCrosshairVisible(false);
            SetPlayerInputLocked(true);

            if (dimBackground != null)
                dimBackground.SetActive(true);

            if (pausePanel != null)
                pausePanel.SetActive(true);

            if (activeAnimation != null)
                StopCoroutine(activeAnimation);

            activeAnimation = StartCoroutine(AnimateOpen());
        }

        public void ResumeGame()
        {
            isPaused = false;
            IsGamePaused = false;

            if (activeAnimation != null)
            {
                StopCoroutine(activeAnimation);
                activeAnimation = null;
            }

            if (settingsModal != null && settingsModal.gameObject.activeSelf)
            {
                settingsModal.Close();
            }

            if (pausePanel != null)
                pausePanel.SetActive(false);

            if (dimBackground != null)
                dimBackground.SetActive(false);

            SetCrosshairVisible(true);
            SetPlayerInputLocked(false);
        }

        public void OpenSettings()
        {
            if (settingsModal == null)
            {
                EnsureSettingsModal();
            }

            if (settingsModal != null)
            {
                settingsModal.Open();
            }
        }

        private void OnLeaveMatchClicked()
        {
            Debug.Log("<color=#FF5555>[GamePauseUI] Người chơi bấm 'RỜI TRẬN' -> Thoát về sảnh Dat_Lobby...</color>");

            isPaused = false;
            IsGamePaused = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (NetWorkManager.Instance != null)
            {
                NetWorkManager.Instance.LobbySceneName = "Dat_Lobby";
                NetWorkManager.Instance.Disconnect();
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("Dat_Lobby");
            }
        }

        private void SetCrosshairVisible(bool visible)
        {
            if (Outbreak.Interaction.InteractionUI.Instance != null)
            {
                Outbreak.Interaction.InteractionUI.Instance.SetCrosshairVisible(visible);
            }

            var allImages = FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var img in allImages)
            {
                if (img != null && img.name == "CrosshairDot" && img.gameObject.scene.isLoaded)
                {
                    img.gameObject.SetActive(visible);
                }
            }
        }

        private void SetPlayerInputLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;

            var allCameras = FindObjectsByType<PlayerCamera>(FindObjectsSortMode.None);
            foreach (var cam in allCameras)
            {
                if (cam != null && cam.HasInputAuthority)
                {
                    cam.enabled = !locked;
                    break;
                }
            }
        }

        private void BindListeners()
        {
            if (btnResume != null)
            {
                btnResume.onClick.RemoveListener(ResumeGame);
                btnResume.onClick.AddListener(ResumeGame);
            }

            if (btnSettings != null)
            {
                btnSettings.onClick.RemoveListener(OpenSettings);
                btnSettings.onClick.AddListener(OpenSettings);
            }

            if (btnLeaveMatch != null)
            {
                btnLeaveMatch.onClick.RemoveListener(OnLeaveMatchClicked);
                btnLeaveMatch.onClick.AddListener(OnLeaveMatchClicked);
            }
        }

        private void EnsureCanvasGroup()
        {
            if (pauseCard != null && pauseCanvasGroup == null)
            {
                pauseCanvasGroup = pauseCard.GetComponent<CanvasGroup>();
                if (pauseCanvasGroup == null)
                    pauseCanvasGroup = pauseCard.gameObject.AddComponent<CanvasGroup>();
            }
        }

        private IEnumerator AnimateOpen()
        {
            if (pauseCard == null) yield break;

            EnsureCanvasGroup();

            float duration = 0.16f;
            float elapsed = 0f;

            pauseCard.localScale = Vector3.one * 0.94f;
            if (pauseCanvasGroup != null)
                pauseCanvasGroup.alpha = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.Sin(t * Mathf.PI * 0.5f);

                pauseCard.localScale = Vector3.LerpUnclamped(Vector3.one * 0.94f, Vector3.one, smoothT);
                if (pauseCanvasGroup != null)
                    pauseCanvasGroup.alpha = smoothT;

                yield return null;
            }

            pauseCard.localScale = Vector3.one;
            if (pauseCanvasGroup != null)
                pauseCanvasGroup.alpha = 1f;

            activeAnimation = null;
        }

        /// <summary>
        /// Tự động xây dựng toàn bộ cấu trúc UI Sci-Fi Glassmorphism:
        /// - Canvas Scaler: Scale With Screen Size, 1920x1080, Match = 0.5.
        /// - Dim_Background: Nằm trên Canvas, stretch full màn hình, đen mờ 0.78.
        /// - Panel_PauseMenu: Middle - Center (Min: 0.5, 0.5; Max: 0.5, 0.5; Pivot: 0.5, 0.5), PosX = 0, PosY = 0, Size: 400x460px.
        /// </summary>
        public void EnsureUIStructure()
        {
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas == null)
            {
                GameObject canvasGO = GameObject.Find("Canvas_GamePauseMenu");
                if (canvasGO == null)
                {
                    canvasGO = new GameObject("Canvas_GamePauseMenu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                }

                parentCanvas = canvasGO.GetComponent<Canvas>();
                parentCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                parentCanvas.overrideSorting = true;
                parentCanvas.sortingOrder = 999;

                transform.SetParent(parentCanvas.transform, false);
            }
            else
            {
                parentCanvas.overrideSorting = true;
                parentCanvas.sortingOrder = 999;
            }

            // Cấu hình Canvas Scaler chuẩn: Scale With Screen Size, 1920x1080, Match = 0.5
            CanvasScaler scaler = parentCanvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = parentCanvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            TMP_FontAsset font = GetBestVietnameseFont();

            // 1. Dim Background Overlay trực tiếp trên parentCanvas (Stretch full màn hình)
            Transform dimT = parentCanvas.transform.Find("Dim_Background");
            if (dimT == null)
            {
                GameObject dimObj = new GameObject("Dim_Background", typeof(RectTransform), typeof(Image), typeof(Button));
                dimObj.transform.SetParent(parentCanvas.transform, false);
                dimObj.transform.SetAsFirstSibling();
                dimT = dimObj.transform;
            }
            else
            {
                dimT.SetAsFirstSibling();
            }

            RectTransform dr = dimT.GetComponent<RectTransform>();
            dr.anchorMin = Vector2.zero;
            dr.anchorMax = Vector2.one;
            dr.offsetMin = Vector2.zero;
            dr.offsetMax = Vector2.zero;

            Image dimImg = dimT.GetComponent<Image>();
            if (dimImg == null) dimImg = dimT.gameObject.AddComponent<Image>();
            dimImg.color = new Color(0f, 0f, 0f, 0.78f);

            Button dimBtn = dimT.GetComponent<Button>();
            if (dimBtn == null) dimBtn = dimT.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.RemoveListener(ResumeGame);
            dimBtn.onClick.AddListener(ResumeGame);

            dimBackground = dimT.gameObject;

            // 2. Panel_PauseMenu: Middle - Center, TUYỆT ĐỐI Width = 400, Height = 460 (KHÔNG stretch full)
            if (pausePanel == null)
            {
                Transform existing = parentCanvas.transform.Find("Panel_PauseMenu");
                if (existing != null)
                {
                    pausePanel = existing.gameObject;
                }
                else
                {
                    GameObject panelObj = new GameObject("Panel_PauseMenu", typeof(RectTransform), typeof(Image));
                    panelObj.transform.SetParent(parentCanvas.transform, false);
                    pausePanel = panelObj;
                }
            }

            RectTransform panelRect = pausePanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(400f, 460f); // Tuyệt đối 400x460px

            pauseCard = panelRect;

            // Dọn dẹp bất kỳ container con cũ (Panel_PauseCard cũ) nếu có
            Transform oldInnerCard = panelRect.Find("Panel_PauseCard");
            if (oldInnerCard != null)
            {
                // Chuyển toàn bộ con của Panel_PauseCard ra ngoài Panel_PauseMenu rồi xóa Panel_PauseCard
                while (oldInnerCard.childCount > 0)
                {
                    Transform c = oldInnerCard.GetChild(0);
                    c.SetParent(panelRect, false);
                }
                DestroyImmediate(oldInnerCard.gameObject);
            }

            // Dọn dẹp các nút cũ thô sơ
            CleanUpLegacyButtons(panelRect);

            // Nền kính bo góc 16px viền Cyan neon mỏng
            Image cardImg = pausePanel.GetComponent<Image>();
            if (cardImg == null) cardImg = pausePanel.AddComponent<Image>();
            if (cachedCardBg == null)
            {
                cachedCardBg = CreateRoundedSprite(64, 16,
                    new Color(0.04f, 0.08f, 0.14f, 0.95f),
                    new Color(0f, 0.96f, 1f, 0.85f),
                    1.5f);
            }
            cardImg.sprite = cachedCardBg;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = Color.white;

            EnsureCanvasGroup();

            // 3. Header Texts (Tất cả dùng Center anchor & Pivot)
            Transform tagT = panelRect.Find("Txt_Tag");
            if (tagT == null)
            {
                GameObject tagObj = new GameObject("Txt_Tag", typeof(RectTransform));
                tagObj.transform.SetParent(panelRect, false);
                tagT = tagObj.transform;
            }
            RectTransform tr = tagT.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(0.5f, 0.5f);
            tr.anchorMax = new Vector2(0.5f, 0.5f);
            tr.pivot = new Vector2(0.5f, 0.5f);
            tr.anchoredPosition = new Vector2(0f, 195f);
            tr.sizeDelta = new Vector2(340f, 18f);

            TextMeshProUGUI tagTxt = tagT.GetComponent<TextMeshProUGUI>();
            if (tagTxt == null) tagTxt = tagT.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) tagTxt.font = font;
            tagTxt.text = "HỆ THỐNG / OUTBREAK";
            tagTxt.fontSize = 12;
            tagTxt.fontStyle = FontStyles.Bold;
            tagTxt.characterSpacing = 2.5f;
            tagTxt.color = new Color(0f, 0.96f, 1f, 0.9f);
            tagTxt.alignment = TextAlignmentOptions.Center;

            Transform titleT = panelRect.Find("Txt_Title");
            if (titleT == null)
            {
                GameObject titleObj = new GameObject("Txt_Title", typeof(RectTransform));
                titleObj.transform.SetParent(panelRect, false);
                titleT = titleObj.transform;
            }
            RectTransform titr = titleT.GetComponent<RectTransform>();
            titr.anchorMin = new Vector2(0.5f, 0.5f);
            titr.anchorMax = new Vector2(0.5f, 0.5f);
            titr.pivot = new Vector2(0.5f, 0.5f);
            titr.anchoredPosition = new Vector2(0f, 165f);
            titr.sizeDelta = new Vector2(340f, 32f);

            TextMeshProUGUI titleTxt = titleT.GetComponent<TextMeshProUGUI>();
            if (titleTxt == null) titleTxt = titleT.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) titleTxt.font = font;
            titleTxt.text = "TẠM DỪNG";
            titleTxt.fontSize = 26;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.characterSpacing = 1.5f;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAlignmentOptions.Center;

            // Divider Line
            Transform lineT = panelRect.Find("Line_Divider");
            if (lineT == null)
            {
                GameObject lineObj = new GameObject("Line_Divider", typeof(RectTransform), typeof(Image));
                lineObj.transform.SetParent(panelRect, false);
                lineT = lineObj.transform;
            }
            RectTransform lr = lineT.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0.5f, 0.5f);
            lr.anchorMax = new Vector2(0.5f, 0.5f);
            lr.pivot = new Vector2(0.5f, 0.5f);
            lr.anchoredPosition = new Vector2(0f, 138f);
            lr.sizeDelta = new Vector2(300f, 1.5f);

            Image lineImg = lineT.GetComponent<Image>();
            lineImg.color = new Color(0f, 0.85f, 1f, 0.40f);

            // 4. 3 Nút chức năng pill (Rộng 300px, Cao 40px, Spacing 10px)
            if (cachedBtnResumeBg == null)
            {
                cachedBtnResumeBg = CreateRoundedSprite(64, 20, // pill radius 20
                    new Color(0.04f, 0.28f, 0.22f, 0.95f),
                    new Color(0.13f, 0.85f, 0.50f, 0.95f),
                    1.8f);
            }
            if (cachedBtnSettingsBg == null)
            {
                cachedBtnSettingsBg = CreateRoundedSprite(64, 20, // pill radius 20
                    new Color(0.05f, 0.18f, 0.32f, 0.95f),
                    new Color(0f, 0.85f, 1f, 0.85f),
                    1.8f);
            }
            if (cachedBtnLeaveBg == null)
            {
                cachedBtnLeaveBg = CreateRoundedSprite(64, 20, // pill radius 20
                    new Color(0.827f, 0.184f, 0.184f, 0.95f),
                    new Color(1f, 0.4f, 0.4f, 1f),
                    2f);
            }

            float btnWidth = 300f;
            float btnHeight = 40f;

            // 1) Btn_Resume ("TIẾP TỤC"): PosY = +95f
            Transform rT = panelRect.Find("Btn_Resume");
            if (rT == null)
            {
                btnResume = CreateStyledButton(panelRect, "Btn_Resume", "TIẾP TỤC",
                    new Vector2(0f, 95f), new Vector2(btnWidth, btnHeight),
                    cachedBtnResumeBg, font, Color.white, 15);
            }
            else
            {
                btnResume = rT.GetComponent<Button>();
                RectTransform rt = btnResume.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, 95f);
                rt.sizeDelta = new Vector2(btnWidth, btnHeight);
                Image img = btnResume.GetComponent<Image>();
                if (img != null) img.sprite = cachedBtnResumeBg;
                TextMeshProUGUI txt = btnResume.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.fontSize = 15;
            }

            // 2) Btn_Settings ("CÀI ĐẶT"): PosY = +45f (Spacing 10px)
            Transform sT = panelRect.Find("Btn_Settings");
            if (sT == null)
            {
                btnSettings = CreateStyledButton(panelRect, "Btn_Settings", "CÀI ĐẶT",
                    new Vector2(0f, 45f), new Vector2(btnWidth, btnHeight),
                    cachedBtnSettingsBg, font, Color.white, 15);
            }
            else
            {
                btnSettings = sT.GetComponent<Button>();
                RectTransform rt = btnSettings.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, 45f);
                rt.sizeDelta = new Vector2(btnWidth, btnHeight);
                Image img = btnSettings.GetComponent<Image>();
                if (img != null) img.sprite = cachedBtnSettingsBg;
                TextMeshProUGUI txt = btnSettings.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.fontSize = 15;
            }

            // 3) Btn_LeaveMatch ("RỜI TRẬN"): PosY = -5f (Spacing 10px)
            Transform lT = panelRect.Find("Btn_LeaveMatch");
            if (lT == null)
            {
                btnLeaveMatch = CreateStyledButton(panelRect, "Btn_LeaveMatch", "RỜI TRẬN",
                    new Vector2(0f, -5f), new Vector2(btnWidth, btnHeight),
                    cachedBtnLeaveBg, font, Color.white, 15);
            }
            else
            {
                btnLeaveMatch = lT.GetComponent<Button>();
                RectTransform rt = btnLeaveMatch.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, -5f);
                rt.sizeDelta = new Vector2(btnWidth, btnHeight);
                Image img = btnLeaveMatch.GetComponent<Image>();
                if (img != null) img.sprite = cachedBtnLeaveBg;
                TextMeshProUGUI txt = btnLeaveMatch.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.fontSize = 15;
            }

            // 5. Dòng thông báo phụ: fontSize = 12, PosY = -48f
            Transform subT = panelRect.Find("Txt_Notice");
            if (subT == null)
            {
                GameObject subObj = new GameObject("Txt_Notice", typeof(RectTransform));
                subObj.transform.SetParent(panelRect, false);
                subT = subObj.transform;
            }
            RectTransform sr = subT.GetComponent<RectTransform>();
            sr.anchorMin = new Vector2(0.5f, 0.5f);
            sr.anchorMax = new Vector2(0.5f, 0.5f);
            sr.pivot = new Vector2(0.5f, 0.5f);
            sr.anchoredPosition = new Vector2(0f, -48f);
            sr.sizeDelta = new Vector2(340f, 20f);

            TextMeshProUGUI subTxt = subT.GetComponent<TextMeshProUGUI>();
            if (subTxt == null) subTxt = subT.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) subTxt.font = font;
            subTxt.text = "Rời trận sẽ ngắt kết nối an toàn về sảnh chờ";
            subTxt.fontSize = 12;
            subTxt.color = new Color(0.6f, 0.72f, 0.82f, 0.85f);
            subTxt.alignment = TextAlignmentOptions.Center;

            // 6. Bottom Hint Text: PosY = -200f (sát mép đáy bên trong panel 460px)
            Transform hintT = panelRect.Find("Txt_Hint");
            if (hintT == null)
            {
                GameObject hintObj = new GameObject("Txt_Hint", typeof(RectTransform));
                hintObj.transform.SetParent(panelRect, false);
                hintT = hintObj.transform;
            }
            RectTransform hr = hintT.GetComponent<RectTransform>();
            hr.anchorMin = new Vector2(0.5f, 0.5f);
            hr.anchorMax = new Vector2(0.5f, 0.5f);
            hr.pivot = new Vector2(0.5f, 0.5f);
            hr.anchoredPosition = new Vector2(0f, -200f);
            hr.sizeDelta = new Vector2(340f, 22f);

            TextMeshProUGUI hintTxt = hintT.GetComponent<TextMeshProUGUI>();
            if (hintTxt == null) hintTxt = hintT.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) hintTxt.font = font;
            hintTxt.text = "Nhấn [ESC] để quay lại trò chơi";
            hintTxt.fontSize = 11;
            hintTxt.color = new Color(0.45f, 0.55f, 0.65f, 0.8f);
            hintTxt.alignment = TextAlignmentOptions.Center;

            EnsureSettingsModal();
            BindListeners();
        }

        private void CleanUpLegacyButtons(RectTransform panelRect)
        {
            for (int i = panelRect.childCount - 1; i >= 0; i--)
            {
                Transform child = panelRect.GetChild(i);
                if (child.name == "Btn_Resume" || child.name == "Btn_Settings" || child.name == "Btn_LeaveMatch" ||
                    child.name == "Txt_Tag" || child.name == "Txt_Title" || child.name == "Line_Divider" ||
                    child.name == "Txt_Notice" || child.name == "Txt_Hint" || child.name == "Modal_Settings")
                    continue;

                if (child.GetComponent<Button>() != null || child.name.Contains("btn") || child.name.Contains("Btn"))
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        private void EnsureSettingsModal()
        {
            if (settingsModal != null) return;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                settingsModal = canvas.GetComponentInChildren<LobbySettingsModal>(true);
            }

            if (settingsModal == null && pausePanel != null)
            {
                GameObject modalObj = new GameObject("Modal_Settings", typeof(RectTransform));
                modalObj.transform.SetParent(pausePanel.transform.parent, false);

                Canvas modalCanvas = modalObj.AddComponent<Canvas>();
                modalCanvas.overrideSorting = true;
                modalCanvas.sortingOrder = 1000;
                modalObj.AddComponent<GraphicRaycaster>();

                settingsModal = modalObj.AddComponent<LobbySettingsModal>();
                settingsModal.EnsureUIStructure();
                modalObj.SetActive(false);
            }
        }

        private static Button CreateStyledButton(
            Transform parent,
            string objName,
            string label,
            Vector2 anchoredPos,
            Vector2 size,
            Sprite bgSprite,
            TMP_FontAsset font,
            Color textColor,
            float fontSize)
        {
            GameObject btnObj = new GameObject(objName, typeof(RectTransform));
            btnObj.transform.SetParent(parent, false);

            RectTransform r = btnObj.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = anchoredPos;
            r.sizeDelta = size;

            Image img = btnObj.AddComponent<Image>();
            img.sprite = bgSprite;
            img.type = Image.Type.Sliced;

            Button btn = btnObj.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cb.colorMultiplier = 1f;
            btn.colors = cb;

            GameObject textObj = new GameObject("Txt_Label", typeof(RectTransform));
            textObj.transform.SetParent(btnObj.transform, false);
            RectTransform tr = textObj.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = label;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 1.2f;
            tmp.color = textColor;
            tmp.alignment = TextAlignmentOptions.Center;

            return btn;
        }

        private static TMP_FontAsset GetBestVietnameseFont()
        {
            var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (fonts != null)
            {
                foreach (var f in fonts)
                {
                    if (f != null && (f.name.Contains("Nunito") || f.name.Contains("SVN-Avo")))
                        return f;
                }
            }
            return TMPro.TMP_Settings.defaultFontAsset;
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
