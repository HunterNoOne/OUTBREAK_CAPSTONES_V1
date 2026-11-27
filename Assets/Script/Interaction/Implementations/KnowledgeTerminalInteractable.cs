using Fusion;
using UnityEngine;
using Outbreak.Interaction;

/// <summary>
/// Trạm Kiến Thức Y Tế trong map (Knowledge Terminal).
/// Người chơi bấm phím E để mở giao diện Quiz 10 câu (30s/câu).
/// Kế thừa IInteractable + NetworkBehaviour để đồng bộ trạng thái qua mạng.
/// </summary>
public class KnowledgeTerminalInteractable : NetworkBehaviour, IInteractable
{
    // ── Inspector Settings ────────────────────────────────────────────────
    [Header("Terminal Settings")]
    [Tooltip("Chủ đề câu hỏi lọc từ API (để trống = random)")]
    [SerializeField] private string quizCategory = "";

    [Tooltip("Số lần tối đa mỗi nhân vật có thể dùng terminal này trong 1 trận")]
    [SerializeField] private int maxUsesPerPlayer = 1;

    [Tooltip("Thời gian chờ (giây) trước khi terminal sẵn sàng lại cho người chơi khác")]
    [SerializeField] private float globalCooldownSeconds = 60f;

    [Header("Visual Feedback")]
    [SerializeField] private Renderer terminalRenderer;  // Renderer của model terminal
    [SerializeField] private Material matReady;          // Màu xanh: sẵn sàng
    [SerializeField] private Material matCooldown;       // Màu vàng: đang chờ

    // ── Networked State ───────────────────────────────────────────────────
    /// <summary>
    /// Tick Photon Fusion khi terminal hoạt động lại (=0 nghĩa là sẵn sàng).
    /// </summary>
    [Networked] private int CooldownEndTick { get; set; }

    // ── Local Player State ────────────────────────────────────────────────
    private int _localUsesThisMatch = 0;

    // ── QuizUI Reference ──────────────────────────────────────────────────
    private QuizUIController _quizUI;

    // ─────────────────────────────────────────────────────────────────────
    // IInteractable Implementation
    // ─────────────────────────────────────────────────────────────────────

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

        // Tìm QuizUIController trong Scene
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

        // Host đặt cooldown (tính từ tick hiện tại)
        if (HasStateAuthority)
        {
            int cooldownTicks = Mathf.RoundToInt(globalCooldownSeconds / Runner.DeltaTime);
            CooldownEndTick = Runner.Tick + cooldownTicks;
        }

        // Cập nhật visual ngay lập tức trên local
        UpdateVisual();

        // Mở UI Quiz
        _quizUI.OpenQuiz(player, quizCategory);
        Debug.Log($"[KnowledgeTerminal] Opened quiz for player. Uses this match: {_localUsesThisMatch}/{maxUsesPerPlayer}");

        // TODO: Ideally we should report complete when quiz actually finishes successfully.
        // For now, we report complete when it's accessed, or if there's a callback we should use it.
        // Assuming we report complete when interacted for now, or check if QuizUIController has a callback.
        // Let's add a callback if possible, or just complete it here.
        var taskObj = GetComponent<Outbreak.Game.GameTaskObject>();
        if (taskObj != null)
        {
            // Note: If you want it to complete only when the player wins the quiz,
            // we should subscribe to a quiz completion event or pass an action.
            // But currently the plan says "Thêm gọi GetComponent<GameTaskObject>()?.ReportComplete() khi quiz hoàn thành."
            // Assuming we just call it here for now or if we can pass a callback to OpenQuiz.
            _quizUI.onQuizCompleted = () => taskObj.ReportComplete();
        }
    }

    public void OnHoldProgress(PlayerController player, float progress) { /* Không dùng (Instant) */ }

    public void OnCancelInteract(PlayerController player) { /* Không dùng (Instant) */ }

    // ─────────────────────────────────────────────────────────────────────
    // Networking & Visual
    // ─────────────────────────────────────────────────────────────────────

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
