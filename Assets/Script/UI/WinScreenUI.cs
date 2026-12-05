using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using Outbreak.Game;
using OUTBREAK.Game;

namespace Outbreak.UI
{
    /// <summary>Kết quả trận dùng cho màn kết thúc.</summary>
    public enum MatchOutcome : byte
    {
        None = 0,
        ContainmentWin = 1, // Survivor + DCA thắng
        OutbreakWin = 2     // Infected thắng
    }

    /// <summary>
    /// Màn hình kết thúc trận, hiển thị theo MatchOutcome + vai trò của người xem:
    ///   ContainmentWin → Survivor/DCA thấy winPanel, Infected thấy losePanel.
    ///   OutbreakWin    → mọi người thấy infectedVictoryPanel (key art + nhạc + layout thống nhất với SurvivorVictoryScreen),
    ///                    dòng phụ khác nhau tuỳ người xem là Infected hay Survivor/DCA.
    /// Luồng chuẩn: chỉnh sửa trực tiếp trên Prefab Assets/Resources/UI/WinScreen/WinScreenUI.prefab
    /// (tạo bằng menu Outbreak/UI Builders/Build WinScreenUI Prefab) hoặc đặt sẵn trong scene.
    /// </summary>
    public class WinScreenUI : MonoBehaviour
    {
        private const string ResourceFolder = "UI/WinScreen/";
        private const string FontResourcePath = "Fonts/SVN-Avo_Bold_SDF";

        [Header("Panel Root")]
        [SerializeField] private GameObject winPanel;              // Survivor/DCA thắng (góc nhìn Survivor/DCA)
        [SerializeField] private GameObject losePanel;             // Survivor/DCA thắng (góc nhìn Infected)
        [SerializeField] private GameObject infectedVictoryPanel;  // Infected thắng (mọi người)

        [Header("Win Panel Content")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private TextMeshProUGUI countdownText;
        [SerializeField] private Image backgroundOverlay;

        [Header("Lose Panel Content")]
        [SerializeField] private TextMeshProUGUI loseTitleText;
        [SerializeField] private TextMeshProUGUI loseSubtitleText;
        [SerializeField] private TextMeshProUGUI loseCountdownText;

        [Header("Infected Victory Panel Content")]
        [SerializeField] private RawImage infectedBackground;          // Key art toàn màn hình, zoom chậm
        [SerializeField] private Texture infectedBackgroundTexture;    // Để trống → Resources/UI/WinScreen/InfectedVictory_BG
        [Tooltip("Key art hiện tại đã in sẵn chữ 'INFECTED CHIẾN THẮNG' → ẩn tiêu đề TMP. Bỏ tick nếu đổi sang ảnh không chữ.")]
        [SerializeField] private bool infectedBackgroundHasTitle = true;
        [SerializeField] private TextMeshProUGUI infectedTitleText;
        [SerializeField] private GameObject infectedContentContainer;  // Content_Container nửa dưới (giống SurvivorVictoryScreen)
        [SerializeField] private TextMeshProUGUI infectedRoleText;     // Panel_Overview: kết quả theo vai trò
        [SerializeField] private TextMeshProUGUI infectedSubtitleText; // Panel_Overview: lý do + thống kê
        [SerializeField] private TextMeshProUGUI infectedCountdownText;// Panel_Overview: đếm ngược về Lobby
        [SerializeField] private TextMeshProUGUI infectedSummaryText;  // Panel_Debrief: tóm tắt người chơi
        [SerializeField] private TextMeshProUGUI infectedTeamStatusText;// Panel_Debrief: trạng thái phe
        [SerializeField] private TextMeshProUGUI infectedRewardText;   // Panel_Debrief: thưởng / kết quả chiến dịch
        [SerializeField] private Image infectedFadeImage;              // Màn đen phủ lúc mở, mờ dần
        [SerializeField] private RawImage infectedBottomShade;         // Gradient tối tuỳ chọn
        [SerializeField] private CanvasGroup infectedExitGroup;        // CanvasGroup trên Content_Container để fade-in mượt

        [Header("Infected Victory Interactive Buttons & Details")]
        [SerializeField] private Button btnToggleHideUI;
        [SerializeField] private TextMeshProUGUI textToggleHideUI;
        [SerializeField] private Button btnUnhideFloating;
        [SerializeField] private Button btnFooterHideUI;
        [SerializeField] private Button btnMatchDetails;
        [SerializeField] private Button btnCloseDetails;
        [SerializeField] private GameObject panelDetailsPopup;
        [SerializeField] private TextMeshProUGUI textDetailsContent;

        [Header("Toggle Hide UI (Optional Inspector Overrides)")]
        [SerializeField] private string showPanelLabel = "SHOW PANEL [H]";
        [SerializeField] private bool overrideToggleColorsWhenHidden = false;
        [SerializeField] private Color hiddenToggleBgColor = new Color(1f, 0.55f, 0.2f, 0.95f);
        [SerializeField] private Color hiddenToggleTextColor = Color.black;

        [Header("Infected Victory Audio")]
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Mỗi trận chọn ngẫu nhiên 1 bài; chỉnh điểm bắt đầu + âm lượng từng bài trong asset này. " +
                 "Để trống → Resources/UI/WinScreen/InfectedVictoryPlaylist, không có nữa thì lấy mọi AudioClip trong folder.")]
        [SerializeField] private VictoryPlaylist infectedVictoryPlaylist;
        [Tooltip("Âm lượng chung, nhân với âm lượng riêng của từng bài trong playlist.")]
        [SerializeField, Range(0f, 1f)] private float infectedVictoryVolume = 0.6f;
        [Tooltip("Fade-in đầu bài, tránh tiếng 'bụp' khi bắt đầu giữa bài.")]
        [SerializeField] private float musicFadeInSeconds = 0.4f;
        [Tooltip("Thời gian fade-out nhạc trước khi về Lobby.")]
        [SerializeField] private float musicFadeOutSeconds = 1.5f;

        [Header("Isolation")]
        [Tooltip("Ẩn các Canvas khác trong scene map (HUD máu, minimap, nameplate...) để chỉ còn màn kết thúc.")]
        [SerializeField] private bool hideOtherCanvases = true;
        [Tooltip("Tắt tiếng mọi AudioSource khác (tiếng Infected, bước chân, nhạc map...) khi màn kết thúc hiện.")]
        [SerializeField] private bool muteOtherAudio = true;

        [Header("Exit Button")]
        [Tooltip("Nút thoát về Lobby (gán sẵn nếu tự thiết kế; panel dựng runtime tự có nút riêng).")]
        [SerializeField] private Button[] exitButtons;
        [SerializeField] private string exitButtonLabel = "RETURN TO LOBBY";

