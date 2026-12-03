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

    [Networked] private int CooldownEndTick { get; set; }

    private int _localUsesThisMatch = 0;
    private QuizUIController _quizUI;

    public InteractType InteractionType => InteractType.Instant;
    public float HoldDuration => 0f;

    public string GetInteractionPrompt(PlayerController player)
    {
        if (_localUsesThisMatch >= maxUsesPerPlayer)
            return $"Terminal used maximum {maxUsesPerPlayer} times this match.";

        if (IsOnCooldown())
            return "Terminal refreshing... (Please wait)";

        return "[E] Access Medical Knowledge Terminal";
    }

    public bool CanInteract(PlayerController player)
    {
        if (player == null) return false;

        var taskObj = GetComponent<Outbreak.Game.GameTaskObject>();
        if (taskObj != null && !taskObj.IsTaskActive) return false;

        if (_localUsesThisMatch >= maxUsesPerPlayer) return false;
        if (IsOnCooldown()) return false;
        return true;
    }

    public void OnInteract(PlayerController player)
    {
        if (!CanInteract(player)) return;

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
            return;
        }

        _localUsesThisMatch++;

        if (HasStateAuthority)
        {
            int cooldownTicks = Mathf.RoundToInt(globalCooldownSeconds / Runner.DeltaTime);
            CooldownEndTick = Runner.Tick + cooldownTicks;
        }

        UpdateVisual();

        _quizUI.OpenQuiz(player, quizCategory);
        Debug.Log($"[KnowledgeTerminal] Opened quiz for player. Uses this match: {_localUsesThisMatch}/{maxUsesPerPlayer}");

        var taskObj = GetComponent<Outbreak.Game.GameTaskObject>();
        if (taskObj != null)
        {
            _quizUI.onQuizCompleted = () => taskObj.ReportComplete();
        }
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
