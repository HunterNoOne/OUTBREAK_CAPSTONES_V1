using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Điều khiển toàn bộ vòng lặp giao diện Educational Quiz trong trận:
/// - Hiển thị 10 câu hỏi trắc nghiệm y tế (30 giây/câu)
/// - Đếm điểm, hiện kết quả sau mỗi câu
/// - Hiển thị màn hình Tổng Kết cuối bài
/// - Gọi RPC_AddSkillPoint(1) khi người chơi đạt >= 8/10 câu đúng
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
    [SerializeField] private Slider sliderTimer;             // Thanh đếm ngược 30s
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
    [SerializeField] private GameObject          panelPassedReward;    // Panel thưởng (ẩn khi fail)
    [SerializeField] private TextMeshProUGUI     txtRewardNotification;// "+1 ĐIỂM KỸ NĂNG TRONG TRẬN!"
    [SerializeField] private GameObject          panelFailedAdvice;    // Panel lời khuyên (ẩn khi pass)
    [SerializeField] private TextMeshProUGUI     txtFailedAdvice;
    [SerializeField] private Button              btnCloseQuiz;         // "QUAY LẠI TRẬN ĐẤU"

    // ────────────────────────────────────────────────────────────────────────
    // Constants
    // ────────────────────────────────────────────────────────────────────────
    private const int   QuestionCount  = 10;
    private const float TimerPerQuestion = 15f; // Đã chỉnh còn 15 giây/câu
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
    private int     _correctCount  = 0;
    private float   _timerRemaining;
    private bool    _answerLocked  = false;
    private Coroutine _timerCoroutine;

    // Cờ xác định phiên hiện tại mở từ Tablet nhiệm vụ sơ tán
    private bool _isTabletSession = false;

    // ────────────────────────────────────────────────────────────────────────
    // Singleton Instance
    // ────────────────────────────────────────────────────────────────────────
    public static QuizUIController Instance { get; private set; }

    /// <summary>
    /// Cho biết giao diện Quiz hiện tại có đang mở và hoạt động hay không.
    /// Dùng cho PlayerCamera nhận biết để giải phóng con trỏ chuột và ngừng xoay cam khi làm Quiz.
    /// </summary>
    public static bool IsQuizOpen { get; private set; }

    /// <summary>
    /// Frame đóng quiz gần nhất, giúp chặn GamePauseUI không bắt trúng phím ESC ở cùng frame.
    /// </summary>
    public static int LastClosedFrame { get; private set; } = -1;
    public static bool BlocksPause => IsQuizOpen || Time.frameCount == LastClosedFrame;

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
    /// Gọi từ KnowledgeTerminalInteractable.OnInteract().
    /// Fetch câu hỏi từ API rồi mở UI.
    /// </summary>
    /// <summary>
    /// Gọi từ KnowledgeTerminalInteractable.OnInteract() (Bàn học phòng Lab).
    /// Fetch câu hỏi từ API rồi mở UI.
    /// </summary>
    public async void OpenQuiz(PlayerController player, string category = "")
    {
        _isTabletSession = false;
        _player = player;
        onQuizCompleted = null; // Xóa callback cũ

        // Reset state cho bàn học
        _currentIndex    = 0;
        _correctCount    = 0;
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
        UpdateSkillBadge();

        if (txtQuestion != null) txtQuestion.text = "Đang tải câu hỏi...";
        
        _session = await ApiManager.Instance.GetQuizSessionAsync(category);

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
    /// Giữ nguyên tiến trình câu hỏi nếu đã mở trước đó, không reset lại từ đầu.
    /// </summary>
    public void OpenQuizFromTablet(PlayerController player, string category = "")
    {
        _isTabletSession = true;
        _player = player;

        SetPlayerInputLocked(true);

        gameObject.SetActive(true);
        if (panelQuiz != null && panelQuiz.transform.parent != null)
        {
            panelQuiz.transform.parent.gameObject.SetActive(true);
        }

        BindButtonEvents();
        UpdateSkillBadge();

        // Nếu đã có cache câu hỏi trong phiên này, tiếp tục câu đang dở
        if (_session != null && _questions != null && _questions.Length > 0)
        {
            if (_currentIndex < _questions.Length)
            {
                if (panelQuiz != null) panelQuiz.SetActive(true);
                if (panelFeedback != null) panelFeedback.SetActive(false);
                if (panelResult != null) panelResult.SetActive(false);

                ShowQuestion(_currentIndex);
                return;
            }
            else
            {
                // Đã làm xong toàn bộ câu
                FinishQuiz();
                return;
            }
        }

        // Nếu mở lần đầu -> Nạp trực tiếp bộ 10 câu hỏi chuẩn Authoritative Offline
        // Tuyệt đối không gọi API online động để tránh lệch bộ câu hỏi hoặc sai lệch đáp án giữa Client và StateAuthority
        if (panelQuiz != null) panelQuiz.SetActive(true);
        if (panelFeedback != null) panelFeedback.SetActive(false);
        if (panelResult != null) panelResult.SetActive(false);

        _currentIndex = 0;
        _correctCount = 0;

        _session = ApiManager.GetOfflineQuizSession();
        if (_session == null || _session.questions == null || _session.questions.Length != QuestionCount)
        {
            Debug.LogError("[QuizUI] Không thể nạp bộ 10 câu hỏi chuẩn Authoritative Offline cho Quiz Tablet Sơ Tán!");
            OnCloseQuiz();
            return;
        }

        _questions = _session.questions;
        _selectedIndexes = new int[_questions.Length];
        for (int i = 0; i < _selectedIndexes.Length; i++) _selectedIndexes[i] = -1;

        ShowQuestion(_currentIndex);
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

        var q = _questions[index];

        // Header
        txtQuestionIndex.text = $"Câu {index + 1} / {_questions.Length}";
        txtQuestion.text      = q.question;

        // Cập nhật 4 nút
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

        panelFeedback.SetActive(false);

        // Khởi động timer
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

        int qIndex = _currentIndex;
        _selectedIndexes[qIndex] = selectedIndex;

        var q        = _questions[qIndex];
        bool correct = selectedIndex == q.correctIndex;
        if (correct) _correctCount++;

        // Nếu đang trong phiên Quiz Sơ Tán, gửi RPC lên StateAuthority để điều chỉnh timer phòng thủ (+/- 10s)
        if (_isTabletSession)
        {
            var tm = Outbreak.Game.TaskManager.Instance;
            if (tm != null && tm.Object != null && tm.Object.IsValid)
            {
                tm.RPC_SubmitQuizAnswer(qIndex, selectedIndex);
            }
        }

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
        _currentIndex++;
        ShowQuestion(_currentIndex);
    }

    private async void FinishQuiz()
    {
        // Dừng timer nếu còn đang chạy
        if (_timerCoroutine != null) StopCoroutine(_timerCoroutine);

        // Gửi bài nộp lên server
        var result = await ApiManager.Instance.SubmitQuizAsync(
            _session.sessionId,
            _questions,
            _selectedIndexes);

        // Hiện màn hình kết quả
        panelQuiz.SetActive(false);
        panelFeedback.SetActive(false);
        panelResult.SetActive(true);

        txtResultScore.text = $"Đạt: {result.correctCount}/{result.totalCount} Câu Đúng";

        if (result.passed)
        {
            txtResultTitle.text = "XUẤT SẮC!";
            panelPassedReward.SetActive(true);
            panelFailedAdvice.SetActive(false);
            txtRewardNotification.text = "+1 ĐIỂM KỸ NĂNG TRONG TRẬN!\nHãy đến Bàn Chế Tạo để craft vật phẩm.";

            if (_player != null)
            {
                _player.RPC_AddSkillPoint(1);
                _player.RPC_MarkQuizCompleted();
            }

            UpdateSkillBadge();

            onQuizCompleted?.Invoke();
        }
        else
        {
            txtResultTitle.text = "TỔNG KẾT ĐÁNH GIÁ";
            panelPassedReward.SetActive(false);
            panelFailedAdvice.SetActive(true);

            if (txtFailedAdvice != null)
                txtFailedAdvice.text = $"Bạn đúng {result.correctCount}/10 câu.\nCần đạt {PassThreshold}/10 để nhận Điểm Kỹ Năng. Hãy ôn tập thêm!";
        }
    }

    private void Update()
    {
        // Bấm ESC để thoát Quiz giữa chừng
        bool escapePressed = false;
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            escapePressed = true;
        }

        if (gameObject.activeSelf && escapePressed)
        {
            OnCloseQuiz();
        }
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
        SetPlayerInputLocked(false);
        
        if (_player != null)
        {
            // Chỉ gọi RPC_LeaveDesk nếu KHÔNG PHẢI phiên mở từ Tablet
            if (!_isTabletSession)
            {
                _player.RPC_LeaveDesk();
            }
            _player = null;
        }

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

    private void UpdateSkillBadge()
    {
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