        [Header("Settings")]
        [Tooltip("Màn Infected thắng: phải cao hơn mọi HUD/menu khác (một số HUD dùng 999).")]
        [SerializeField] private int canvasSortingOrder = 32000;
        [Tooltip("Màn Survivor thắng/thua: để thấp hơn Quiz tổng kết để Quiz hiện đè lên.")]
        [SerializeField] private int containmentSortingOrder = 100;
        [SerializeField] private Color winTitleColor = new Color(0.2f, 1f, 0.2f);
        [SerializeField] private Color loseTitleColor = new Color(1f, 0.2f, 0.2f);
        [SerializeField] private Color infectedAccentColor = new Color(1f, 0.55f, 0.2f); // Cam dung nham như key art

        private Coroutine _countdownCoroutine;
        private Coroutine _animationCoroutine;
        private MatchOutcome _shownResult = MatchOutcome.None;
        private bool _isShowing;
        private bool _isolate;
        private int _requestedTrackIndex = -1;
        private bool _exitRequested;
        private TMP_FontAsset _font;
        private float _musicVolume;
        private float _lobbyDelay;

        private bool _isContentHidden;
        private bool _interactiveButtonsWired;
        private string _initialToggleLabel;
        private Color _initialToggleBgColor;
        private bool _hasInitialToggleBgColor;
        private Color _initialToggleTextColor;
        private bool _hasInitialToggleTextColor;

        /// <summary>Prefab dựng bởi menu Outbreak/UI Builders/Build WinScreenUI Prefab (Assets/Resources/UI/WinScreen/WinScreenUI.prefab).</summary>
        public const string PrefabResourcePath = ResourceFolder + "WinScreenUI";
        private const string PrefabAssetPath = "Assets/Resources/" + PrefabResourcePath + ".prefab";
        private const string BuilderMenuPath = "Outbreak/UI Builders/Build WinScreenUI Prefab";

        /// <summary>
        /// Thứ tự: WinScreenUI có sẵn trong scene → Prefab đã gắn thủ công qua Inspector (SerializeField).
        /// Không dùng Resources.Load theo đường dẫn cứng và không tự AddComponent lúc runtime.
        /// </summary>
        public static WinScreenUI GetOrCreate(WinScreenUI prefabOverride = null)
        {
            var existing = FindFirstObjectByType<WinScreenUI>(FindObjectsInactive.Include);
            if (existing != null) return existing;

            if (prefabOverride != null)
            {
                WinScreenUI instance = Instantiate(prefabOverride);
                instance.name = prefabOverride.name;
                return instance;
            }

            Debug.LogError("[WinScreenUI] Chưa gán 'infectedWinPrefab' trong Inspector của TaskManager và không có instance nào trong Scene!");
            return null;
        }

        /// <summary>
        /// Dựng các panel còn thiếu rồi tắt chúng đi. Menu Editor gọi hàm này để tạo prefab,
        /// sau đó có thể chỉnh vị trí/màu chữ trực tiếp trong prefab.
        /// </summary>
        public void BuildMissingPanels()
        {
            BuildMissingPanels(null);
        }

        /// <summary>
        /// Overload cho Editor builder truyền sẵn font AssetDatabase (không phụ thuộc Resources/Fonts).
        /// </summary>
        public void BuildMissingPanels(TMP_FontAsset editorFont)
        {
            if (editorFont != null) _font = editorFont;
            EnsureCanvas();
            if (winPanel == null)
            {
                winPanel = BuildSimplePanel("WinPanel", out titleText, out subtitleText, out countdownText);
                if (titleText != null) titleText.color = winTitleColor;
            }
            if (losePanel == null)
            {
                losePanel = BuildSimplePanel("LosePanel", out loseTitleText, out loseSubtitleText, out loseCountdownText);
                if (loseTitleText != null) loseTitleText.color = loseTitleColor;
            }
            if (infectedVictoryPanel == null)
            {
                BuildInfectedVictoryPanel();
                if (infectedTitleText != null) infectedTitleText.color = infectedAccentColor;
            }

            if (infectedBackground != null && infectedBackground.texture == null)
                infectedBackground.texture = infectedBackgroundTexture;

            winPanel.SetActive(false);
            losePanel.SetActive(false);
            infectedVictoryPanel.SetActive(false);
        }

        private void Awake()
        {
            WireInteractiveButtonsOnce();

            // Object tắt sẵn trong scene → Awake chạy lần đầu ngay trong Show(); không được tự tắt lại.
            if (_isShowing) return;
            gameObject.SetActive(false);
            if (winPanel != null) winPanel.SetActive(false);
            if (losePanel != null) losePanel.SetActive(false);
            if (infectedVictoryPanel != null) infectedVictoryPanel.SetActive(false);
        }

        private void WireInteractiveButtonsOnce()
        {
            if (_interactiveButtonsWired) return;
            _interactiveButtonsWired = true;

            // Lưu lại cấu hình Inspector gốc của nút Ẩn/Hiện để không ghi đè chỉnh sửa thủ công
            if (textToggleHideUI != null)
            {
                _initialToggleLabel = textToggleHideUI.text;
                _initialToggleTextColor = textToggleHideUI.color;
                _hasInitialToggleTextColor = true;
            }
            if (btnToggleHideUI != null)
            {
                var img = btnToggleHideUI.GetComponent<Image>();
                if (img != null)
                {
                    _initialToggleBgColor = img.color;
                    _hasInitialToggleBgColor = true;
                }
            }

            if (btnToggleHideUI != null)
                btnToggleHideUI.onClick.AddListener(OnClickToggleHideUI);

            if (btnUnhideFloating != null)
                btnUnhideFloating.onClick.AddListener(OnClickToggleHideUI);

            if (btnFooterHideUI != null)
                btnFooterHideUI.onClick.AddListener(OnClickToggleHideUI);

            if (btnMatchDetails != null)
                btnMatchDetails.onClick.AddListener(OnClickToggleDetails);

            if (btnCloseDetails != null)
                btnCloseDetails.onClick.AddListener(OnClickToggleDetails);

            // Cho phép nhấp vào hình nền để hiện lại bảng nếu đang ẩn (giống SurvivorVictoryUI)
            if (infectedBackground != null)
            {
                infectedBackground.raycastTarget = true;
                var artBtn = infectedBackground.GetComponent<Button>();
                if (artBtn == null) artBtn = infectedBackground.gameObject.AddComponent<Button>();
                artBtn.transition = Selectable.Transition.None;
                artBtn.onClick.AddListener(() =>
                {
                    if (_isContentHidden)
                    {
                        OnClickToggleHideUI();
                    }
                });
            }

            if (panelDetailsPopup != null)
                panelDetailsPopup.SetActive(false);

            if (btnUnhideFloating != null)
                btnUnhideFloating.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_isShowing || infectedVictoryPanel == null || !infectedVictoryPanel.activeInHierarchy)
                return;

            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;

