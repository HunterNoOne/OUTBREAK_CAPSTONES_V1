using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Điều khiển toàn bộ vòng lặp giao diện Educational Quiz trong trận:
/// - Chế độ Bàn học Lab: hiển thị 10 câu hỏi trắc nghiệm y tế (15 giây/câu) và màn hình Tổng Kết cuối bài.
/// - Chế độ Tablet Sơ Tán: đồng bộ pool câu hỏi từ TaskManager và lặp vô hạn trong pha DefendingZone.
///
/// SETUP CANVAS:
///   Attach script này vào QuizCanvas GameObject.
///   Kéo thả các tham chiếu UI vào Inspector (xem phần [Header] bên dưới).
/// </summary>
public class QuizUIController : MonoBehaviour
{
    // ────────────────────────────────────────────────────────────────────────
    // Inspector References — câu hỏi đang hiện
    // ────────────────────────────────────────────────────────────────────────
    [Header("Main Quiz Panel")]
    [SerializeField] private GameObject  panelQuiz;          // Panel chứa câu hỏi
    [SerializeField] private TextMeshProUGUI txtTitle;        // "TRẠM KIẾN THỨC Y TẾ"
    [SerializeField] private TextMeshProUGUI txtQuestionIndex;// "Câu 3 / 10"
    [SerializeField] private TextMeshProUGUI txtQuestion;     // Nội dung câu hỏi
    [SerializeField] private Button[]        btnOptions;      // 4 nút A, B, C, D (length = 4)
    [SerializeField] private TextMeshProUGUI[] txtOptions;    // Label text của 4 nút

    [Header("Timer")]
    [SerializeField] private Slider sliderTimer;             // Thanh đếm ngược 15s
    [SerializeField] private TextMeshProUGUI txtTimerCountdown; // Text hiện số giây còn lại
    [SerializeField] private Image imgTimerFill;             // Image của slider để đổi màu

    [Header("Feedback Panel (hiện sau mỗi câu)")]
    [SerializeField] private GameObject          panelFeedback;
    [SerializeField] private TextMeshProUGUI     txtFeedbackResult;    // "✓ Đúng!" / "✗ Sai"
    [SerializeField] private TextMeshProUGUI     txtFeedbackExplanation; // Lời giải thích y tế
    [SerializeField] private Button              btnNextQuestion;       // "Câu tiếp theo →"

    [Header("Result Panel (hiện khi xong 10 câu)")]
    [SerializeField] private GameObject          panelResult;
    [SerializeField] private TextMeshProUGUI     txtResultTitle;       // "TỔNG KẾT ĐÁNH GIÁ"
    [SerializeField] private TextMeshProUGUI     txtResultScore;       // "Đạt: 8/10 Câu Đúng"
    [SerializeField] private GameObject          panelPassedReward;    // Panel thông báo đạt (ẩn khi fail)
    [SerializeField] private TextMeshProUGUI     txtRewardNotification;// Thông báo hoàn thành bài đánh giá
    [SerializeField] private GameObject          panelFailedAdvice;    // Panel lời khuyên (ẩn khi pass)
    [SerializeField] private TextMeshProUGUI     txtFailedAdvice;
    [SerializeField] private Button              btnCloseQuiz;         // "QUAY LẠI TRẬN ĐẤU"

    // ────────────────────────────────────────────────────────────────────────
    // Constants
    // ────────────────────────────────────────────────────────────────────────
    private const int   QuestionCount  = 10;
    private const float TimerPerQuestion = 15f;
    private const int   PassThreshold  = 8;

    // ── Colors (Post-apocalyptic Metro / Survival Vintage Style) ───────────
    private static readonly Color32 ColorTimerGreen  = new Color32(78,  128,  78, 255); // Vintage Stamp Olive Green #4E804E
    private static readonly Color32 ColorTimerYellow = new Color32(184, 134,  11, 255); // Aged Amber/Brass #B8860B
    private static readonly Color32 ColorTimerRed    = new Color32(165,  42,  42, 255); // Rust/Dried Blood Red #A52A2A
    private static readonly Color32 ColorBtnDefault  = new Color32(52,   43,  35, 230); // Weathered Dark Iron/Leather #342B23
    private static readonly Color32 ColorBtnCorrect  = new Color32(46,  117,  59, 255); // Verified Military Green #2E753B
    private static readonly Color32 ColorBtnWrong    = new Color32(153,  27,  27, 255); // Warning Stencil Crimson #991B1B

