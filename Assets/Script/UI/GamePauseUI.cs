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

        // Khong render bang code - Chi dieu khien cac GameObject da co san tren Hierarchy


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

                // Nếu đang có bất kỳ Popup / Minigame / Quiz / Túi đồ nào đang mở (hoặc vừa đóng cùng frame này),
                // thì nhường phím ESC cho UI đó đóng, TUYỆT ĐỐI không bật Pause Menu!
                if (!isPaused && ShouldBlockPauseMenu())
                {
                    return;
                }

                TogglePause();
            }
        }

        /// <summary>
        /// Kiểm tra xem có UI tương tác / minigame nào trong gameplay đang mở không.
        /// Giúp ESC đóng popup gameplay trước thay vì bật Pause Menu đè lên.
        /// </summary>
        private bool ShouldBlockPauseMenu()
        {
            if (Outbreak.UI.EscapeInputCoordinator.IsPauseBlocked)
                return true;

            // 1. Educational Quiz (Trạm kiến thức hoặc Tablet Sơ Tán)
            if (QuizUIController.BlocksPause)
                return true;

            // 2. Túi đồ Inventory
            if (Outbreak.UI.InventoryUIManager.BlocksPause)
                return true;

            // 3. Bàn chế tạo Crafting
            if (Outbreak.Crafting.CraftingUI.BlocksPause)
                return true;

            // 4. Minigame Bảng Mạch / Dây điện / Trạm điện
            if (Outbreak.CircuitMinigame.CircuitMinigameManager.IsMinigameActive)
                return true;

            // 5. Trạm pha chế hóa chất & Minigame Soi Phim 3 Lớp MG4
            if (Outbreak.Game.ChemicalMixingStation.BlocksPause)
                return true;
            if (Outbreak.UI.FormulaOverlayMinigameUI.BlocksPause)
                return true;

            // 6. Cheat Tool cho Dev
            if (OUTBREAK.Dev.GameCheatTool.IsOpen)
                return true;

            // 7. Chọn kỹ năng Infected
            if (InfectedSkillPickHUD.IsChoosingSkill)
                return true;

            // 8. Máy tính bảng DCA (Screen Space Overlay)
            if (OUTBREAK.DCA.DCATabletScreenController.BlocksPause)
                return true;

            return false;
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
                settingsModal = GetComponentInChildren<LobbySettingsModal>(true);
                if (settingsModal == null)
                    settingsModal = FindFirstObjectByType<LobbySettingsModal>(FindObjectsInactive.Include);
            }

            if (settingsModal != null)
            {
                settingsModal.Open();
            }
        }

        private void OnLeaveMatchClicked()
        {
            Debug.Log("<color=#FF5555>[GamePauseUI] Người chơi bấm 'RỜI TRẬN' -> Thoát về sảnh an toàn...</color>");

            isPaused = false;
            IsGamePaused = false;

            // 1. Chống spam click và cập nhật trạng thái UI
            if (btnLeaveMatch != null)
            {
                btnLeaveMatch.interactable = false;
                var txt = btnLeaveMatch.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.text = "LEAVING MATCH...";
            }
            if (btnResume != null) btnResume.interactable = false;
            if (btnSettings != null) btnSettings.interactable = false;

            // 2. Ẩn menu Pause và giải phóng chuột
            if (pausePanel != null) pausePanel.SetActive(false);
            if (dimBackground != null) dimBackground.SetActive(false);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // 3. Khóa input gameplay và ẩn crosshair
            SetCrosshairVisible(false);
            SetPlayerInputLocked(true);

            // 4. Ngắt kết nối mạng an toàn qua NetworkManager
            if (NetWorkManager.Instance != null)
            {
                NetWorkManager.Instance.LobbySceneName = "Trieu_Lobby_V3";
                NetWorkManager.Instance.Disconnect();
            }
            else
            {
                string targetScene = Application.CanStreamedLevelBeLoaded("Trieu_Lobby_V3") ? "Trieu_Lobby_V3" : "Dat_Lobby";
                OUTBREAK.Game.LoadingScreenManager.LoadSceneAsyncSafe(targetScene);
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
        /// Khong render bang code: Tu dong tim va gan tham chieu den cac GameObject da co san tren Canvas/Scene.
        /// </summary>
        public void EnsureUIStructure()
        {
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas != null)
            {
                parentCanvas.overrideSorting = true;
                parentCanvas.sortingOrder = 999;
                OUTBREAK.UI.UICanvasStandardizer.StandardizeCanvas(parentCanvas);
            }

            // 1. Tim Dim_Background co san tren Canvas
            if (dimBackground == null)
            {
                Transform dimT = transform.Find("Dim_Background");
                if (dimT == null && parentCanvas != null)
                    dimT = parentCanvas.transform.Find("Dim_Background");

                if (dimT != null)
                {
                    dimBackground = dimT.gameObject;
                    Button dimBtn = dimT.GetComponent<Button>();
                    if (dimBtn != null)
                    {
                        dimBtn.onClick.RemoveListener(ResumeGame);
                        dimBtn.onClick.AddListener(ResumeGame);
                    }
                }
            }

            // 2. Tim Panel_PauseMenu (hoac chinh GameObject nay neu script gan truc tiep)
            if (pausePanel == null)
            {
                Transform pT = transform.Find("Panel_PauseMenu");
                if (pT == null && parentCanvas != null)
                    pT = parentCanvas.transform.Find("Panel_PauseMenu");

                if (pT != null)
                    pausePanel = pT.gameObject;
                else
                    pausePanel = gameObject;
            }

            if (pausePanel != null)
            {
                pauseCard = pausePanel.GetComponent<RectTransform>();

                Image cardImg = pausePanel.GetComponent<Image>();

                // 3. Tim cac nut chuc nang tren Panel
                if (btnResume == null)
                {
                    Transform rT = pausePanel.transform.Find("Btn_Resume");
                    if (rT != null) btnResume = rT.GetComponent<Button>();
                }

                if (btnSettings == null)
                {
                    Transform sT = pausePanel.transform.Find("Btn_Settings");
                    if (sT != null) btnSettings = sT.GetComponent<Button>();
                }

                if (btnLeaveMatch == null)
                {
                    Transform lT = pausePanel.transform.Find("Btn_LeaveMatch");
                    if (lT != null) btnLeaveMatch = lT.GetComponent<Button>();
                }
            }

            // 4. Tim Modal_Settings neu co san
            if (settingsModal == null)
            {
                if (parentCanvas != null)
                    settingsModal = parentCanvas.GetComponentInChildren<LobbySettingsModal>(true);
                if (settingsModal == null)
                    settingsModal = FindFirstObjectByType<LobbySettingsModal>(FindObjectsInactive.Include);
            }

            EnsureCanvasGroup();
            BindListeners();
        }
    }
}

