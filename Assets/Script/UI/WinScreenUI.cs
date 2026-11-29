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
    ///   OutbreakWin    → mọi người thấy infectedVictoryPanel (key art + nhạc + animation),
    ///                    dòng phụ khác nhau tuỳ người xem là Infected hay Survivor/DCA.
    /// Có thể đặt sẵn trong scene và gán tay các tham chiếu; panel nào chưa gán sẽ được dựng tự động
    /// lúc runtime. Nếu scene không có WinScreenUI, dùng GetOrCreate() để tự sinh.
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
        [SerializeField] private RawImage infectedBackground;          // Key art, được zoom chậm
        [SerializeField] private Texture infectedBackgroundTexture;    // Để trống → Resources/UI/WinScreen/InfectedVictory_BG
        [Tooltip("Key art hiện tại đã in sẵn chữ 'INFECTED CHIẾN THẮNG' → ẩn tiêu đề TMP. Bỏ tick nếu đổi sang ảnh không chữ.")]
        [SerializeField] private bool infectedBackgroundHasTitle = true;
        [SerializeField] private TextMeshProUGUI infectedTitleText;
        [SerializeField] private TextMeshProUGUI infectedRoleText;     // "Phe bạn đã chiến thắng" / "Bạn đã thất bại"
        [SerializeField] private TextMeshProUGUI infectedSubtitleText; // Lý do + thống kê + Educational Insight
        [SerializeField] private TextMeshProUGUI infectedCountdownText;
        [SerializeField] private Image infectedFadeImage;              // Màn đen phủ lúc mở, mờ dần
        [SerializeField] private RawImage infectedBottomShade;         // Gradient tối ở đáy (texture sinh lúc chạy)
        [SerializeField] private CanvasGroup infectedExitGroup;        // Nút Exit hiện dần theo animation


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

        /// <summary>Prefab dựng bởi menu Outbreak/Win Screen (Assets/Resources/UI/WinScreen/WinScreenUI.prefab).</summary>
        public const string PrefabResourcePath = ResourceFolder + "WinScreenUI";

        /// <summary>
        /// Thứ tự: WinScreenUI có sẵn trong scene → prefab trong Resources → tự dựng hoàn toàn bằng code.
        /// </summary>
        public static WinScreenUI GetOrCreate()
        {
            var existing = FindFirstObjectByType<WinScreenUI>(FindObjectsInactive.Include);
            if (existing != null) return existing;

            var prefab = Resources.Load<WinScreenUI>(PrefabResourcePath);
            if (prefab != null)
            {
                WinScreenUI instance = Instantiate(prefab);
                instance.name = prefab.name;
                return instance;
            }

            var go = new GameObject("WinScreenUI (Runtime)");
            return go.AddComponent<WinScreenUI>();
        }

        /// <summary>
        /// Dựng các panel còn thiếu rồi tắt chúng đi. Menu Editor gọi hàm này để tạo prefab,
        /// sau đó có thể chỉnh vị trí/màu chữ trực tiếp trong prefab.
        /// </summary>
        public void BuildMissingPanels()
        {
            EnsureCanvas();
            if (winPanel == null)
                winPanel = BuildSimplePanel("WinPanel", out titleText, out subtitleText, out countdownText);
            if (losePanel == null)
                losePanel = BuildSimplePanel("LosePanel", out loseTitleText, out loseSubtitleText, out loseCountdownText);
            if (infectedVictoryPanel == null)
                BuildInfectedVictoryPanel();

            if (infectedBackground != null && infectedBackground.texture == null)
                infectedBackground.texture = infectedBackgroundTexture;

            winPanel.SetActive(false);
            losePanel.SetActive(false);
            infectedVictoryPanel.SetActive(false);
        }

        private void Awake()
        {
            // Object tắt sẵn trong scene → Awake chạy lần đầu ngay trong Show(); không được tự tắt lại.
            if (_isShowing) return;
            gameObject.SetActive(false);
            if (winPanel != null) winPanel.SetActive(false);
            if (losePanel != null) losePanel.SetActive(false);
            if (infectedVictoryPanel != null) infectedVictoryPanel.SetActive(false);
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
            _isShowing = true;
            _requestedTrackIndex = victoryTrackIndex;
            // Chỉ màn Infected thắng mới chiếm toàn bộ màn hình/loa; màn Survivor thắng phải nhường chỗ cho Quiz tổng kết.
            _isolate = result == MatchOutcome.OutbreakWin;

            float delay = lobbyDelay;

            gameObject.SetActive(true);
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

        // ── Exit ──────────────────────────────────────────────────────────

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
                Debug.LogWarning("[WinScreenUI] No NetworkManager/runner — unable to return to the lobby.");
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

        // ── Containment ───────────────────────────────────────────────────

        private void ShowWin(string subtitle, float delay)
        {
            if (winPanel == null)
                winPanel = BuildSimplePanel("WinPanel", out titleText, out subtitleText, out countdownText);
            SetOnlyActive(winPanel);

            if (titleText != null)
            {
                titleText.text = "WIN!";
                titleText.color = winTitleColor;
            }
            if (subtitleText != null)
                subtitleText.text = string.IsNullOrEmpty(subtitle)
                    ? "All tasks completed!\r\nSurvivor and DCA have won!"
                    : subtitle;

            _countdownCoroutine = StartCoroutine(CountdownCoroutine(countdownText, delay));
        }

        private void ShowLose(string subtitle, float delay)
        {
            if (losePanel == null)
                losePanel = BuildSimplePanel("LosePanel", out loseTitleText, out loseSubtitleText, out loseCountdownText);
            SetOnlyActive(losePanel);

            if (loseTitleText != null)
            {
                loseTitleText.text = "THẤT BẠI!";
                loseTitleText.color = loseTitleColor;
            }
            if (loseSubtitleText != null)
                loseSubtitleText.text = string.IsNullOrEmpty(subtitle)
                    ? "The vaccine has been developed... The infected have been brought under control!"
                    : subtitle;

            _countdownCoroutine = StartCoroutine(CountdownCoroutine(loseCountdownText, delay));
        }

        // ── Outbreak ──────────────────────────────────────────────────────

        private void ShowInfectedVictory(bool localIsInfected, string subtitle, float delay)
        {
            if (infectedVictoryPanel == null)
                BuildInfectedVictoryPanel();
            SetOnlyActive(infectedVictoryPanel);

            if (infectedBackground != null && infectedBackground.texture == null)
                infectedBackground.texture = infectedBackgroundTexture != null
                    ? infectedBackgroundTexture
                    : Resources.Load<Texture2D>(ResourceFolder + "Infected Victory Announce Art");


            if (infectedBottomShade != null && infectedBottomShade.texture == null)
            {
                infectedBottomShade.texture = CreateVerticalGradient(0.7f, 0f);
                infectedBottomShade.color = Color.white;
            }

            if (infectedTitleText != null)
            {
                infectedTitleText.gameObject.SetActive(!infectedBackgroundHasTitle);
                infectedTitleText.text = "INFECTED WIN";
                infectedTitleText.color = infectedAccentColor;
            }
            if (infectedRoleText != null)
            {
                infectedRoleText.text = localIsInfected
                    ? "THE EPIDEMIC HAS SPREAD — YOUR SIDE HAS WON!"
                    : "YOU HAVE FAILED — THE FACILITY HAS FALLEN";
                infectedRoleText.color = localIsInfected ? infectedAccentColor : loseTitleColor;
            }
            if (infectedSubtitleText != null)
                infectedSubtitleText.text = string.IsNullOrEmpty(subtitle)
                    ? "The infection has spread... \nSurvivor and the DCA have failed!"
                    : subtitle;

            _lobbyDelay = delay;
            PlayInfectedVictoryMusic();
            _animationCoroutine = StartCoroutine(InfectedVictoryAnimation(delay));
            _countdownCoroutine = StartCoroutine(CountdownCoroutine(infectedCountdownText, delay));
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
                Debug.LogWarning($"[WinScreenUI] '{clip.name}' start at {track.startAtSeconds:0.#}s only have " +
                                 $"{clip.length - audioSource.time:0.#}s music, shorter {_lobbyDelay:0.#}s waiting to return to the Lobby → there will be a moment of silence.");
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
        /// 0.0s  màn đen mờ dần, nhạc vào, key art phủ kín màn hình zoom chậm 1.05 → 1.0
        /// 0.8s  tiêu đề (nếu ảnh không in sẵn chữ) phóng to → vừa khung
        /// 1.8s  dòng vai trò · 2.6s lý do + thống kê · 3.2s đếm ngược + nút Exit
        /// cuối  nhạc fade-out trong musicFadeOutSeconds trước khi về Lobby
        /// </summary>
        private IEnumerator InfectedVictoryAnimation(float lobbyDelay)
        {
            RectTransform bgRect = infectedBackground != null ? infectedBackground.rectTransform : null;
            const float zoomDuration = 8f;

            SetAlpha(infectedFadeImage, 1f);
            SetAlpha(infectedTitleText, 0f);
            SetAlpha(infectedRoleText, 0f);
            SetAlpha(infectedSubtitleText, 0f);
            SetAlpha(infectedCountdownText, 0f);
            if (infectedExitGroup != null) infectedExitGroup.alpha = 0f;

            float fadeOutStart = Mathf.Max(0f, lobbyDelay - musicFadeOutSeconds);
            float end = Mathf.Max(lobbyDelay, zoomDuration);

            for (float t = 0f; t < end; t += Time.unscaledDeltaTime)
            {
                if (bgRect != null)
                    bgRect.localScale = Vector3.one * Mathf.Lerp(1.05f, 1f, EaseOutCubic(t / zoomDuration));

                SetAlpha(infectedFadeImage, 1f - Mathf.Clamp01(t / 1.2f));

                if (infectedTitleText != null && infectedTitleText.gameObject.activeSelf)
                {
                    float k = Mathf.Clamp01((t - 0.8f) / 0.6f);
                    SetAlpha(infectedTitleText, k);
                    infectedTitleText.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, EaseOutCubic(k));
                }

                SetAlpha(infectedRoleText, Mathf.Clamp01((t - 1.8f) / 0.5f));
                SetAlpha(infectedSubtitleText, Mathf.Clamp01((t - 2.6f) / 0.6f));
                SetAlpha(infectedCountdownText, Mathf.Clamp01((t - 3.2f) / 0.4f));
                if (infectedExitGroup != null) infectedExitGroup.alpha = Mathf.Clamp01((t - 3.2f) / 0.4f);

                if (audioSource != null && audioSource.isPlaying)
                {
                    float fadeIn = musicFadeInSeconds > 0f ? Mathf.Clamp01(t / musicFadeInSeconds) : 1f;
                    float fadeOut = musicFadeOutSeconds > 0f ? 1f - Mathf.Clamp01((t - fadeOutStart) / musicFadeOutSeconds) : 1f;
                    audioSource.volume = _musicVolume * fadeIn * fadeOut;
                }

                yield return null;
            }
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
                    countdownLabel.text = $"Returning to Lobby: {Mathf.CeilToInt(remaining)}s";

                yield return new WaitForSecondsRealtime(1f);
                remaining -= 1f;
            }

            if (countdownLabel != null)
                countdownLabel.text = "Loading Lobby...";
        }

        // ── Runtime UI building (khi panel chưa được gán trong Inspector) ──

        private void EnsureCanvas()
        {
            if (GetComponentInParent<Canvas>() != null) return;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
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
            CreateExitButton(panel.transform, new Vector2(0.40f, 0.16f), new Vector2(0.60f, 0.23f), Color.white);
            return panel;
        }

        private void BuildInfectedVictoryPanel()
        {
            RectTransform panel = CreateRect("InfectedVictoryPanel", transform);
            infectedVictoryPanel = panel.gameObject;
            panel.gameObject.AddComponent<RectMask2D>(); // Cắt phần ảnh tràn khi zoom
            var letterbox = panel.gameObject.AddComponent<Image>();
            letterbox.color = Color.black;

            // Một ảnh duy nhất phủ kín màn hình (giữ tỉ lệ, cắt phần dư rất ít: ảnh 1.75 so với 16:9 = 1.78).
            RectTransform bg = CreateRect("KeyArt", panel);
            infectedBackground = bg.gameObject.AddComponent<RawImage>();
            infectedBackground.raycastTarget = false;
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 1344f / 768f;

            // Gradient tối ở đáy để chữ dễ đọc trên nền ảnh.
            // Texture sinh lúc chạy (không lưu được vào prefab) → gán trong ShowInfectedVictory;
            // trong prefab để trong suốt, nếu không RawImage chưa có texture sẽ hiện ô trắng.
            RectTransform shade = CreateRect("BottomShade", panel);
            shade.anchorMax = new Vector2(1f, 0.42f);
            infectedBottomShade = shade.gameObject.AddComponent<RawImage>();
            infectedBottomShade.color = Color.clear;
            infectedBottomShade.raycastTarget = false;

            infectedTitleText = CreateText("Title", panel, 120f, new Vector2(0.05f, 0.74f), new Vector2(0.95f, 0.94f));
            infectedTitleText.characterSpacing = 6f;

            infectedRoleText = CreateText("RoleLine", panel, 40f, new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.37f));
            infectedRoleText.characterSpacing = 4f;

            infectedSubtitleText = CreateText("Subtitle", panel, 30f, new Vector2(0.12f, 0.11f), new Vector2(0.88f, 0.30f));
            infectedSubtitleText.color = new Color(0.95f, 0.92f, 0.88f);

            infectedCountdownText = CreateText("Countdown", panel, 24f, new Vector2(0.3f, 0.03f), new Vector2(0.7f, 0.09f));
            infectedCountdownText.color = new Color(1f, 1f, 1f, 0.65f);

            Button exit = CreateExitButton(panel, new Vector2(0.78f, 0.035f), new Vector2(0.97f, 0.105f), infectedAccentColor);
            infectedExitGroup = exit.gameObject.AddComponent<CanvasGroup>();

            RectTransform fade = CreateRect("FadeFromBlack", panel);
            infectedFadeImage = fade.gameObject.AddComponent<Image>();
            infectedFadeImage.color = Color.black;
            infectedFadeImage.raycastTarget = false;
        }

        private Button CreateExitButton(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color accent)
        {
            RectTransform rect = CreateRect("ExitButton", parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;

            var bg = rect.gameObject.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.03f, 0.02f, 0.85f);
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = accent;
            outline.effectDistance = new Vector2(2f, -2f);

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.6f, 1.3f, 1.1f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            button.colors = colors;

            TextMeshProUGUI label = CreateText("Label", rect, 28f, Vector2.zero, Vector2.one);
            label.text = exitButtonLabel;
            label.color = accent;
            label.characterSpacing = 3f;

            var list = new List<Button>(exitButtons ?? new Button[0]) { button };
            exitButtons = list.ToArray();
            return button;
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

        private void OnDestroy()
        {
            RestoreIsolation();
            StopRunning();
        }
    }
}