    // ────────────────────────────────────────────────────────────────────────
    // State
    // ────────────────────────────────────────────────────────────────────────
    private PlayerController        _player;
    private QuizSessionData         _session;
    private QuizQuestionData[]      _questions;
    private int[]                   _selectedIndexes;

    private int     _currentIndex  = 0;
    private float   _timerRemaining;
    private bool    _answerLocked  = false;
    private Coroutine _timerCoroutine;

    // Cờ xác định phiên hiện tại mở từ Tablet nhiệm vụ sơ tán
    private bool _isTabletSession = false;
    private int _tabletSubmissionIndex = 0;
    private QuizQuestionData _currentTabletQuestion;
    private Outbreak.Game.TaskManager _lastTabletTaskManager;
    private int _openedFrame = -1;

    // ────────────────────────────────────────────────────────────────────────
    // Singleton Instance
    // ────────────────────────────────────────────────────────────────────────
    public static QuizUIController Instance { get; private set; }

    public static QuizUIController EnsureInstance()
    {
        if (Instance != null && Instance.gameObject != null)
            return Instance;

        var existing = FindFirstObjectByType<QuizUIController>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        var prefab = Resources.Load<GameObject>("UI/QuizCanvas");
        if (prefab != null)
        {
            var go = Instantiate(prefab);
            go.name = "QuizCanvas";
            var ctrl = go.GetComponent<QuizUIController>() ?? go.GetComponentInChildren<QuizUIController>(true);
            if (ctrl != null)
            {
                Instance = ctrl;
                return ctrl;
            }
        }

        Debug.LogWarning("[QuizUI] Không tìm thấy QuizUIController trong Scene hoặc Resources/UI/QuizCanvas!");
        return null;
    }

    /// <summary>
    /// Cho biết giao diện Quiz hiện tại có đang mở và hoạt động hay không.
    /// Dùng cho PlayerCamera nhận biết để giải phóng con trỏ chuột và ngừng xoay cam khi làm Quiz.
    /// </summary>
    public static bool IsQuizOpen { get; private set; }

    /// <summary>
    /// Frame đóng quiz gần nhất, giúp chặn GamePauseUI không bắt trúng phím ESC ở cùng frame.
    /// </summary>
    public static int LastClosedFrame { get; private set; } = -1;
    public static int LastToggleFrame { get; private set; } = -1;
    public static float LastToggleUnscaledTime { get; private set; } = -10f;
    public static bool IsToggleOnCooldown =>
        Time.frameCount <= LastToggleFrame + 1 ||
        (Time.unscaledTime - LastToggleUnscaledTime) < 0.18f;
    public static bool BlocksPause => IsQuizOpen || Time.frameCount == LastClosedFrame;
    public static bool BlocksWorldInteraction =>
        IsQuizOpen || Time.frameCount <= LastClosedFrame + 1 || Time.frameCount <= LastToggleFrame + 1;

    public Action onQuizCompleted; // Callback khi hoàn thành quiz (đỗ)

    // ────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }

