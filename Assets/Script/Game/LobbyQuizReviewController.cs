using System;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyQuizReviewController : MonoBehaviour
{
    [Header("Root")]
    [SerializeField] private GameObject modalRoot;
    [SerializeField] private Button openButton;
    [SerializeField] private Button closeButton;

    [Header("Stats View")]
    [SerializeField] private GameObject statsView;
    [SerializeField] private TMP_Text accuracyText;
    [SerializeField] private TMP_Text answeredText;
    [SerializeField] private TMP_Text wrongCountText;
    [SerializeField] private TMP_Text categoryBreakdownText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button startPracticeButton;
    [SerializeField] private Button startReviewButton;
    [SerializeField] private Button refreshStatsButton;

    [Header("Question View")]
    [SerializeField] private GameObject questionView;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private Button[] optionButtons;
    [SerializeField] private TMP_Text[] optionLabels;

    [Header("Result View")]
    [SerializeField] private GameObject resultView;
    [SerializeField] private TMP_Text resultSummaryText;
    [SerializeField] private Button backToStatsButton;

    private QuizSessionData _activeSession;
    private int[] _selectedIndexes;
    private int _currentIndex;
    private bool _isReviewMode;
    private bool _isBusy;

    private void Awake()
    {
        if (openButton != null) openButton.onClick.AddListener(OpenModal);
        if (closeButton != null) closeButton.onClick.AddListener(CloseModal);
        if (startPracticeButton != null) startPracticeButton.onClick.AddListener(OnStartPracticeClicked);
        if (startReviewButton != null) startReviewButton.onClick.AddListener(OnStartReviewClicked);
        if (refreshStatsButton != null) refreshStatsButton.onClick.AddListener(OnRefreshStatsClicked);
        if (backToStatsButton != null) backToStatsButton.onClick.AddListener(OnRefreshStatsClicked);

        if (optionButtons != null)
        {
            for (int i = 0; i < optionButtons.Length; i++)
            {
                int capturedIndex = i;
                if (optionButtons[i] != null)
                    optionButtons[i].onClick.AddListener(() => OnOptionSelected(capturedIndex));
            }
        }

        if (modalRoot != null) modalRoot.SetActive(false);
    }

    public void OpenModal()
    {
        if (openButton != null) openButton.gameObject.SetActive(false);
        if (modalRoot != null) modalRoot.SetActive(true);
        _ = LoadStatsAsync();
    }

    public void CloseModal()
    {
        if (modalRoot != null) modalRoot.SetActive(false);
        if (openButton != null) openButton.gameObject.SetActive(true);
    }

    private void OnRefreshStatsClicked() => _ = LoadStatsAsync();

    private void OnStartPracticeClicked() => _ = StartPracticeAsync();

    private void OnStartReviewClicked() => _ = StartReviewAsync();

    private async Task LoadStatsAsync()
    {
        if (_isBusy) return;
        _isBusy = true;
        ShowOnly(statsView);
        SetStatus("Loading quiz statistics...");

        try
        {
            var api = ApiManager.Instance;
            if (api == null)
            {
                SetStatus("ApiManager not found.");
                return;
            }

            var stats = await api.GetUserQuizStatsAsync();
            if (stats == null)
            {
                SetStatus("Sign in required to load quiz statistics.");
                if (startReviewButton != null) startReviewButton.interactable = false;
                return;
            }

            if (accuracyText != null) accuracyText.text = $"Accuracy: {stats.accuracyRate:0.##}%";
            if (answeredText != null) answeredText.text = $"Answered: {stats.totalCorrect}/{stats.totalAnswered}";
            if (wrongCountText != null) wrongCountText.text = $"To Review: {stats.pendingWrongCount}";
            if (categoryBreakdownText != null) categoryBreakdownText.text = FormatCategoryStats(stats.categoryStats);

            bool hasWrong = stats.pendingWrongCount > 0;
            if (startReviewButton != null) startReviewButton.interactable = hasWrong;
            SetStatus(hasWrong ? "Ready to review missed questions." : "Great job! No missed questions left to review.");
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async Task StartPracticeAsync()
    {
        if (_isBusy) return;
        _isBusy = true;
        SetStatus("Loading practice quiz...");

        try
        {
            var api = ApiManager.Instance;
            if (api == null)
            {
                SetStatus("ApiManager not found.");
                return;
            }

            var session = await api.GetQuizSessionAsync(string.Empty, true, 10);
            if (session == null || session.questions == null || session.questions.Length == 0)
            {
                SetStatus("No practice questions available right now.");
                return;
            }

            BeginSession(session, isReviewMode: false);
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async Task StartReviewAsync()
    {
        if (_isBusy) return;
        _isBusy = true;
        SetStatus("Loading review questions...");

        try
        {
            var api = ApiManager.Instance;
            if (api == null)
            {
                SetStatus("ApiManager not found.");
                return;
            }

            var session = await api.GetReviewQuizSessionAsync(10);
            if (session == null || session.questions == null || session.questions.Length == 0)
            {
                SetStatus("No missed questions available to review.");
                if (startReviewButton != null) startReviewButton.interactable = false;
                return;
            }

            BeginSession(session, isReviewMode: true);
        }
        finally
        {
            _isBusy = false;
        }
    }

    private void BeginSession(QuizSessionData session, bool isReviewMode)
    {
        _activeSession = session;
        _isReviewMode = isReviewMode;
        _selectedIndexes = new int[session.questions.Length];
        Array.Fill(_selectedIndexes, -1);
        _currentIndex = 0;

        ShowOnly(questionView);
        RenderCurrentQuestion();
    }

    private void RenderCurrentQuestion()
    {
        if (_activeSession == null || _currentIndex >= _activeSession.questions.Length) return;

        var q = _activeSession.questions[_currentIndex];
        if (progressText != null)
            progressText.text = $"Question {_currentIndex + 1}/{_activeSession.questions.Length} • {q.category}";

        if (questionText != null)
            questionText.text = q.question;

        if (optionButtons == null || optionLabels == null) return;

        for (int i = 0; i < optionButtons.Length; i++)
        {
            bool hasOption = q.options != null && i < q.options.Length;
            if (optionButtons[i] != null) optionButtons[i].gameObject.SetActive(hasOption);
            if (hasOption && i < optionLabels.Length && optionLabels[i] != null)
                optionLabels[i].text = q.options[i];
        }
    }

    private void OnOptionSelected(int optionIndex)
    {
        if (_isBusy || _activeSession == null || _currentIndex >= _activeSession.questions.Length) return;

        _selectedIndexes[_currentIndex] = optionIndex;
        _currentIndex++;

        if (_currentIndex < _activeSession.questions.Length)
        {
            RenderCurrentQuestion();
            return;
        }

        _ = SubmitReviewAsync();
    }

    private async Task SubmitReviewAsync()
    {
        if (_isBusy || _activeSession == null) return;
        _isBusy = true;

        try
        {
            var api = ApiManager.Instance;
            if (api == null) return;

            var response = await api.SubmitQuizAsync(
                _activeSession.sessionId,
                _activeSession.questions,
                _selectedIndexes);

            ShowOnly(resultView);
            if (resultSummaryText != null && response != null)
            {
                resultSummaryText.text = _isReviewMode
                    ? $"Review Complete: {response.correctCount}/{response.totalCount} correct.\n" +
                      "Correctly answered questions have been cleared from your review list."
                    : $"Practice Complete: {response.correctCount}/{response.totalCount} correct.\n" +
                      "Your accuracy stats and missed questions list have been updated.";
            }
        }
        finally
        {
            _isBusy = false;
        }
    }

    private void ShowOnly(GameObject activeView)
    {
        if (statsView != null) statsView.SetActive(statsView == activeView);
        if (questionView != null) questionView.SetActive(questionView == activeView);
        if (resultView != null) resultView.SetActive(resultView == activeView);
    }

    private void SetStatus(string message)
    {
        if (statusText != null) statusText.text = message;
    }

    private static string FormatCategoryStats(UserCategoryStatData[] stats)
    {
        if (stats == null || stats.Length == 0) return "No category statistics yet.";

        var sb = new StringBuilder();
        foreach (var item in stats)
        {
            sb.AppendLine($"• {item.category}: {item.correct}/{item.answered} ({item.accuracyRate:0.#}%)");
        }
        return sb.ToString().TrimEnd();
    }
}