            // Phím H: Ẩn / Hiện Bảng thông tin (giống SurvivorVictoryUI)
            if (kb.hKey.wasPressedThisFrame)
            {
                OnClickToggleHideUI();
            }
            // Phím Space hoặc ESC: Nếu đang ẩn bảng thì bấm để hiện lại ngay
            else if (_isContentHidden && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
            {
                OnClickToggleHideUI();
            }
        }

        /// <summary>API cũ: true = Survivor/DCA thắng, false = Infected thắng.</summary>
        public void Show(bool survivorWin) => Show(survivorWin, null);

        /// <summary>API cũ kèm subtitle.</summary>
        public void Show(bool survivorWin, string subtitle)
        {
            if (survivorWin)
            {
                var victoryUI = SurvivorVictoryUI.EnsureInstance();
                if (victoryUI != null)
                {
                    int padIdx = TaskManager.Instance != null ? TaskManager.Instance.SelectedHelipadIndex : 0;
                    float elapsed = TaskManager.Instance != null ? TaskManager.Instance.ElapsedTime : 0f;
                    victoryUI.ShowVictory(padIdx, elapsed);
                    return;
                }
            }

            Show(survivorWin ? MatchOutcome.ContainmentWin : MatchOutcome.OutbreakWin, subtitle);
        }

        /// <summary>Hiện kết quả, tự xác định người xem là Infected hay không.</summary>
        public void Show(MatchOutcome result, string subtitle = null, float lobbyDelay = 0f, int victoryTrackIndex = -1)
        {
            PlayerState local = PlayerState.FindLocalPlayer();
            bool localIsInfected = local != null && local.IsInfected;
            Show(result, localIsInfected, subtitle, lobbyDelay, victoryTrackIndex);
        }

        /// <param name="lobbyDelay">Số giây tới khi Host đưa cả phòng về Lobby (khớp với bên gọi ReturnAllToLobby).
        /// ≤ 0 → không đếm ngược (luồng hiện tại tự xử lý tiếp, ví dụ Quiz tổng kết).</param>
        /// <param name="victoryTrackIndex">Bài nhạc thắng do Host chọn (ChooseVictoryTrackIndex) để mọi máy phát cùng 1 bài.
        /// &lt; 0 → máy này tự chọn ngẫu nhiên.</param>
        public void Show(MatchOutcome result, bool localIsInfected, string subtitle, float lobbyDelay = 0f, int victoryTrackIndex = -1)
        {
            if (result == MatchOutcome.None) return;
            // Gọi trùng (local + RPC) cùng kết quả → bỏ qua.
            if (_isShowing && _shownResult == result) return;
            _shownResult = result;
            _shownLocalIsInfected = localIsInfected;
            _shownSubtitle = subtitle;
            _isShowing = true;
            _requestedTrackIndex = victoryTrackIndex;
            // Chỉ màn Infected thắng mới chiếm toàn bộ màn hình/loa; màn Survivor thắng phải nhường chỗ cho Quiz tổng kết.
            _isolate = result == MatchOutcome.OutbreakWin;

            float delay = lobbyDelay;

            gameObject.SetActive(true);
            WireInteractiveButtonsOnce();
            EnsureCanvas();
            ApplyCanvasSortingOrder();
            EnsureEventSystem();
            StopRunning();
            ReleaseCursor();
            if (_isolate) IsolateScreen();

            if (result == MatchOutcome.OutbreakWin)
                ShowInfectedVictory(localIsInfected, subtitle, delay);
            else if (localIsInfected)
                ShowLose(subtitle, delay);
            else
                ShowWin(subtitle, delay);

            WireExitButtons();
        }

        // Controller của nhân vật có thể khoá chuột lại mỗi frame → giữ chuột tự do để bấm nút Exit.
        private void LateUpdate()
        {
            if (!_isShowing || !_isolate) return;
            ReleaseCursor();

            _isolationTimer -= Time.unscaledDeltaTime;
            if (_isolationTimer > 0f) return;
            _isolationTimer = IsolationScanInterval;
            IsolateScreen();
        }

