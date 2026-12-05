using Fusion;
using UnityEngine;
using Outbreak.Interaction;

public class KnowledgeTerminalInteractable : NetworkBehaviour, IInteractable
{
    [Header("Terminal Settings")]
    [Tooltip("Chủ đề câu hỏi lọc từ API (để trống = random)")]
    [SerializeField] private string quizCategory = "";

    [Tooltip("Số lần tối đa mỗi nhân vật có thể dùng terminal này trong 1 trận")]
    [SerializeField] private int maxUsesPerPlayer = 1;

    [Tooltip("Thời gian chờ (giây) trước khi terminal sẵn sàng lại cho người chơi khác")]
    [SerializeField] private float globalCooldownSeconds = 60f;

    [Header("Visual Feedback")]
    [SerializeField] private Renderer terminalRenderer;
    [SerializeField] private Material matReady;
    [SerializeField] private Material matCooldown;
    [SerializeField] private NetworkSessionMutex sessionMutex;

    [Networked] private int CooldownEndTick { get; set; }

    private int _localUsesThisMatch = 0;
    private QuizUIController _quizUI;
    private PlayerRef _activeSessionPlayer = PlayerRef.None;
    private bool _isLocalQuizOpen;

    public InteractType InteractionType => InteractType.Instant;
    public float HoldDuration => 0f;

    private void Awake()
    {
        if (sessionMutex == null) sessionMutex = GetComponent<NetworkSessionMutex>();
    }

    private void OnEnable()
    {
        if (sessionMutex != null)
            sessionMutex.OnLocalSessionLost += HandleLocalSessionLost;
    }

    private void OnDisable()
    {
        if (sessionMutex != null)
            sessionMutex.OnLocalSessionLost -= HandleLocalSessionLost;
        _isLocalQuizOpen = false;
        ReleaseSessionMutex();
    }

    private void OnDestroy()
    {
        if (sessionMutex != null)
            sessionMutex.OnLocalSessionLost -= HandleLocalSessionLost;
        _isLocalQuizOpen = false;
        ReleaseSessionMutex();
    }

    private void Update()
    {
        if (_isLocalQuizOpen && !QuizUIController.IsQuizOpen)
        {
            _isLocalQuizOpen = false;
            ReleaseSessionMutex();
        }
    }

    public string GetInteractionPrompt(PlayerController player)
    {
        if (_localUsesThisMatch >= maxUsesPerPlayer)
            return $"Terminal used maximum {maxUsesPerPlayer} times this match.";

        if (IsOnCooldown())
            return "Terminal refreshing... (Please wait)";

        if (sessionMutex != null && sessionMutex.IsOccupiedByOther(ResolvePlayerRef(player)))
            return NetworkSessionMutex.BusyPromptText;

        return "[E] Access Medical Knowledge Terminal";
    }

    public bool CanInteract(PlayerController player)
    {
        if (player == null) return false;

        var taskObj = GetComponent<Outbreak.Game.GameTaskObject>();
        if (taskObj != null && !taskObj.IsTaskActive) return false;

        if (_localUsesThisMatch >= maxUsesPerPlayer) return false;
        if (IsOnCooldown()) return false;
        if (sessionMutex != null && sessionMutex.IsOccupiedByOther(ResolvePlayerRef(player))) return false;
        return true;
    }

    public void OnInteract(PlayerController player)
    {
        if (!CanInteract(player)) return;

        if (sessionMutex != null)
        {
            PlayerRef localRef = ResolvePlayerRef(player);
            sessionMutex.RequestAcquire(localRef, granted =>
            {
                if (!granted)
                {
                    Outbreak.UI.ItemToastNotificationUI.ShowNotification(NetworkSessionMutex.BusyPromptText);
                    return;
                }
                if (!this || !CanInteract(player))
                {
                    sessionMutex.Release(localRef);
                    return;
                }
                _activeSessionPlayer = localRef;
                if (!OpenQuizInternal(player))
                {
                    ReleaseSessionMutex();
                }
            });
            return;
        }

        OpenQuizInternal(player);
    }

    private bool OpenQuizInternal(PlayerController player)
    {
        if (_quizUI == null)
            _quizUI = QuizUIController.Instance;

        if (_quizUI == null)
        {
#if UNITY_2023_1_OR_NEWER
            _quizUI = FindFirstObjectByType<QuizUIController>(FindObjectsInactive.Include);
#else
            _quizUI = FindObjectOfType<QuizUIController>(true);
#endif
        }

        if (_quizUI == null)
        {
            Debug.LogError("[KnowledgeTerminal] QuizUIController không tìm thấy trong scene! Hãy đảm bảo GameObject QuizCanvas (hoặc Prefab Quiz) đã được đưa vào Scene.");
            return false;
        }

        _localUsesThisMatch++;

        if (HasStateAuthority)
        {
            int cooldownTicks = Mathf.RoundToInt(globalCooldownSeconds / Runner.DeltaTime);
            CooldownEndTick = Runner.Tick + cooldownTicks;
        }

        UpdateVisual();

        _isLocalQuizOpen = true;
        _quizUI.OpenQuiz(player, quizCategory);
        Debug.Log($"[KnowledgeTerminal] Opened quiz for player. Uses this match: {_localUsesThisMatch}/{maxUsesPerPlayer}");

        var taskObj = GetComponent<Outbreak.Game.GameTaskObject>();
        if (taskObj != null)
        {
            _quizUI.onQuizCompleted = () =>
            {
                taskObj.ReportComplete();
                _isLocalQuizOpen = false;
                ReleaseSessionMutex();
            };
        }

        return true;
    }

    private void HandleLocalSessionLost()
    {
        _activeSessionPlayer = PlayerRef.None;
        _isLocalQuizOpen = false;
        if (_quizUI != null && QuizUIController.IsQuizOpen)
            _quizUI.ForceClose();
    }

    private void ReleaseSessionMutex()
    {
        if (sessionMutex != null && _activeSessionPlayer != PlayerRef.None)
        {
            PlayerRef holder = _activeSessionPlayer;
            _activeSessionPlayer = PlayerRef.None;
            sessionMutex.Release(holder);
        }
    }

    private static PlayerRef ResolvePlayerRef(PlayerController player)
    {
        if (player == null) return PlayerRef.None;
        if (player.Object != null && player.Object.IsValid && player.Object.InputAuthority != PlayerRef.None)
            return player.Object.InputAuthority;
        if (player.Runner != null)
            return player.Runner.LocalPlayer;
        return PlayerRef.None;
    }

    public void OnHoldProgress(PlayerController player, float progress) { }

    public void OnCancelInteract(PlayerController player) { }

    public override void Render()
    {
        UpdateVisual();
    }

    private bool IsOnCooldown()
    {
        if (Runner == null) return false;
        return CooldownEndTick > 0 && Runner.Tick < CooldownEndTick;
    }

    private void UpdateVisual()
    {
        if (terminalRenderer == null) return;
        terminalRenderer.material = IsOnCooldown() ? matCooldown : matReady;
    }
}
