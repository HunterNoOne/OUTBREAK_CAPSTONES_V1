using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Outbreak.UI;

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

    [Header("Evacuation Status Box (hiện khi mở từ Quiz Tablet Sơ Tán)")]
    [SerializeField] private GameObject      panelEvacStatus;
    [SerializeField] private TextMeshProUGUI txtEvacDefenseTimer;
    [SerializeField] private TextMeshProUGUI txtEvacVaccineStatus;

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
    private readonly List<QuizQuestionData> _tabletPendingQuestions = new List<QuizQuestionData>();
    private readonly List<int> _tabletPendingSelections = new List<int>();

    private const int OverlaySortingOrder = 155;
    private const float OpenAnimDuration = 0.2f;
    private readonly List<Canvas> _hiddenExternalCanvases = new List<Canvas>();
    private Coroutine _openAnimCoroutine;
    private CanvasGroup _animCanvasGroup;
    private RectTransform _animPanelRect;

    // ────────────────────────────────────────────────────────────────────────
    // Singleton Instance
    // ────────────────────────────────────────────────────────────────────────
    public static QuizUIController Instance { get; private set; }

    public static QuizUIController EnsureInstance()
    {
        if (Instance != null && Instance.gameObject != null)
            return Instance;

        var all = FindObjectsByType<QuizUIController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        QuizUIController fallback = null;
        for (int i = 0; i < all.Length; i++)
        {
            var candidate = all[i];
            if (candidate == null) continue;
            if (fallback == null) fallback = candidate;
            var canvas = candidate.GetComponent<Canvas>();
            if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                Instance = candidate;
                return candidate;
            }
        }
        if (fallback != null)
        {
            Instance = fallback;
            return fallback;
        }

        var prefab = Resources.Load<GameObject>("UI/QuizCanvas");
        if (prefab != null)
        {
            var go = Instantiate(prefab);
            go.name = "QuizCanvas";
            var ctrl = go.GetComponent<QuizUIController>();
            if (ctrl == null) ctrl = go.GetComponentInChildren<QuizUIController>(true);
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

        Canvas canvas = GetComponent<Canvas>();
        if (IsQuizOpen || (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay))
        {
            ConfigureOverlayCanvas();
            HideExternalGameplayCanvases();
        }
    }

    private void OnDisable()
    {
        FlushTabletAnswersToBackend();
        EscapeInputCoordinator.UnregisterBlocker(this);

        if (_timerCoroutine != null)
        {
            StopCoroutine(_timerCoroutine);
            _timerCoroutine = null;
        }

        if (_openAnimCoroutine != null)
        {
            StopCoroutine(_openAnimCoroutine);
            _openAnimCoroutine = null;
        }
        if (_animPanelRect != null) _animPanelRect.localScale = Vector3.one;

        RestoreExternalGameplayCanvases();

        if (IsQuizOpen)
        {
            SetPlayerInputLocked(false);
        }

        if (_player != null)
        {
            var detector = _player.GetComponent<PlayerInteractionDetector>();
            if (detector == null) detector = _player.GetComponentInChildren<PlayerInteractionDetector>(true);
            if (detector != null) detector.enabled = true;
            _player = null;
        }
    }

    private void OnDestroy()
    {
        FlushTabletAnswersToBackend();
        EscapeInputCoordinator.UnregisterBlocker(this);
        RestoreExternalGameplayCanvases();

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

        // Khoá input di chuyển & ẩn HUD bên ngoài
        HideExternalGameplayCanvases();
        SetPlayerInputLocked(true);
        EscapeInputCoordinator.RegisterBlocker(this);

        // Hiện panel quiz, ẩn feedback & result
        gameObject.SetActive(true);
        ConfigureOverlayCanvas();
        if (panelQuiz != null && panelQuiz.transform.parent != null)
        {
            panelQuiz.transform.parent.gameObject.SetActive(true);
        }
        
        if (panelQuiz != null) panelQuiz.SetActive(true);
        if (panelFeedback != null) panelFeedback.SetActive(false);
        if (panelResult != null) panelResult.SetActive(false);
        if (panelEvacStatus != null) panelEvacStatus.SetActive(false);

        BindButtonEvents();
        PlayOpenAnimation();

        if (txtQuestion != null) txtQuestion.text = "Loading questions...";
        
        _session = ApiManager.Instance != null
            ? await ApiManager.Instance.GetQuizSessionAsync(category)
            : null;

        if (this == null || !gameObject.activeInHierarchy || !IsQuizOpen || _isTabletSession) return;

        if (_session == null || _session.questions == null || _session.questions.Length == 0)
        {
            Debug.LogWarning("[QuizUI] Cannot load quiz questions from server.");
            if (txtQuestion != null) txtQuestion.text = "Cannot connect to server. Close and try again.";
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
            Outbreak.UI.ItemToastNotificationUI.ShowNotification("Bring the Vaccine to the helipad to activate the Evacuation Quiz!");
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

        HideExternalGameplayCanvases();
        SetPlayerInputLocked(true);
        EscapeInputCoordinator.RegisterBlocker(this);

        gameObject.SetActive(true);
        ConfigureOverlayCanvas();
        if (panelQuiz != null && panelQuiz.transform.parent != null)
        {
            panelQuiz.transform.parent.gameObject.SetActive(true);
        }

        if (panelQuiz != null) panelQuiz.SetActive(true);
        if (panelFeedback != null) panelFeedback.SetActive(false);
        if (panelResult != null) panelResult.SetActive(false);
        if (panelEvacStatus != null) panelEvacStatus.SetActive(true);

        BindButtonEvents();
        PlayOpenAnimation();
        UpdateEvacStatusDisplay();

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
            ? $"Question {displayNum} / {poolCount} (Round {loopPass})"
            : $"Question {displayNum} / {poolCount}";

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

        DisplayQuestionContent(_questions[index], $"Question {index + 1} / {_questions.Length}");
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

            _tabletPendingQuestions.Add(q);
            _tabletPendingSelections.Add(selectedIndex);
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
            txtFeedbackResult.text = "Time's up!";
            txtFeedbackResult.color = ColorTimerRed;
        }
        else
        {
            txtFeedbackResult.text  = correct ? "Correct!" : "Incorrect";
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

        // Gửi bài nộp lên server (không chấm offline để tránh lách/gian lận)
        QuizSubmitResponse result = ApiManager.Instance != null
            ? await ApiManager.Instance.SubmitQuizAsync(
                _session != null ? _session.sessionId : string.Empty,
                _questions,
                _selectedIndexes)
            : null;

        if (this == null || !gameObject.activeInHierarchy) return;
        if (result == null)
        {
            Debug.LogWarning("[QuizUI] Failed to submit quiz to server.");
            panelQuiz.SetActive(false);
            panelFeedback.SetActive(false);
            panelResult.SetActive(true);
            if (txtResultTitle != null) txtResultTitle.text = "CONNECTION LOST";
            if (txtResultScore != null) txtResultScore.text = "Could not submit answers. Please try again.";
            return;
        }

        // Hiện màn hình kết quả
        panelQuiz.SetActive(false);
        panelFeedback.SetActive(false);
        panelResult.SetActive(true);

        txtResultScore.text = $"Score: {result.correctCount}/{result.totalCount} Correct";

        if (result.passed)
        {
            txtResultTitle.text = "EXCELLENT!";
            if (panelPassedReward != null) panelPassedReward.SetActive(true);
            if (panelFailedAdvice != null) panelFailedAdvice.SetActive(false);
            if (txtRewardNotification != null)
                txtRewardNotification.text = "Medical knowledge assessment completed!";

            onQuizCompleted?.Invoke();
        }
        else
        {
            txtResultTitle.text = "ASSESSMENT SUMMARY";
            if (panelPassedReward != null) panelPassedReward.SetActive(false);
            if (panelFailedAdvice != null) panelFailedAdvice.SetActive(true);

            if (txtFailedAdvice != null)
                txtFailedAdvice.text = $"You got {result.correctCount}/{result.totalCount} correct.\nAt least {PassThreshold}/{result.totalCount} required to pass. Keep studying!";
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

        if (_isTabletSession)
        {
            UpdateEvacStatusDisplay();
        }

        var kb = UnityEngine.InputSystem.Keyboard.current;
        bool escPressed = kb != null && kb.escapeKey.wasPressedThisFrame;
        if (kb != null && (escPressed
            || (_isTabletSession && Time.frameCount > _openedFrame && !IsToggleOnCooldown && kb.eKey.wasPressedThisFrame)))
        {
            if (escPressed) EscapeInputCoordinator.ConsumeEscapeThisFrame();
            OnCloseQuiz();
        }
    }

    private void LateUpdate()
    {
        if (!IsQuizOpen) return;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        for (int i = 0; i < _hiddenExternalCanvases.Count; i++)
        {
            Canvas c = _hiddenExternalCanvases[i];
            if (c != null && c.enabled)
            {
                c.enabled = false;
            }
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
        if (_player == null || (_player.Object != null && !_player.Object.IsValid))
            return true;

        var ps = _player.GetComponent<OUTBREAK.Game.PlayerState>();
        if (ps == null) ps = _player.GetComponentInChildren<OUTBREAK.Game.PlayerState>();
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
            if (inv == null) inv = _player.GetComponentInChildren<Outbreak.Inventory.InventoryManager>();
            if (inv == null || (inv.Object != null && inv.Object.IsValid && !inv.HasItem(Outbreak.Inventory.ItemBehaviors.EvacQuizTabletBehavior.DefaultItemId)))
            {
                return true;
            }
        }

        return false;
    }

    private void OnCloseQuiz()
    {
        FlushTabletAnswersToBackend();

        if (_timerCoroutine != null)
        {
            StopCoroutine(_timerCoroutine);
            _timerCoroutine = null;
        }

        if (_openAnimCoroutine != null)
        {
            StopCoroutine(_openAnimCoroutine);
            _openAnimCoroutine = null;
        }
        if (_animPanelRect != null) _animPanelRect.localScale = Vector3.one;

        LastClosedFrame = Time.frameCount;
        LastToggleFrame = Time.frameCount;
        LastToggleUnscaledTime = Time.unscaledTime;
        EscapeInputCoordinator.UnregisterBlocker(this);
        SetPlayerInputLocked(false);
        RestoreExternalGameplayCanvases();
        _player = null;

        gameObject.SetActive(false);
    }

    private void FlushTabletAnswersToBackend()
    {
        if (!_isTabletSession || _tabletPendingQuestions.Count == 0) return;
        if (ApiManager.Instance == null) return;

        var questionsSnapshot = _tabletPendingQuestions.ToArray();
        var selectionsSnapshot = _tabletPendingSelections.ToArray();
        _tabletPendingQuestions.Clear();
        _tabletPendingSelections.Clear();

        _ = ApiManager.Instance.SubmitQuizAsync(
            $"evac_{DateTime.UtcNow.Ticks}",
            questionsSnapshot,
            selectionsSnapshot);
    }

    // ────────────────────────────────────────────────────────────────────────
    // Overlay, External HUD Suppression & Open Animation
    // ────────────────────────────────────────────────────────────────────────

    private void UpdateEvacStatusDisplay()
    {
        if (!_isTabletSession) return;

        var tm = Outbreak.Game.TaskManager.Instance;
        if (tm == null) return;

        float defenseTime = Mathf.Max(0f, tm.EvacDefenseTimer);
        int min = Mathf.FloorToInt(defenseTime / 60f);
        int sec = Mathf.FloorToInt(defenseTime % 60f);
        bool vaccineInZone = tm.IsVaccineInZone;

        if (txtEvacDefenseTimer != null)
        {
            txtEvacDefenseTimer.text = vaccineInZone
                ? $"HELICOPTER\n{min:D2}:{sec:D2}"
                : $"HELICOPTER\n{min:D2}:{sec:D2} (PAUSED)";
            txtEvacDefenseTimer.color = vaccineInZone
                ? new Color(0f, 0.95f, 0.65f, 1f)
                : new Color(1f, 0.72f, 0.2f, 1f);
        }

        if (txtEvacVaccineStatus != null)
        {
            txtEvacVaccineStatus.text = vaccineInZone
                ? "VACCINE: IN ZONE"
                : "VACCINE: OUT OF ZONE!";
            txtEvacVaccineStatus.color = vaccineInZone
                ? new Color(0f, 0.95f, 0.65f, 1f)
                : new Color(1f, 0.25f, 0.25f, 1f);
        }
    }

    private void ConfigureOverlayCanvas()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas != null)
        {
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.enabled = true;
            canvas.overrideSorting = true;
            canvas.sortingOrder = OverlaySortingOrder;
        }

        if (GetComponent<GraphicRaycaster>() == null)
        {
            gameObject.AddComponent<GraphicRaycaster>();
        }
    }

    private void HideExternalGameplayCanvases()
    {
        var allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < allCanvases.Length; i++)
        {
            Canvas c = allCanvases[i];
            if (c == null || !c.enabled) continue;
            if (c.transform == transform || c.transform.IsChildOf(transform) || transform.IsChildOf(c.transform))
                continue;
            if (c.renderMode != RenderMode.ScreenSpaceOverlay && c.renderMode != RenderMode.ScreenSpaceCamera)
                continue;
            if (OUTBREAK.UI.GamePauseUI.IsGamePaused
                && (c.GetComponentInParent<OUTBREAK.UI.GamePauseUI>() != null || c.GetComponentInChildren<OUTBREAK.UI.GamePauseUI>(true) != null))
                continue;

            c.enabled = false;
            if (!_hiddenExternalCanvases.Contains(c))
            {
                _hiddenExternalCanvases.Add(c);
            }
        }
    }

    private void RestoreExternalGameplayCanvases()
    {
        for (int i = 0; i < _hiddenExternalCanvases.Count; i++)
        {
            Canvas c = _hiddenExternalCanvases[i];
            if (c != null)
            {
                c.enabled = true;
            }
        }
        _hiddenExternalCanvases.Clear();
    }

    private void EnsureAnimationTargets()
    {
        if (_animPanelRect == null)
        {
            _animPanelRect = panelQuiz != null ? panelQuiz.GetComponent<RectTransform>() : GetComponent<RectTransform>();
        }

        if (_animCanvasGroup == null && _animPanelRect != null)
            _animCanvasGroup = _animPanelRect.GetComponent<CanvasGroup>();
        if (_animCanvasGroup == null)
            _animCanvasGroup = GetComponentInChildren<CanvasGroup>(true);
        if (_animCanvasGroup == null)
            _animCanvasGroup = GetComponent<CanvasGroup>();
        if (_animCanvasGroup == null)
        {
            GameObject targetObj = _animPanelRect != null ? _animPanelRect.gameObject : gameObject;
            _animCanvasGroup = targetObj.AddComponent<CanvasGroup>();
        }
    }

    private void PlayOpenAnimation()
    {
        EnsureAnimationTargets();

        if (_openAnimCoroutine != null)
        {
            StopCoroutine(_openAnimCoroutine);
            _openAnimCoroutine = null;
        }

        if (_animCanvasGroup != null)
        {
            _animCanvasGroup.interactable = true;
            _animCanvasGroup.blocksRaycasts = true;
        }

        if (gameObject.activeInHierarchy)
        {
            _openAnimCoroutine = StartCoroutine(AnimateOpenRoutine());
        }
        else
        {
            if (_animCanvasGroup != null) _animCanvasGroup.alpha = 1f;
            if (_animPanelRect != null) _animPanelRect.localScale = Vector3.one;
        }
    }

    private IEnumerator AnimateOpenRoutine()
    {
        const float startScale = 0.96f;
        if (_animCanvasGroup != null) _animCanvasGroup.alpha = 0f;
        if (_animPanelRect != null) _animPanelRect.localScale = new Vector3(startScale, startScale, 1f);

        float elapsed = 0f;
        while (elapsed < OpenAnimDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / OpenAnimDuration);
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);

            if (_animCanvasGroup != null) _animCanvasGroup.alpha = easeOut;
            if (_animPanelRect != null)
            {
                float s = Mathf.Lerp(startScale, 1f, easeOut);
                _animPanelRect.localScale = new Vector3(s, s, 1f);
            }
            yield return null;
        }

        if (_animCanvasGroup != null) _animCanvasGroup.alpha = 1f;
        if (_animPanelRect != null) _animPanelRect.localScale = Vector3.one;
        _openAnimCoroutine = null;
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
