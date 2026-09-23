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
    /// - Dim Background Overlay màu đen mờ (Color = Black, Alpha = 0.78, phủ full màn hình Stretch all).
    /// - Hộp menu trung tâm bo góc kính mờ viền Cyan neon #00F5FF, tiêu đề: "TẠM DỪNG".
    /// - 3 Nút chức năng pill xếp dọc thẳng hàng (Khung cao 520px):
    ///   1. Btn_Resume ("TIẾP TỤC"): Đóng menu, khóa lại chuột vào tâm ngắm gameplay.
    ///   2. Btn_Settings ("CÀI ĐẶT"): Bật popup chỉnh âm lượng (Master/SFX) và đồ họa (LobbySettingsModal).
    ///   3. Btn_LeaveMatch ("RỜI TRẬN"): Nền đỏ/cam cảnh báo #D32F2F viền đỏ neon, ngắt kết nối an toàn và chuyển về Dat_Lobby.
    /// </summary>
    public class GamePauseUI : MonoBehaviour
    {
        public static bool IsGamePaused { get; private set; } = false;

        [Header("UI References")]
        [SerializeField] private GameObject pausePanel;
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
            // Không nạp trên scene Lobby hoặc Login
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
                // Nếu Settings Modal đang mở, bấm ESC sẽ đóng Settings trước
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

            // 1. Tắt tâm ngắm Crosshair (chấm trắng ở giữa màn hình)
            SetCrosshairVisible(false);

            // 2. Mở khóa chuột tự do
            SetPlayerInputLocked(true);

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

            // Khôi phục tâm ngắm Crosshair
            SetCrosshairVisible(true);

            // Khóa chuột vào tâm ngắm gameplay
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

            // 1. Mở khóa chuột hoàn toàn
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // 2. Ngắt kết nối phòng qua Photon Fusion và chuyển scene về Dat_Lobby
            if (NetWorkManager.Instance != null)
            {
                NetWorkManager.Instance.LobbySceneName = "Dat_Lobby";
                NetWorkManager.Instance.Disconnect();
            }
            else
            {
                // Fallback an toàn tuyệt đối về đúng Dat_Lobby
                UnityEngine.SceneManagement.SceneManager.LoadScene("Dat_Lobby");
            }
        }

        private void SetCrosshairVisible(bool visible)
        {
            // Tắt/bật Crosshair của InteractionUI
            if (Outbreak.Interaction.InteractionUI.Instance != null)
            {
                Outbreak.Interaction.InteractionUI.Instance.SetCrosshairVisible(visible);
            }

            // Tìm và xử lý tất cả GameObject tên CrosshairDot trong scene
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
            // Mở chuột khi pause (locked = true), khóa chuột vào tâm ngắm khi resume (locked = false)
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;

            // Tạm dừng/kích hoạt lại xoay góc nhìn camera của local player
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
        /// Tự động xây dựng toàn bộ cấu trúc UI Sci-Fi Glassmorphism hoàn chỉnh:
        /// - Canvas riêng biệt với Override Sorting = true và Sort Order = 999.
        /// - Dim Background đen mờ 0.78 phủ kín toàn màn hình.
        /// - Hộp thoại trung tâm cao 520px chứa đủ cả 3 nút: TIẾP TỤC, CÀI ĐẶT, RỜI TRẬN.
        /// </summary>
        public void EnsureUIStructure()
        {
            // 1. Tạo Canvas riêng biệt cho Menu Pause nếu chưa có để đảm bảo Sort Order = 999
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
                parentCanvas.sortingOrder = 999; // Cực kỳ cao, đè lên mọi HUD trong game

                var scaler = canvasGO.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;

                transform.SetParent(parentCanvas.transform, false);
            }
            else
            {
                // Nếu đang nằm trong một Canvas có sẵn, ghi đè Sort Order lên 999
                parentCanvas.overrideSorting = true;
                parentCanvas.sortingOrder = 999;
            }

            TMP_FontAsset font = GetBestVietnameseFont();

            // 2. Tìm hoặc tạo root PausePanel
            if (pausePanel == null)
            {
                Transform existing = parentCanvas.transform.Find("Panel_PauseMenu");
                if (existing == null) existing = parentCanvas.transform.Find("PausePanel");
                if (existing != null)
                {
                    pausePanel = existing.gameObject;
                }
                else
                {
                    GameObject panelObj = new GameObject("Panel_PauseMenu", typeof(RectTransform));
                    panelObj.transform.SetParent(parentCanvas.transform, false);
                    pausePanel = panelObj;
                }
            }

            // Gán thêm Canvas & GraphicRaycaster trực tiếp lên pausePanel với Override Sorting = 999
            // để đảm bảo 100% đè lên mọi Canvas con hay HUD khác trong cùng scene
            Canvas panelSubCanvas = pausePanel.GetComponent<Canvas>();
            if (panelSubCanvas == null) panelSubCanvas = pausePanel.AddComponent<Canvas>();
            panelSubCanvas.overrideSorting = true;
            panelSubCanvas.sortingOrder = 999;

            if (pausePanel.GetComponent<GraphicRaycaster>() == null)
                pausePanel.AddComponent<GraphicRaycaster>();

            RectTransform panelRect = pausePanel.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            // Dọn dẹp triệt để các nút trắng cũ nếu có trong scene gốc
            CleanUpLegacyButtons(panelRect);

            // 3. Dim Background Overlay (Color = Black, Alpha = 0.78, phủ full màn hình Stretch all)
            Transform dimT = panelRect.Find("Dim_Background");
            if (dimT == null)
            {
                GameObject dimObj = new GameObject("Dim_Background", typeof(RectTransform));
                dimObj.transform.SetParent(panelRect, false);
                dimObj.transform.SetAsFirstSibling();
                RectTransform dr = dimObj.GetComponent<RectTransform>();
                dr.anchorMin = Vector2.zero;
                dr.anchorMax = Vector2.one;
                dr.offsetMin = Vector2.zero;
                dr.offsetMax = Vector2.zero;

                Image dimImg = dimObj.AddComponent<Image>();
                dimImg.color = new Color(0f, 0f, 0f, 0.78f); // Đen mờ 0.78 che chắn toàn bộ HUD

                Button dimBtn = dimObj.AddComponent<Button>();
                dimBtn.transition = Selectable.Transition.None;
                dimBtn.onClick.AddListener(ResumeGame);
            }
            else
            {
                dimT.SetAsFirstSibling();
                RectTransform dr = dimT.GetComponent<RectTransform>();
                dr.anchorMin = Vector2.zero;
                dr.anchorMax = Vector2.one;
                dr.offsetMin = Vector2.zero;
                dr.offsetMax = Vector2.zero;

                Image dimImg = dimT.GetComponent<Image>();
                if (dimImg != null)
                {
                    dimImg.color = new Color(0f, 0f, 0f, 0.78f);
                }
            }

            // 4. Central Card (Panel_PauseCard) - Chiều cao 520px, bo góc kính mờ viền Cyan neon #00F5FF
            if (pauseCard == null)
            {
                Transform cardT = panelRect.Find("Panel_PauseCard");
                if (cardT != null)
                {
                    pauseCard = cardT.GetComponent<RectTransform>();
                }
                else
                {
                    GameObject cardObj = new GameObject("Panel_PauseCard", typeof(RectTransform));
                    cardObj.transform.SetParent(panelRect, false);
                    pauseCard = cardObj.GetComponent<RectTransform>();
                    pauseCard.anchorMin = new Vector2(0.5f, 0.5f);
                    pauseCard.anchorMax = new Vector2(0.5f, 0.5f);
                    pauseCard.pivot = new Vector2(0.5f, 0.5f);
                    pauseCard.anchoredPosition = Vector2.zero;
                }
            }

            // Cập nhật kích thước chuẩn: Rộng 420px, Cao 480px (không vượt quá 500px)
            pauseCard.sizeDelta = new Vector2(420f, 480f);
            pauseCard.anchoredPosition = Vector2.zero;

            Image cardImg = pauseCard.GetComponent<Image>();
            if (cardImg == null) cardImg = pauseCard.gameObject.AddComponent<Image>();
            if (cachedCardBg == null)
            {
                cachedCardBg = CreateRoundedSprite(64, 16,
                    new Color(0.04f, 0.08f, 0.14f, 0.95f),
                    new Color(0f, 0.96f, 1f, 0.85f), // Viền Cyan neon #00F5FF mỏng
                    1.5f);
            }
            cardImg.sprite = cachedCardBg;
            cardImg.type = Image.Type.Sliced;

            EnsureCanvasGroup();

            // 5. Header Texts
            Transform tagT = pauseCard.Find("Txt_Tag");
            if (tagT == null)
            {
                GameObject tagObj = new GameObject("Txt_Tag", typeof(RectTransform));
                tagObj.transform.SetParent(pauseCard, false);
                RectTransform tr = tagObj.GetComponent<RectTransform>();
                tr.anchorMin = new Vector2(0.5f, 1f);
                tr.anchorMax = new Vector2(0.5f, 1f);
                tr.pivot = new Vector2(0.5f, 1f);
                tr.anchoredPosition = new Vector2(0f, -20f);
                tr.sizeDelta = new Vector2(360f, 18f);

                TextMeshProUGUI tagTxt = tagObj.AddComponent<TextMeshProUGUI>();
                if (font != null) tagTxt.font = font;
                tagTxt.text = "HỆ THỐNG / OUTBREAK";
                tagTxt.fontSize = 13;
                tagTxt.fontStyle = FontStyles.Bold;
                tagTxt.characterSpacing = 2.5f;
                tagTxt.color = new Color(0f, 0.96f, 1f, 0.9f);
                tagTxt.alignment = TextAlignmentOptions.Center;
            }
            else
            {
                RectTransform tr = tagT.GetComponent<RectTransform>();
                tr.anchoredPosition = new Vector2(0f, -20f);
                tr.sizeDelta = new Vector2(360f, 18f);
                TextMeshProUGUI tagTxt = tagT.GetComponent<TextMeshProUGUI>();
                if (tagTxt != null) tagTxt.fontSize = 13;
            }

            Transform titleT = pauseCard.Find("Txt_Title");
            if (titleT == null)
            {
                GameObject titleObj = new GameObject("Txt_Title", typeof(RectTransform));
                titleObj.transform.SetParent(pauseCard, false);
                RectTransform tr = titleObj.GetComponent<RectTransform>();
                tr.anchorMin = new Vector2(0.5f, 1f);
                tr.anchorMax = new Vector2(0.5f, 1f);
                tr.pivot = new Vector2(0.5f, 1f);
                tr.anchoredPosition = new Vector2(0f, -42f);
                tr.sizeDelta = new Vector2(360f, 36f);

                TextMeshProUGUI titleTxt = titleObj.AddComponent<TextMeshProUGUI>();
                if (font != null) titleTxt.font = font;
                titleTxt.text = "TẠM DỪNG";
                titleTxt.fontSize = 28;
                titleTxt.fontStyle = FontStyles.Bold;
                titleTxt.characterSpacing = 1.5f;
                titleTxt.color = Color.white;
                titleTxt.alignment = TextAlignmentOptions.Center;
            }
            else
            {
                RectTransform tr = titleT.GetComponent<RectTransform>();
                tr.anchoredPosition = new Vector2(0f, -42f);
                tr.sizeDelta = new Vector2(360f, 36f);
                TextMeshProUGUI titleTxt = titleT.GetComponent<TextMeshProUGUI>();
                if (titleTxt != null) titleTxt.fontSize = 28;
            }

            // Divider Line
            Transform lineT = pauseCard.Find("Line_Divider");
            if (lineT == null)
            {
                GameObject lineObj = new GameObject("Line_Divider", typeof(RectTransform));
                lineObj.transform.SetParent(pauseCard, false);
                RectTransform lr = lineObj.GetComponent<RectTransform>();
                lr.anchorMin = new Vector2(0.5f, 1f);
                lr.anchorMax = new Vector2(0.5f, 1f);
                lr.pivot = new Vector2(0.5f, 1f);
                lr.anchoredPosition = new Vector2(0f, -84f);
                lr.sizeDelta = new Vector2(320f, 1.5f);

                Image lineImg = lineObj.AddComponent<Image>();
                lineImg.color = new Color(0f, 0.85f, 1f, 0.45f);
            }
            else
            {
                RectTransform lr = lineT.GetComponent<RectTransform>();
                lr.anchoredPosition = new Vector2(0f, -84f);
                lr.sizeDelta = new Vector2(320f, 1.5f);
            }

            // 6. Action Buttons Stack (Pill rounded 320x44px, Spacing 12px)
            if (cachedBtnResumeBg == null)
            {
                cachedBtnResumeBg = CreateRoundedSprite(64, 22, // pill
                    new Color(0.04f, 0.28f, 0.22f, 0.95f),
                    new Color(0.13f, 0.85f, 0.50f, 0.95f),
                    1.8f);
            }
            if (cachedBtnSettingsBg == null)
            {
                cachedBtnSettingsBg = CreateRoundedSprite(64, 22, // pill
                    new Color(0.05f, 0.18f, 0.32f, 0.95f),
                    new Color(0f, 0.85f, 1f, 0.85f),
                    1.8f);
            }
            if (cachedBtnLeaveBg == null)
            {
                cachedBtnLeaveBg = CreateRoundedSprite(64, 22, // pill
                    new Color(0.827f, 0.184f, 0.184f, 0.95f), // #D32F2F đỏ cam cảnh báo
                    new Color(1f, 0.4f, 0.4f, 1f),             // Viền đỏ neon phát sáng
                    2f);
            }

            float btnWidth = 320f;
            float btnHeight = 44f;

            // 1) Btn_Resume ("TIẾP TỤC")
            Transform rT = pauseCard.Find("Btn_Resume");
            if (rT == null)
            {
                btnResume = CreateStyledButton(pauseCard, "Btn_Resume", "TIẾP TỤC",
                    new Vector2(0f, -104f), new Vector2(btnWidth, btnHeight),
                    cachedBtnResumeBg, font, Color.white, 15);
            }
            else
            {
                btnResume = rT.GetComponent<Button>();
                RectTransform rt = btnResume.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0f, -104f);
                rt.sizeDelta = new Vector2(btnWidth, btnHeight);
                Image img = btnResume.GetComponent<Image>();
                if (img != null) img.sprite = cachedBtnResumeBg;
                TextMeshProUGUI txt = btnResume.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.fontSize = 15;
            }

            // 2) Btn_Settings ("CÀI ĐẶT") - Spacing 12px -> -104 - 44 - 12 = -160f
            Transform sT = pauseCard.Find("Btn_Settings");
            if (sT == null)
            {
                btnSettings = CreateStyledButton(pauseCard, "Btn_Settings", "CÀI ĐẶT",
                    new Vector2(0f, -160f), new Vector2(btnWidth, btnHeight),
                    cachedBtnSettingsBg, font, Color.white, 15);
            }
            else
            {
                btnSettings = sT.GetComponent<Button>();
                RectTransform rt = btnSettings.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0f, -160f);
                rt.sizeDelta = new Vector2(btnWidth, btnHeight);
                Image img = btnSettings.GetComponent<Image>();
                if (img != null) img.sprite = cachedBtnSettingsBg;
                TextMeshProUGUI txt = btnSettings.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.fontSize = 15;
            }

            // 3) Btn_LeaveMatch ("RỜI TRẬN") - Spacing 12px -> -160 - 44 - 12 = -216f
            Transform lT = pauseCard.Find("Btn_LeaveMatch");
            if (lT == null)
            {
                btnLeaveMatch = CreateStyledButton(pauseCard, "Btn_LeaveMatch", "RỜI TRẬN",
                    new Vector2(0f, -216f), new Vector2(btnWidth, btnHeight),
                    cachedBtnLeaveBg, font, Color.white, 15);
            }
            else
            {
                btnLeaveMatch = lT.GetComponent<Button>();
                RectTransform rt = btnLeaveMatch.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0f, -216f);
                rt.sizeDelta = new Vector2(btnWidth, btnHeight);
                Image img = btnLeaveMatch.GetComponent<Image>();
                if (img != null) img.sprite = cachedBtnLeaveBg;
                TextMeshProUGUI txt = btnLeaveMatch.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.fontSize = 15;
            }

            // Dòng thông báo phụ đặt ngay dưới nút Rời Trận
            Transform subT = pauseCard.Find("Txt_Notice");
            if (subT == null)
            {
                GameObject subObj = new GameObject("Txt_Notice", typeof(RectTransform));
                subObj.transform.SetParent(pauseCard, false);
                RectTransform sr = subObj.GetComponent<RectTransform>();
                sr.anchorMin = new Vector2(0.5f, 1f);
                sr.anchorMax = new Vector2(0.5f, 1f);
                sr.pivot = new Vector2(0.5f, 1f);
                sr.anchoredPosition = new Vector2(0f, -276f);
                sr.sizeDelta = new Vector2(340f, 20f);

                TextMeshProUGUI subTxt = subObj.AddComponent<TextMeshProUGUI>();
                if (font != null) subTxt.font = font;
                subTxt.text = "Rời trận sẽ ngắt kết nối an toàn về sảnh chờ";
                subTxt.fontSize = 11;
                subTxt.color = new Color(0.6f, 0.72f, 0.82f, 0.85f);
                subTxt.alignment = TextAlignmentOptions.Center;
            }
            else
            {
                RectTransform sr = subT.GetComponent<RectTransform>();
                sr.anchoredPosition = new Vector2(0f, -276f);
                sr.sizeDelta = new Vector2(340f, 20f);
                TextMeshProUGUI subTxt = subT.GetComponent<TextMeshProUGUI>();
                if (subTxt != null) subTxt.fontSize = 11;
            }

            // 7. Bottom Hint Text - Đặt sát bên trong mép đáy thẻ (16px từ đáy)
            Transform hintT = pauseCard.Find("Txt_Hint");
            if (hintT == null)
            {
                GameObject hintObj = new GameObject("Txt_Hint", typeof(RectTransform));
                hintObj.transform.SetParent(pauseCard, false);
                RectTransform hr = hintObj.GetComponent<RectTransform>();
                hr.anchorMin = new Vector2(0.5f, 0f);
                hr.anchorMax = new Vector2(0.5f, 0f);
                hr.pivot = new Vector2(0.5f, 0f);
                hr.anchoredPosition = new Vector2(0f, 16f);
                hr.sizeDelta = new Vector2(340f, 20f);

                TextMeshProUGUI hintTxt = hintObj.AddComponent<TextMeshProUGUI>();
                if (font != null) hintTxt.font = font;
                hintTxt.text = "Nhấn [ESC] để quay lại trò chơi";
                hintTxt.fontSize = 11;
                hintTxt.color = new Color(0.45f, 0.55f, 0.65f, 0.8f);
                hintTxt.alignment = TextAlignmentOptions.Center;
            }
            else
            {
                RectTransform hr = hintT.GetComponent<RectTransform>();
                hr.anchorMin = new Vector2(0.5f, 0f);
                hr.anchorMax = new Vector2(0.5f, 0f);
                hr.pivot = new Vector2(0.5f, 0f);
                hr.anchoredPosition = new Vector2(0f, 16f);
                hr.sizeDelta = new Vector2(340f, 20f);
                TextMeshProUGUI hintTxt = hintT.GetComponent<TextMeshProUGUI>();
                if (hintTxt != null) hintTxt.fontSize = 11;
            }

            EnsureSettingsModal();
            BindListeners();
        }

        private void CleanUpLegacyButtons(RectTransform panelRect)
        {
            // Vô hiệu hóa hoặc dọn dẹp các nút cũ nếu có trong legacy PausePanel (nút trắng thô sơ)
            for (int i = panelRect.childCount - 1; i >= 0; i--)
            {
                Transform child = panelRect.GetChild(i);
                if (child.name == "Panel_PauseCard" || child.name == "Dim_Background" || child.name == "Modal_Settings")
                    continue;

                // Các nút rời trận hoặc resume cũ kiểu Button truyền thống
                if (child.GetComponent<Button>() != null || child.name.Contains("btn") || child.name.Contains("Btn"))
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        private void EnsureSettingsModal()
        {
            if (settingsModal != null) return;

            // Tìm trong canvas
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                settingsModal = canvas.GetComponentInChildren<LobbySettingsModal>(true);
            }

            if (settingsModal == null && pausePanel != null)
            {
                GameObject modalObj = new GameObject("Modal_Settings", typeof(RectTransform));
                modalObj.transform.SetParent(pausePanel.transform.parent, false);

                // Sub-Canvas để Modal Settings cũng đè lên trên tất cả khi mở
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
            r.anchorMin = new Vector2(0.5f, 1f);
            r.anchorMax = new Vector2(0.5f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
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