        private static void ReleaseCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>
        /// Infected thắng: nâng lên trên mọi HUD (một số HUD dùng 999).
        /// Survivor thắng: để thấp (containmentSortingOrder) để Quiz tổng kết hiện đè lên được.
        /// </summary>
        private void ApplyCanvasSortingOrder()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            canvas = canvas.rootCanvas;
            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                canvas.sortingOrder = _isolate ? canvasSortingOrder : containmentSortingOrder;
        }

        // ── Interactive Buttons (Hide Panel / Match Details / Exit) ───────

        public void OnClickToggleDetails()
        {
            if (panelDetailsPopup != null)
            {
                panelDetailsPopup.SetActive(!panelDetailsPopup.activeSelf);
            }
        }

        public void OnClickToggleHideUI()
        {
            _isContentHidden = !_isContentHidden;

            if (infectedContentContainer != null)
            {
                infectedContentContainer.SetActive(!_isContentHidden);
            }

            if (panelDetailsPopup != null && _isContentHidden)
            {
                panelDetailsPopup.SetActive(false);
            }

            UpdateToggleHideVisuals();
        }

        private void UpdateToggleHideVisuals()
        {
            if (textToggleHideUI != null)
            {
                string defaultLabel = !string.IsNullOrEmpty(_initialToggleLabel) ? _initialToggleLabel : "HIDE PANEL [H]";
                string hiddenLabel = !string.IsNullOrEmpty(showPanelLabel) ? showPanelLabel : "SHOW PANEL [H]";
                textToggleHideUI.text = _isContentHidden ? hiddenLabel : defaultLabel;
            }

            if (overrideToggleColorsWhenHidden)
            {
                if (btnToggleHideUI != null && _hasInitialToggleBgColor)
                {
                    var img = btnToggleHideUI.GetComponent<Image>();
                    if (img != null)
                    {
                        img.color = _isContentHidden ? hiddenToggleBgColor : _initialToggleBgColor;
                    }
                }

                if (textToggleHideUI != null && _hasInitialToggleTextColor)
                {
                    textToggleHideUI.color = _isContentHidden ? hiddenToggleTextColor : _initialToggleTextColor;
                }
            }

            if (btnUnhideFloating != null)
            {
                btnUnhideFloating.gameObject.SetActive(_isContentHidden);
            }
        }

        private void WireExitButtons()
        {
            if (exitButtons != null)
                foreach (Button b in exitButtons) HookExit(b);
        }

        private void HookExit(Button button)
        {
            if (button == null) return;
            button.onClick.RemoveListener(OnExitClicked);
            button.onClick.AddListener(OnExitClicked);
            button.interactable = !_exitRequested;
        }

        /// <summary>Host: đưa cả phòng về Lobby ngay. Client: rời phòng, về Lobby một mình.</summary>
        public void OnExitClicked()
        {
            if (_exitRequested) return;
            _exitRequested = true;
            WireExitButtons(); // khoá nút, chống bấm 2 lần

            NetWorkManager net = NetWorkManager.Instance;
            if (net == null || net.runner == null)
            {
                Debug.LogWarning("[WinScreenUI] Không có NetWorkManager/runner — không thể thoát về Lobby.");
                _exitRequested = false;
                WireExitButtons();
                return;
            }

            if (audioSource != null) audioSource.Stop();

            if (net.runner.IsServer)
                net.ReturnAllToLobby();
            else
                net.Disconnect();
        }

        private static void EnsureEventSystem()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null) return;
            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() != null) return;

            new GameObject("EventSystem (WinScreen)",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }

        private void ShowWin(string subtitle, float delay)
        {
            if (winPanel == null)
            {
                Debug.LogError(
                    $"[WinScreenUI] 'winPanel' is not assigned on '{name}'. " +
                    $"Assign it in Prefab '{PrefabAssetPath}' or rebuild via '{BuilderMenuPath}'.");
                return;
            }
            SetOnlyActive(winPanel);

            MatchSummarySnapshot snapshot = ResolveMatchSummarySnapshot();

            if (titleText != null)
                titleText.text = "VICTORY!";
            if (subtitleText != null)
                subtitleText.text = BuildContainmentSubtitle(
                    subtitle,
                    "All objectives completed! Survivors and DCA win!",
                    snapshot);

            _countdownCoroutine = StartCoroutine(CountdownCoroutine(countdownText, delay));
        }

        private void ShowLose(string subtitle, float delay)
        {
            if (losePanel == null)
            {
                Debug.LogError(
                    $"[WinScreenUI] 'losePanel' is not assigned on '{name}'. " +
                    $"Assign it in Prefab '{PrefabAssetPath}' or rebuild via '{BuilderMenuPath}'.");
                return;
            }
            SetOnlyActive(losePanel);

            MatchSummarySnapshot snapshot = ResolveMatchSummarySnapshot();

            if (loseTitleText != null)
                loseTitleText.text = "DEFEAT!";
            if (loseSubtitleText != null)
                loseSubtitleText.text = BuildContainmentSubtitle(
                    subtitle,
                    "The Vaccine was synthesized. The Infected have been contained.",
                    snapshot);

            _countdownCoroutine = StartCoroutine(CountdownCoroutine(loseCountdownText, delay));
        }

        private void ShowInfectedVictory(bool localIsInfected, string subtitle, float delay)
        {
            if (infectedVictoryPanel == null)
            {
                Debug.LogError(
                    $"[WinScreenUI] 'infectedVictoryPanel' is not assigned on '{name}'. " +
                    $"Assign it in Prefab '{PrefabAssetPath}' or rebuild via '{BuilderMenuPath}'.");
                return;
            }
            SetOnlyActive(infectedVictoryPanel);

            _isContentHidden = false;
            if (infectedContentContainer != null) infectedContentContainer.SetActive(true);
            if (panelDetailsPopup != null) panelDetailsPopup.SetActive(false);
            UpdateToggleHideVisuals();

            if (infectedBackground != null && infectedBackground.texture == null)
                infectedBackground.texture = infectedBackgroundTexture != null
                    ? infectedBackgroundTexture
                    : Resources.Load<Texture2D>(ResourceFolder + "InfectedVictory_BG");

            if (infectedBottomShade != null && infectedBottomShade.texture == null)
            {
                infectedBottomShade.texture = CreateVerticalGradient(0.7f, 0f);
                infectedBottomShade.color = Color.white;
            }

            if (infectedTitleText != null)
            {
                infectedTitleText.gameObject.SetActive(!infectedBackgroundHasTitle);
                infectedTitleText.text = "INFECTED VICTORY";
            }

            string reasonText = string.IsNullOrEmpty(subtitle)
                ? "The infection has overrun the facility.\nSurvivors and DCA are defeated."
                : subtitle;

            if (infectedRoleText != null)
            {
                infectedRoleText.text = localIsInfected
                    ? "OUTBREAK VICTORY — YOUR TEAM WINS!"
                    : "DEFEAT — THE FACILITY HAS FALLEN";
                infectedRoleText.color = localIsInfected ? infectedAccentColor : loseTitleColor;
            }

            if (infectedSubtitleText != null)
                infectedSubtitleText.text = reasonText;

            MatchSummarySnapshot snapshot = ResolveMatchSummarySnapshot();
            PopulateInfectedDebrief(localIsInfected, reasonText, snapshot);

            _lobbyDelay = delay;
            PlayInfectedVictoryMusic();
            _animationCoroutine = StartCoroutine(InfectedVictoryAnimation(delay));
            _countdownCoroutine = StartCoroutine(CountdownCoroutine(infectedCountdownText, delay));
        }

        private static MatchSummarySnapshot ResolveMatchSummarySnapshot()
        {
            return MatchStatsTracker.LatestSnapshot ?? MatchStatsTracker.Instance?.BuildSummarySnapshot(
                TaskManager.Instance != null ? TaskManager.Instance.CompletedTasks : 0,
                TaskManager.Instance != null ? TaskManager.Instance.TotalTasks : 0);
        }

        private static string BuildContainmentSubtitle(string subtitle, string defaultHeadline, MatchSummarySnapshot snapshot)
        {
            string headline = string.IsNullOrEmpty(subtitle) ? defaultHeadline : subtitle;
            if (snapshot == null)
                return headline;

            string teamStatus = MatchSummaryFormatter.FormatTeamStatus(snapshot);
            string duration = MatchSummaryFormatter.FormatDuration(snapshot.DurationSeconds);
            string mvp = MatchSummaryFormatter.FormatMvpLine(snapshot);
            return $"{headline}\n{teamStatus}\nDuration: {duration}  |  {mvp}";
        }

        private void PopulateInfectedDebrief(bool localIsInfected, string reasonText, MatchSummarySnapshot snapshot)
        {
            string localUsername = OUTBREAK.PlayerProfileManager.GetNickname();

            if (snapshot != null)
            {
                if (infectedTeamStatusText != null)
                    infectedTeamStatusText.text = MatchSummaryFormatter.FormatTeamStatus(snapshot);

                if (infectedSummaryText != null)
                    infectedSummaryText.text = MatchSummaryFormatter.FormatLocalPlayerSummary(snapshot, localUsername, didLocalPlayerWin: localIsInfected);

                if (infectedRewardText != null)
                    infectedRewardText.text = $"Duration: {MatchSummaryFormatter.FormatDuration(snapshot.DurationSeconds)}  |  {MatchSummaryFormatter.FormatMvpLine(snapshot)}";

                if (textDetailsContent != null)
                    textDetailsContent.text = MatchSummaryFormatter.FormatMatchDetails(snapshot, "OUTBREAK VICTORY");

                return;
            }

            PopulateInfectedDebriefFallback(localIsInfected, localUsername, reasonText);
        }

        private void PopulateInfectedDebriefFallback(bool localIsInfected, string localUsername, string reasonText)
        {
            string localRole = ResolveLocalRoleFallback(localIsInfected);
            int elapsedSeconds = TaskManager.Instance != null ? Mathf.FloorToInt(TaskManager.Instance.ElapsedTime) : 0;
            string duration = MatchSummaryFormatter.FormatDuration(elapsedSeconds);

            if (infectedSummaryText != null)
                infectedSummaryText.text = $"Role: {localRole}  |  Player: {localUsername}";

            if (infectedTeamStatusText != null)
                infectedTeamStatusText.text = localIsInfected
                    ? "Faction Result: Infected Dominance"
                    : "Faction Result: Bio-Containment Breach";

            if (infectedRewardText != null)
                infectedRewardText.text = $"Duration: {duration}  |  MVP: None";

            if (textDetailsContent != null)
            {
                textDetailsContent.text =
                    $"Outcome: OUTBREAK VICTORY\n" +
                    $"Duration: {duration}\n" +
                    $"Your Role: {localRole} ({localUsername})\n" +
                    $"Summary: {reasonText}";
            }
        }

        private static string ResolveLocalRoleFallback(bool localIsInfected)
        {
            PlayerState localPlayer = PlayerState.FindLocalPlayer();
            if (localPlayer != null)
            {
                if (localPlayer.IsInfected) return "Infected";
                if (localPlayer.IsDCA) return "DCA";
                return "Survivor";
            }

            return localIsInfected ? "Infected" : "Survivor";
        }

        private void PlayInfectedVictoryMusic()
        {
            List<VictoryPlaylist.Track> tracks = LoadVictoryTracks(infectedVictoryPlaylist);
            int index = IsPlayable(tracks, _requestedTrackIndex) ? _requestedTrackIndex : PickVictoryTrackIndex(tracks);
            if (index < 0) return;
            VictoryPlaylist.Track track = tracks[index];
            AudioClip clip = track.clip;

            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.Stop(); // 1 trận chỉ 1 bài
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f; // 2D
            audioSource.ignoreListenerPause = true;
            audioSource.clip = clip;
            _musicVolume = infectedVictoryVolume * track.volume;
            audioSource.volume = musicFadeInSeconds > 0f ? 0f : _musicVolume; // InfectedVictoryAnimation fade-in
            audioSource.time = Mathf.Clamp(track.startAtSeconds, 0f, Mathf.Max(0f, clip.length - 0.1f));
            audioSource.Play();

            if (clip.length - audioSource.time < _lobbyDelay)
                Debug.LogWarning($"[WinScreenUI] '{clip.name}' bắt đầu ở {track.startAtSeconds:0.#}s chỉ còn " +
                                 $"{clip.length - audioSource.time:0.#}s nhạc, ngắn hơn {_lobbyDelay:0.#}s chờ về Lobby → sẽ có khoảng lặng.");
        }

        /// <summary>
        /// Host gọi đúng 1 lần khi Infected thắng, đồng bộ kết quả qua mạng → mọi máy phát cùng 1 bài.
        /// (Nếu mỗi máy tự random, test nhiều bản game trên 1 PC sẽ nghe nhiều bài chồng lên nhau.)
        /// </summary>
        public static int ChooseVictoryTrackIndex()
        {
            var playlist = Resources.Load<VictoryPlaylist>(ResourceFolder + "InfectedVictoryPlaylist");
            return PickVictoryTrackIndex(LoadVictoryTracks(playlist));
        }

        private static List<VictoryPlaylist.Track> LoadVictoryTracks(VictoryPlaylist playlist)
        {
            if (playlist == null)
                playlist = Resources.Load<VictoryPlaylist>(ResourceFolder + "InfectedVictoryPlaylist");
            if (playlist != null && playlist.tracks.Count > 0)
                return playlist.tracks;

            // Không có playlist → mọi AudioClip trong Resources/UI/WinScreen, phát từ đầu bài.
            var tracks = new List<VictoryPlaylist.Track>();
            foreach (AudioClip c in Resources.LoadAll<AudioClip>(ResourceFolder.TrimEnd('/')))
                tracks.Add(new VictoryPlaylist.Track { clip = c });
            return tracks;
        }

        private static bool IsPlayable(List<VictoryPlaylist.Track> tracks, int index) =>
            index >= 0 && index < tracks.Count && tracks[index] != null && tracks[index].clip != null;

        // Nhớ bài vừa phát (qua các trận trong cùng phiên chơi) để không lặp lại 2 lần liên tiếp.
        private static int _lastVictoryTrackIndex = -1;

        private static int PickVictoryTrackIndex(List<VictoryPlaylist.Track> tracks)
        {
            var valid = new List<int>();
            for (int i = 0; i < tracks.Count; i++)
                if (IsPlayable(tracks, i)) valid.Add(i);
            if (valid.Count == 0) return -1;
            if (valid.Count > 1) valid.Remove(_lastVictoryTrackIndex);

            _lastVictoryTrackIndex = valid[Random.Range(0, valid.Count)];
            return _lastVictoryTrackIndex;
        }

        // ── Isolation: chỉ còn màn kết thúc trên màn hình và trong loa ────

        private const float IsolationScanInterval = 0.25f;
        private readonly List<Canvas> _hiddenCanvases = new List<Canvas>();
        private readonly List<AudioSource> _mutedSources = new List<AudioSource>();
        private float _isolationTimer;

        /// <summary>
        /// Quét lại định kỳ (LateUpdate) vì HUD / tiếng Infected có thể bật lên sau khi màn kết thúc đã hiện.
        /// Bỏ qua object DontDestroyOnLoad (màn loading, NetworkManager...) để không làm hỏng lúc chuyển scene.
        /// </summary>
        private void IsolateScreen()
        {
            Canvas ownCanvas = GetComponentInParent<Canvas>();
            Canvas ownRoot = ownCanvas != null ? ownCanvas.rootCanvas : null;

            if (hideOtherCanvases)
            {
                foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    if (c == null || !c.enabled || !c.isRootCanvas || c == ownRoot) continue;
                    if (IsDontDestroyOnLoad(c.gameObject)) continue;
                    c.enabled = false;
                    _hiddenCanvases.Add(c);
                }
            }

            if (muteOtherAudio)
            {
                foreach (AudioSource src in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                {
                    if (src == null || src == audioSource || src.mute) continue;
                    if (IsDontDestroyOnLoad(src.gameObject)) continue;
                    src.mute = true;
                    _mutedSources.Add(src);
                }
            }
        }

        private static bool IsDontDestroyOnLoad(GameObject go) => go.scene.name == "DontDestroyOnLoad";

        private void RestoreIsolation()
        {
            foreach (Canvas c in _hiddenCanvases)
                if (c != null) c.enabled = true;
            foreach (AudioSource src in _mutedSources)
                if (src != null) src.mute = false;
            _hiddenCanvases.Clear();
            _mutedSources.Clear();
        }

        /// <summary>
        /// Smooth fade-in (0.6s giống SurvivorVictoryUI) + key art zoom chậm 1.05 → 1.0 + music fade-in/out.
        /// </summary>
        private IEnumerator InfectedVictoryAnimation(float lobbyDelay)
        {
            RectTransform bgRect = infectedBackground != null ? infectedBackground.rectTransform : null;
            const float zoomDuration = 8f;
            const float fadeInDuration = 0.6f;

            SetAlpha(infectedFadeImage, 1f);
            if (infectedExitGroup != null) infectedExitGroup.alpha = 0f;

            float fadeOutStart = lobbyDelay > 0f ? Mathf.Max(0f, lobbyDelay - musicFadeOutSeconds) : float.PositiveInfinity;
            float end = Mathf.Max(lobbyDelay, zoomDuration);

            for (float t = 0f; t < end; t += Time.unscaledDeltaTime)
            {
                if (bgRect != null)
                    bgRect.localScale = Vector3.one * Mathf.Lerp(1.05f, 1f, EaseOutCubic(t / zoomDuration));

                float fadeK = Mathf.Clamp01(t / fadeInDuration);
                SetAlpha(infectedFadeImage, 1f - fadeK);
                if (infectedExitGroup != null) infectedExitGroup.alpha = fadeK;

                if (audioSource != null && audioSource.isPlaying)
                {
                    float fadeIn = musicFadeInSeconds > 0f ? Mathf.Clamp01(t / musicFadeInSeconds) : 1f;
                    float fadeOut = (musicFadeOutSeconds > 0f && lobbyDelay > 0f)
                        ? 1f - Mathf.Clamp01((t - fadeOutStart) / musicFadeOutSeconds)
                        : 1f;
                    audioSource.volume = _musicVolume * fadeIn * fadeOut;
                }

                yield return null;
            }

            SetAlpha(infectedFadeImage, 0f);
            if (infectedExitGroup != null) infectedExitGroup.alpha = 1f;
        }

        private IEnumerator CountdownCoroutine(TextMeshProUGUI countdownLabel, float duration)
        {
            if (duration <= 0f)
            {
                if (countdownLabel != null) countdownLabel.text = string.Empty;
                yield break;
            }

            float remaining = duration;
            while (remaining > 0f)
            {
                if (countdownLabel != null)
                    countdownLabel.text = $"RETURNING TO LOBBY IN: {Mathf.CeilToInt(remaining)}s";

                yield return new WaitForSecondsRealtime(1f);
                remaining -= 1f;
            }

            if (countdownLabel != null)
                countdownLabel.text = "LOADING LOBBY...";
        }

        // ── Prefab / Editor UI building (cấu trúc đồng nhất với SurvivorVictoryScreen) ──

        private void EnsureCanvas()
        {
            if (GetComponentInParent<Canvas>() != null) return;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = canvasSortingOrder;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();
        }

        private GameObject BuildSimplePanel(string panelName, out TextMeshProUGUI title, out TextMeshProUGUI subtitle, out TextMeshProUGUI countdown)
        {
            GameObject panel = CreateRect(panelName, transform).gameObject;
            var overlay = panel.AddComponent<Image>();
            overlay.color = new Color(0f, 0f, 0f, 0.82f);

            title = CreateText("Title", panel.transform, 110f, new Vector2(0.1f, 0.55f), new Vector2(0.9f, 0.75f));
            subtitle = CreateText("Subtitle", panel.transform, 36f, new Vector2(0.15f, 0.25f), new Vector2(0.85f, 0.55f));
            countdown = CreateText("Countdown", panel.transform, 28f, new Vector2(0.3f, 0.08f), new Vector2(0.7f, 0.15f));
            countdown.color = new Color(1f, 1f, 1f, 0.7f);
            var exitBtn = CreateStyledButton("Btn_ReturnLobby", panel.transform, exitButtonLabel,
                new Color(0.16f, 0.08f, 0.06f, 0.90f), Color.white,
                new Vector2(0.40f, 0.16f), new Vector2(0.60f, 0.23f), out _);
            AddExitButton(exitBtn);
            return panel;
        }

        private void BuildInfectedVictoryPanel()
        {
            Color accent = infectedAccentColor;
            Color darkBg = new Color(0.10f, 0.04f, 0.03f, 0.88f);
            Color secondaryBtnBg = new Color(0.22f, 0.10f, 0.08f, 0.90f);
            Color subtleBtnBg = new Color(0.18f, 0.09f, 0.08f, 0.75f);

            RectTransform panel = CreateRect("InfectedVictoryPanel", transform);
            infectedVictoryPanel = panel.gameObject;
            panel.gameObject.AddComponent<RectMask2D>(); // Cắt phần ảnh tràn khi zoom
            var letterbox = panel.gameObject.AddComponent<Image>();
            letterbox.color = Color.black;

            // 1. Full-screen Background Art (giống SurvivorVictoryScreen)
            RectTransform bg = CreateRect("Background_Art", panel);
            infectedBackground = bg.gameObject.AddComponent<RawImage>();
            infectedBackground.raycastTarget = true;
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 1344f / 768f;

            // Tiêu đề tuỳ chọn (ẩn mặc định vì key art đã có sẵn chữ)
            infectedTitleText = CreateText("Title", panel, 110f, new Vector2(0.05f, 0.74f), new Vector2(0.95f, 0.94f));
            infectedTitleText.characterSpacing = 6f;
            infectedTitleText.gameObject.SetActive(!infectedBackgroundHasTitle);

            // 2. Nút Cố Định Ẩn/Hiện Bảng ở góc trên phải (giống SurvivorVictoryScreen: 0.80..0.97, 0.92..0.97)
            btnToggleHideUI = CreateStyledButton(
                "Btn_ToggleHideUI_TopRight", panel, "HIDE PANEL [H]",
                new Color(0.16f, 0.07f, 0.05f, 0.88f), accent,
                new Vector2(0.80f, 0.92f), new Vector2(0.97f, 0.97f), out textToggleHideUI);

            // 3. Nút Nổi Hình Viên Thuốc ở giữa dưới khi bảng đang ẩn (giống SurvivorVictoryScreen: 0.26..0.74, 0.04..0.10)
            btnUnhideFloating = CreateStyledButton(
                "Btn_UnhideFloating", panel, "CLICK HERE OR PRESS [H] TO SHOW PANEL",
                new Color(accent.r, accent.g, accent.b, 0.95f), Color.black,
                new Vector2(0.26f, 0.04f), new Vector2(0.74f, 0.10f), out _);
            btnUnhideFloating.gameObject.SetActive(false);

            // 4. Content Container ở nửa dưới màn hình (giống SurvivorVictoryScreen: 0.04..0.96, 0.04..0.44)
            RectTransform contentRect = CreateRect("Content_Container", panel);
            contentRect.anchorMin = new Vector2(0.04f, 0.04f);
            contentRect.anchorMax = new Vector2(0.96f, 0.44f);
            infectedContentContainer = contentRect.gameObject;

            var contentBg = infectedContentContainer.AddComponent<Image>();
            contentBg.color = darkBg;
            var contentOutline = infectedContentContainer.AddComponent<Outline>();
            contentOutline.effectColor = new Color(accent.r, accent.g, accent.b, 0.45f);
            contentOutline.effectDistance = new Vector2(1.5f, -1.5f);
            infectedExitGroup = infectedContentContainer.AddComponent<CanvasGroup>();

            // 5. Cột 1: Panel_Overview (0.03..0.48, 0.28..0.94)
            RectTransform ovRect = CreateRect("Panel_Overview", contentRect);
            ovRect.anchorMin = new Vector2(0.03f, 0.28f);
            ovRect.anchorMax = new Vector2(0.48f, 0.94f);

            infectedRoleText = CreatePanelText("Text_RoleResult", ovRect,
                "OUTBREAK VICTORY — YOUR TEAM WINS!", 18f, FontStyles.Bold, accent,
                new Vector2(0f, 0.72f), new Vector2(1f, 1f));

            infectedSubtitleText = CreatePanelText("Text_Subtitle", ovRect,
                "The infection has overrun the facility...\nSurvivors and DCA are defeated!", 15f, FontStyles.Normal, Color.white,
                new Vector2(0f, 0.26f), new Vector2(1f, 0.72f));

            infectedCountdownText = CreatePanelText("Text_Countdown", ovRect,
                "RETURNING TO LOBBY...", 15f, FontStyles.Bold, new Color(1f, 0.85f, 0.25f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0.26f));

            // 6. Cột 2: Panel_Debrief (0.52..0.97, 0.28..0.94)
            RectTransform dbRect = CreateRect("Panel_Debrief", contentRect);
            dbRect.anchorMin = new Vector2(0.52f, 0.28f);
            dbRect.anchorMax = new Vector2(0.97f, 0.94f);

            infectedSummaryText = CreatePanelText("Text_PlayerSummary", dbRect,
                "• <b>[Infected]</b> Player - Outbreak Complete\n• <b>Status:</b> Containment breached across the Bio-Lab.", 15f, FontStyles.Normal, Color.white,
                new Vector2(0f, 0.50f), new Vector2(1f, 1f));

            infectedTeamStatusText = CreatePanelText("Text_TeamStatus", dbRect,
                "FACTION RESULT: <b>INFECTED DOMINANCE</b>", 16f, FontStyles.Bold, new Color(1f, 0.85f, 0.15f, 1f),
                new Vector2(0f, 0.25f), new Vector2(1f, 0.50f));

            infectedRewardText = CreatePanelText("Text_Reward", dbRect,
                "OUTCOME: TOTAL OUTBREAK — EVACUATION DENIED", 15f, FontStyles.Bold, accent,
                new Vector2(0f, 0f), new Vector2(1f, 0.25f));

            // 7. Thanh đáy nút bấm: Footer_Buttons (0.03..0.97, 0.04..0.24)
            RectTransform footerRect = CreateRect("Footer_Buttons", contentRect);
            footerRect.anchorMin = new Vector2(0.03f, 0.04f);
            footerRect.anchorMax = new Vector2(0.97f, 0.24f);

            CreatePanelText("Text_ProjectBranding", footerRect,
                "OUTBREAK · SU26SE490 · BIO-CONTAINMENT BREACH", 13f, FontStyles.Normal, new Color(0.8f, 0.65f, 0.6f, 0.85f),
                new Vector2(0f, 0f), new Vector2(0.38f, 1f));

            btnFooterHideUI = CreateStyledButton("Btn_FooterHideUI", footerRect, "HIDE PANEL",
                subtleBtnBg, new Color(0.9f, 0.85f, 0.82f, 0.95f),
                new Vector2(0.42f, 0.08f), new Vector2(0.56f, 0.92f), out _);

            btnMatchDetails = CreateStyledButton("Btn_MatchDetails", footerRect, "MATCH DETAILS",
                secondaryBtnBg, Color.white,
                new Vector2(0.58f, 0.08f), new Vector2(0.76f, 0.92f), out _);

            Button btnReturn = CreateStyledButton("Btn_ReturnLobby", footerRect, exitButtonLabel,
                new Color(accent.r, accent.g, accent.b, 0.95f), Color.black,
                new Vector2(0.78f, 0.08f), new Vector2(0.99f, 0.92f), out _);
            AddExitButton(btnReturn);

            // 8. Popup Chi tiết: Panel_DetailsPopup (0.25..0.75, 0.25..0.75)
            RectTransform popupRect = CreateRect("Panel_DetailsPopup", panel);
            popupRect.anchorMin = new Vector2(0.25f, 0.25f);
            popupRect.anchorMax = new Vector2(0.75f, 0.75f);
            panelDetailsPopup = popupRect.gameObject;

            var popupBg = panelDetailsPopup.AddComponent<Image>();
            popupBg.color = new Color(0.10f, 0.04f, 0.03f, 0.96f);
            var popupOutline = panelDetailsPopup.AddComponent<Outline>();
            popupOutline.effectColor = new Color(accent.r, accent.g, accent.b, 0.85f);
            popupOutline.effectDistance = new Vector2(2f, -2f);

            textDetailsContent = CreatePanelText("Text_DetailsContent", popupRect,
                "MATCH DEBRIEF", 15f, FontStyles.Normal, Color.white,
                new Vector2(0.08f, 0.18f), new Vector2(0.92f, 0.92f));

            btnCloseDetails = CreateStyledButton("Btn_CloseDetails", popupRect, "CLOSE",
                new Color(0.8f, 0.2f, 0.2f, 0.95f), Color.white,
                new Vector2(0.38f, 0.04f), new Vector2(0.62f, 0.15f), out _);
            panelDetailsPopup.SetActive(false);

            // 9. FadeFromBlack overlay (mờ dần khi hiện màn hình)
            RectTransform fade = CreateRect("FadeFromBlack", panel);
            infectedFadeImage = fade.gameObject.AddComponent<Image>();
            infectedFadeImage.color = Color.black;
            infectedFadeImage.raycastTarget = false;
        }

        private void AddExitButton(Button button)
        {
            if (button == null) return;
            var list = new List<Button>(exitButtons ?? new Button[0]);
            if (!list.Contains(button)) list.Add(button);
            exitButtons = list.ToArray();
        }

        private Button CreateStyledButton(
            string objectName, Transform parent, string labelText,
            Color bgColor, Color textColor,
            Vector2 anchorMin, Vector2 anchorMax,
            out TextMeshProUGUI labelOut)
        {
            RectTransform rect = CreateRect(objectName, parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;

            var img = rect.gameObject.AddComponent<Image>();
            img.color = bgColor;

            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(bgColor.r * 1.2f, bgColor.g * 1.2f, bgColor.b * 1.2f, 0.9f);
            outline.effectDistance = new Vector2(1f, -1f);

            var btn = rect.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock colors = btn.colors;
            colors.highlightedColor = new Color(Mathf.Min(1f, bgColor.r * 1.15f), Mathf.Min(1f, bgColor.g * 1.15f), Mathf.Min(1f, bgColor.b * 1.15f), 1f);
            colors.pressedColor = new Color(bgColor.r * 0.8f, bgColor.g * 0.8f, bgColor.b * 0.8f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            btn.colors = colors;

            RectTransform textRect = CreateRect("Label", rect);
            var tmp = textRect.gameObject.AddComponent<TextMeshProUGUI>();
            if (_font == null) _font = Resources.Load<TMP_FontAsset>(FontResourcePath);
            if (_font != null) tmp.font = _font;
            tmp.text = labelText;
            tmp.fontSize = 15f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = textColor;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;

            labelOut = tmp;
            return btn;
        }

        private TextMeshProUGUI CreatePanelText(
            string objectName, Transform parent, string initialText,
            float fontSize, FontStyles style, Color color,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            RectTransform rect = CreateRect(objectName, parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;

            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (_font == null) _font = Resources.Load<TMP_FontAsset>(FontResourcePath);
            if (_font != null) tmp.font = _font;
            tmp.text = initialText;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.richText = true;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static RectTransform CreateRect(string objectName, Transform parent)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private TextMeshProUGUI CreateText(string objectName, Transform parent, float fontSize, Vector2 anchorMin, Vector2 anchorMax)
        {
            RectTransform rect = CreateRect(objectName, parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;

            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (_font == null) _font = Resources.Load<TMP_FontAsset>(FontResourcePath);
            if (_font != null) text.font = _font;
            text.fontSize = fontSize;
            text.enableAutoSizing = true;
            text.fontSizeMin = fontSize * 0.5f;
            text.fontSizeMax = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.richText = true;
            text.raycastTarget = false;
            return text;
        }

        private static Texture2D CreateVerticalGradient(float bottomAlpha, float topAlpha)
        {
            const int height = 64;
            var tex = new Texture2D(1, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < height; y++)
            {
                float k = y / (height - 1f);
                tex.SetPixel(0, y, new Color(0f, 0f, 0f, Mathf.Lerp(bottomAlpha, topAlpha, k * k)));
            }
            tex.Apply();
            return tex;
        }

        // ── Helpers ───────────────────────────────────────────────────────

        private void SetOnlyActive(GameObject panel)
        {
            if (winPanel != null) winPanel.SetActive(winPanel == panel);
            if (losePanel != null) losePanel.SetActive(losePanel == panel);
            if (infectedVictoryPanel != null) infectedVictoryPanel.SetActive(infectedVictoryPanel == panel);
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            if (graphic == null) return;
            Color c = graphic.color;
            c.a = alpha;
            graphic.color = c;
        }

        private static float EaseOutCubic(float x)
        {
            x = Mathf.Clamp01(x);
            return 1f - Mathf.Pow(1f - x, 3f);
        }

        private void StopRunning()
        {
            if (_countdownCoroutine != null) StopCoroutine(_countdownCoroutine);
            if (_animationCoroutine != null) StopCoroutine(_animationCoroutine);
            _countdownCoroutine = null;
            _animationCoroutine = null;
        }

        private bool _shownLocalIsInfected;
        private string _shownSubtitle;

        private void OnEnable()
        {
            MatchStatsTracker.OnSnapshotUpdated += HandleSnapshotUpdated;
        }

        private void OnDisable()
        {
            MatchStatsTracker.OnSnapshotUpdated -= HandleSnapshotUpdated;
        }

        private void HandleSnapshotUpdated(MatchSummarySnapshot snapshot)
        {
            if (!_isShowing || snapshot == null) return;

            if (_shownResult == MatchOutcome.OutbreakWin)
            {
                string localUsername = OUTBREAK.PlayerProfileManager.GetNickname();
                if (infectedTeamStatusText != null)
                    infectedTeamStatusText.text = MatchSummaryFormatter.FormatTeamStatus(snapshot);
                if (infectedSummaryText != null)
                    infectedSummaryText.text = MatchSummaryFormatter.FormatLocalPlayerSummary(snapshot, localUsername, didLocalPlayerWin: _shownLocalIsInfected);
                if (textDetailsContent != null)
                    textDetailsContent.text = MatchSummaryFormatter.FormatMatchDetails(snapshot, "OUTBREAK VICTORY");
            }
            else if (_shownLocalIsInfected && loseSubtitleText != null)
            {
                string baseSub = string.IsNullOrEmpty(_shownSubtitle) ? "All survivors extracted." : _shownSubtitle;
                loseSubtitleText.text = $"{baseSub}\n{MatchSummaryFormatter.FormatTeamStatus(snapshot)}\n{MatchSummaryFormatter.FormatCoinReward(false)}  |  {MatchSummaryFormatter.FormatMvpLine(snapshot)}";
            }
            else if (!_shownLocalIsInfected && subtitleText != null)
            {
                string baseSub = string.IsNullOrEmpty(_shownSubtitle) ? "Containment successful." : _shownSubtitle;
                subtitleText.text = $"{baseSub}\n{MatchSummaryFormatter.FormatTeamStatus(snapshot)}\n{MatchSummaryFormatter.FormatCoinReward(true)}  |  {MatchSummaryFormatter.FormatMvpLine(snapshot)}";
            }
        }

        private void OnDestroy()
        {
            MatchStatsTracker.OnSnapshotUpdated -= HandleSnapshotUpdated;
            RestoreIsolation();
            StopRunning();
        }
    }
}