        SetupWorldSpaceCamera();
        BindButtonEvents();
    }

    private void OnEnable()
    {
        SetupWorldSpaceCamera();
    }

    private void OnDisable()
    {
        if (_timerCoroutine != null)
        {
            StopCoroutine(_timerCoroutine);
            _timerCoroutine = null;
        }

        if (IsQuizOpen)
        {
            SetPlayerInputLocked(false);
        }

        if (_player != null)
        {
            var detector = _player.GetComponent<PlayerInteractionDetector>();
            if (detector != null) detector.enabled = true;
            _player = null;
        }
    }

    private void OnDestroy()
    {
        if (IsQuizOpen)
        {
            SetPlayerInputLocked(false);
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void SetupWorldSpaceCamera()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas != null && canvas.renderMode == RenderMode.WorldSpace)
        {
            if (canvas.worldCamera == null)
            {
                canvas.worldCamera = Camera.main;
            }
        }
    }

    private void BindButtonEvents()
    {
        // Gắn sự kiện nút đáp án
        if (btnOptions != null)
        {
            for (int i = 0; i < btnOptions.Length; i++)
            {
                int idx = i;
                if (btnOptions[i] != null)
                {
                    btnOptions[i].onClick.RemoveAllListeners();
                    btnOptions[i].onClick.AddListener(() => OnOptionSelected(idx));
                }
            }
        }

        if (btnNextQuestion != null)
        {
            btnNextQuestion.onClick.RemoveAllListeners();
            btnNextQuestion.onClick.AddListener(OnNextQuestion);
        }

        if (btnCloseQuiz != null)
        {
            btnCloseQuiz.onClick.RemoveAllListeners();
            btnCloseQuiz.onClick.AddListener(OnCloseQuiz);
        }
    }

    // ────────────────────────────────────────────────────────────────────────
    // Public API
    // ────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Gọi từ KnowledgeTerminalInteractable.OnInteract() (Bàn học phòng Lab).
    /// Fetch câu hỏi từ API rồi mở UI.
    /// </summary>
    public async void OpenQuiz(PlayerController player, string category = "")
    {
        _isTabletSession = false;
        _currentTabletQuestion = null;
        _player = player;
        onQuizCompleted = null; // Xóa callback cũ

        // Reset state cho bàn học
        _currentIndex    = 0;
        _selectedIndexes = new int[QuestionCount];
        for (int i = 0; i < _selectedIndexes.Length; i++) _selectedIndexes[i] = -1;

        // Khoá input di chuyển
        SetPlayerInputLocked(true);

        // Hiện panel quiz, ẩn feedback & result
        gameObject.SetActive(true);
        if (panelQuiz != null && panelQuiz.transform.parent != null)
        {
            panelQuiz.transform.parent.gameObject.SetActive(true);
        }
        
        if (panelQuiz != null) panelQuiz.SetActive(true);
        if (panelFeedback != null) panelFeedback.SetActive(false);
        if (panelResult != null) panelResult.SetActive(false);

        BindButtonEvents();

        if (txtQuestion != null) txtQuestion.text = "Đang tải câu hỏi...";
        
        _session = ApiManager.Instance != null
            ? await ApiManager.Instance.GetQuizSessionAsync(category)
            : ApiManager.GetOfflineQuizSession();

        if (this == null || !gameObject.activeInHierarchy || !IsQuizOpen || _isTabletSession) return;

        if (_session == null || _session.questions == null || _session.questions.Length == 0)
        {
            Debug.LogError("[QuizUI] Không lấy được bộ câu hỏi Quiz từ API hoặc Offline.");
            OnCloseQuiz();
            return;
        }

        _questions = _session.questions;
        _selectedIndexes = new int[_questions.Length];
        for (int i = 0; i < _selectedIndexes.Length; i++) _selectedIndexes[i] = -1;

        ShowQuestion(_currentIndex);
    }

    /// <summary>
    /// Gọi từ EvacQuizTabletBehavior khi người chơi kích hoạt Tablet Sơ Tán.
    /// Luôn đồng bộ câu hỏi từ pool 30 câu của TaskManager (lặp vòng vô hạn cho đến khi hết DefendingZone).
    /// </summary>
    public void OpenQuizFromTablet(PlayerController player, string category = "")
    {
        var tm = Outbreak.Game.TaskManager.Instance;
        if (tm == null || tm.CurrentAct != Outbreak.Game.MatchAct.Evacuation ||
            tm.CurrentEvacState != Outbreak.Game.EvacSubState.DefendingZone)
        {
            Outbreak.UI.ItemToastNotificationUI.ShowNotification("Đưa Vắc-xin tới bãi đáp để kích hoạt Quiz Sơ Tán!");
            return;
        }

        // Tự động đóng các UI khác đang mở để tránh chồng chéo
        if (OUTBREAK.DCA.DCATabletScreenController.IsTabletOpen && OUTBREAK.DCA.DCATabletScreenController.Instance != null)
        {
            OUTBREAK.DCA.DCATabletScreenController.Instance.CloseTablet();
        }
        if (Outbreak.UI.InventoryUIManager.IsBagOpen)
        {
            var bag = Outbreak.UI.InventoryUIManager.EnsureInstanceInScene();
            if (bag != null) bag.CloseBag();
        }
        if (Outbreak.Crafting.CraftingUI.IsOpen && Outbreak.Crafting.CraftingUI.Instance != null)
        {
            Outbreak.Crafting.CraftingUI.Instance.Close(true);
        }
        Outbreak.Interaction.InteractionUI.Instance?.Hide();

        _isTabletSession = true;
        _currentTabletQuestion = null;
        _player = player;
        _openedFrame = Time.frameCount;
        LastToggleFrame = Time.frameCount;
        LastToggleUnscaledTime = Time.unscaledTime;

        SetPlayerInputLocked(true);

        gameObject.SetActive(true);
        if (panelQuiz != null && panelQuiz.transform.parent != null)
        {
            panelQuiz.transform.parent.gameObject.SetActive(true);
        }

        if (panelQuiz != null) panelQuiz.SetActive(true);
        if (panelFeedback != null) panelFeedback.SetActive(false);
        if (panelResult != null) panelResult.SetActive(false);

        BindButtonEvents();

        // Luôn đồng bộ tiến trình câu hỏi từ TaskManager (không dùng lại cache _session/_questions của bàn học)
        if (_lastTabletTaskManager != tm)
        {
            _lastTabletTaskManager = tm;
            _tabletSubmissionIndex = 0;
        }
        _tabletSubmissionIndex = Mathf.Max(_tabletSubmissionIndex, tm.EvacQuizTotalAnswered);
        ShowTabletQuestion(_tabletSubmissionIndex);
    }

    private void ShowTabletQuestion(int submissionIndex)
    {
        var tm = Outbreak.Game.TaskManager.Instance;
        if (tm == null || tm.CurrentAct != Outbreak.Game.MatchAct.Evacuation ||
            tm.CurrentEvacState != Outbreak.Game.EvacSubState.DefendingZone)
        {
            OnCloseQuiz();
            return;
        }

        int poolCount = Mathf.Max(1, tm.EvacQuizPoolCount);
        var q = tm.GetEvacQuizQuestion(submissionIndex);
        if (q == null || q.options == null || q.options.Length == 0)
        {
            Debug.LogError("[QuizUI] Không lấy được câu hỏi Quiz Sơ Tán từ TaskManager!");
            OnCloseQuiz();
            return;
        }

        _currentTabletQuestion = q;

        // Header: Câu X / 30 (và (Vòng N) khi lặp lại từ vòng 2 trở đi)
        int displayNum = (submissionIndex % poolCount) + 1;
        int loopPass = (submissionIndex / poolCount) + 1;
        string header = loopPass > 1
            ? $"Câu {displayNum} / {poolCount} (Vòng {loopPass})"
            : $"Câu {displayNum} / {poolCount}";

        DisplayQuestionContent(q, header);
    }

    // ────────────────────────────────────────────────────────────────────────
    // Quiz Flow
    // ────────────────────────────────────────────────────────────────────────

    private void ShowQuestion(int index)
    {
        if (index >= _questions.Length)
        {
            FinishQuiz();
            return;
        }

        DisplayQuestionContent(_questions[index], $"Câu {index + 1} / {_questions.Length}");
    }

    private void DisplayQuestionContent(QuizQuestionData q, string headerText)
    {
        if (txtQuestionIndex != null) txtQuestionIndex.text = headerText;
        if (txtQuestion != null) txtQuestion.text = q.question;

        for (int i = 0; i < btnOptions.Length; i++)
        {
            bool hasOption = i < q.options.Length;
            btnOptions[i].gameObject.SetActive(hasOption);
            if (hasOption)
            {
                txtOptions[i].text = q.options[i];
                SetButtonColor(i, ColorBtnDefault);
                btnOptions[i].interactable = true;
            }
        }

        _answerLocked = false;
        if (panelFeedback != null) panelFeedback.SetActive(false);

        if (_timerCoroutine != null) StopCoroutine(_timerCoroutine);
        _timerCoroutine = StartCoroutine(RunTimer());
    }

    private IEnumerator RunTimer()
    {
        _timerRemaining = TimerPerQuestion;
        sliderTimer.maxValue = TimerPerQuestion;

        while (_timerRemaining > 0f && !_answerLocked)
        {
            _timerRemaining -= Time.deltaTime;
            sliderTimer.value = _timerRemaining;
            txtTimerCountdown.text = Mathf.CeilToInt(_timerRemaining).ToString() + "s";

            // Đổi màu timer theo mức độ cấp bách
            float ratio = _timerRemaining / TimerPerQuestion;
            if (imgTimerFill != null)
            {
                imgTimerFill.color = ratio > 0.5f
                    ? ColorTimerGreen
                    : ratio > 0.25f
                        ? ColorTimerYellow
                        : ColorTimerRed;
            }

            yield return null;
        }

        // Hết giờ → coi như timeout (selectedIndex = -1)
        if (!_answerLocked)
        {
            OnOptionSelected(-1);
        }
    }

    private void OnOptionSelected(int selectedIndex)
    {
        if (_answerLocked) return;
        _answerLocked = true;

        if (_timerCoroutine != null)
        {
            StopCoroutine(_timerCoroutine);
            _timerCoroutine = null;
        }

        QuizQuestionData q;
        if (_isTabletSession)
        {
            q = _currentTabletQuestion;
            if (q == null)
            {
                OnCloseQuiz();
                return;
            }

            int submittedIndex = _tabletSubmissionIndex;
            _tabletSubmissionIndex++; // Tăng ngay để ESC trong lúc xem feedback rồi mở lại không gửi trùng câu cũ

            var tm = Outbreak.Game.TaskManager.Instance;
            if (tm != null && tm.Object != null && tm.Object.IsValid)
            {
                tm.RPC_SubmitQuizAnswer(submittedIndex, selectedIndex);
            }
        }
        else
        {
            int qIndex = _currentIndex;
            _selectedIndexes[qIndex] = selectedIndex;
            q = _questions[qIndex];
        }

        bool correct = selectedIndex == q.correctIndex;

        // Hiệu ứng màu nút
        for (int i = 0; i < btnOptions.Length; i++)
        {
            btnOptions[i].interactable = false;
        }
        if (selectedIndex >= 0)
            SetButtonColor(selectedIndex, correct ? ColorBtnCorrect : ColorBtnWrong);
        SetButtonColor(q.correctIndex, ColorBtnCorrect); // luôn highlight đáp án đúng

        // Hiện feedback
        panelFeedback.SetActive(true);
        if (selectedIndex < 0)
        {
            txtFeedbackResult.text = "Hết giờ!";
            txtFeedbackResult.color = ColorTimerRed;
        }
        else
        {
            txtFeedbackResult.text  = correct ? "Chính xác!" : "Chưa đúng";
            txtFeedbackResult.color = correct ? ColorBtnCorrect : ColorBtnWrong;
        }
        txtFeedbackExplanation.text = q.explanation;
    }

    private void OnNextQuestion()
    {
        if (_isTabletSession)
        {
            var tm = Outbreak.Game.TaskManager.Instance;
            if (tm == null || tm.CurrentAct != Outbreak.Game.MatchAct.Evacuation ||
                tm.CurrentEvacState != Outbreak.Game.EvacSubState.DefendingZone)
            {
                OnCloseQuiz();
                return;
            }

            _tabletSubmissionIndex = Mathf.Max(_tabletSubmissionIndex, tm.EvacQuizTotalAnswered);
            ShowTabletQuestion(_tabletSubmissionIndex);
            return;
        }

        _currentIndex++;
        ShowQuestion(_currentIndex);
    }

    private async void FinishQuiz()
    {
        // Dừng timer nếu còn đang chạy
        if (_timerCoroutine != null)
        {
            StopCoroutine(_timerCoroutine);
            _timerCoroutine = null;
        }

        // Phiên Quiz Sơ Tán KHÔNG gọi ApiManager.SubmitQuizAsync
        if (_isTabletSession)
        {
            OnCloseQuiz();
            return;
        }

        // Gửi bài nộp lên server (fallback offline nếu ApiManager.Instance == null)
        QuizSubmitResponse result;
        if (ApiManager.Instance != null)
        {
            result = await ApiManager.Instance.SubmitQuizAsync(
                _session != null ? _session.sessionId : string.Empty,
                _questions,
                _selectedIndexes);
        }
        else
        {
            result = ApiManager.GradeOffline(_questions, _selectedIndexes);
        }

        if (this == null || !gameObject.activeInHierarchy) return;

        // Hiện màn hình kết quả
        panelQuiz.SetActive(false);
        panelFeedback.SetActive(false);
        panelResult.SetActive(true);

        txtResultScore.text = $"Đạt: {result.correctCount}/{result.totalCount} Câu Đúng";

        if (result.passed)
        {
            txtResultTitle.text = "XUẤT SẮC!";
            if (panelPassedReward != null) panelPassedReward.SetActive(true);
            if (panelFailedAdvice != null) panelFailedAdvice.SetActive(false);
            if (txtRewardNotification != null)
                txtRewardNotification.text = "Hoàn thành đánh giá kiến thức y tế!";

            onQuizCompleted?.Invoke();
        }
        else
        {
            txtResultTitle.text = "TỔNG KẾT ĐÁNH GIÁ";
            if (panelPassedReward != null) panelPassedReward.SetActive(false);
            if (panelFailedAdvice != null) panelFailedAdvice.SetActive(true);

            if (txtFailedAdvice != null)
                txtFailedAdvice.text = $"Bạn đúng {result.correctCount}/{result.totalCount} câu.\nCần đạt tối thiểu {PassThreshold}/{result.totalCount} để vượt qua đánh giá. Hãy ôn tập thêm!";
        }
    }

    private void Update()
    {
        if (!IsQuizOpen) return;

        if (ShouldAutoCloseQuiz())
        {
            OnCloseQuiz();
            return;
        }

        // Bấm ESC (hoặc E khi mở từ Tablet Sơ Tán) để thoát Quiz giữa chừng
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && (kb.escapeKey.wasPressedThisFrame
            || (_isTabletSession && Time.frameCount > _openedFrame && !IsToggleOnCooldown && kb.eKey.wasPressedThisFrame)))
        {
            OnCloseQuiz();
        }
    }

    /// <summary>
    /// Đóng Quiz từ bên ngoài (ví dụ khi mở DCA Tablet hoặc UI khác).
    /// </summary>
    public void ForceClose()
    {
        if (IsQuizOpen || gameObject.activeSelf)
        {
            OnCloseQuiz();
        }
    }

    private bool ShouldAutoCloseQuiz()
    {
        if (_player == null || _player.Object == null || !_player.Object.IsValid)
            return true;

        var ps = _player.GetComponent<OUTBREAK.Game.PlayerState>() ?? _player.GetComponentInChildren<OUTBREAK.Game.PlayerState>();
        if (ps != null && (ps.IsIncapacitated || ps.IsInfected))
            return true;

        if (_isTabletSession)
        {
            var tm = Outbreak.Game.TaskManager.Instance;
            if (tm == null || tm.IsGameWon || tm.IsGameLost ||
                tm.CurrentAct != Outbreak.Game.MatchAct.Evacuation ||
                tm.CurrentEvacState != Outbreak.Game.EvacSubState.DefendingZone)
            {
                return true;
            }

            var inv = _player.GetComponent<Outbreak.Inventory.InventoryManager>();
            if (inv == null || !inv.HasItem(Outbreak.Inventory.ItemBehaviors.EvacQuizTabletBehavior.DefaultItemId))
            {
                return true;
            }
        }

        return false;
    }

    private void OnCloseQuiz()
    {
        // Dừng timer câu hiện tại (được tiếp tục khi mở lại)
        if (_timerCoroutine != null)
        {
            StopCoroutine(_timerCoroutine);
            _timerCoroutine = null;
        }

        LastClosedFrame = Time.frameCount;
        LastToggleFrame = Time.frameCount;
        LastToggleUnscaledTime = Time.unscaledTime;
        SetPlayerInputLocked(false);
        _player = null;

        gameObject.SetActive(false);
    }

    // ────────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────────

    private void SetButtonColor(int index, Color32 color)
    {
        if (index < 0 || index >= btnOptions.Length) return;
        var colors = btnOptions[index].colors;
        colors.normalColor = color;
        colors.selectedColor = color;
        btnOptions[index].colors = colors;

        // Cũng đổi màu Image nền nếu có
        var img = btnOptions[index].GetComponent<Image>();
        if (img != null) img.color = color;
    }

    /// <summary>
    /// Khoá hoặc mở input di chuyển nhân vật và camera khi Quiz đang mở.
    /// </summary>
    private void SetPlayerInputLocked(bool locked)
    {
        IsQuizOpen = locked;

        // Điều khiển con trỏ chuột
        Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible   = locked;

        if (_player != null)
        {
            // Tạm dừng phát hiện tương tác khác trong khi làm quiz
            var detector = _player.GetComponent<PlayerInteractionDetector>();
            if (detector != null) detector.enabled = !locked;
        }

        if (locked)
        {
            SetupWorldSpaceCamera();
        }
    }
}
