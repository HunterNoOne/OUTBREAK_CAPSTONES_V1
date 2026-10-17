using Fusion;
using UnityEngine;
using Outbreak.Game;
using OUTBREAK.Game;

namespace Outbreak.Interaction
{
    /// <summary>
    /// Máy phát điện cần nạp nhiên liệu:
    /// - Nạp đủ 3 lần đầu → hoàn thành nhiệm vụ phụ + bật điện toàn map.
    /// - Sau đó mỗi lần nạp thêm 1 item → duy trì điện thêm [fuelDurationSeconds] giây.
    /// - Khi hết nhiên liệu → điện tắt, tối trở lại.
    /// </summary>
    public class FuelGeneratorInteractable : NetworkInteractableObject
    {
        [Header("Fuel Settings")]
        [SerializeField] private string requiredItemId = "item_energy";
        [SerializeField] private int maxFuelNeeded = 3;                  // Số lần nạp để hoàn thành quest
        [SerializeField] private float fuelDurationSeconds = 180f;       // Mỗi lần nạp duy trì bao lâu (giây)

        [Header("Visual & Audio Feedback")]
        [SerializeField] private GameObject activeVFX;
        [SerializeField] private AudioSource runningAudio;
        [SerializeField] private AudioSource insertFuelAudio;

        // ── Networked State ─────────────────────────────────────────────
        [Networked] public int NetworkedTotalFuelAdded { get; set; }      // Tổng số fuel đã nạp (tính quest)
        [Networked] public NetworkBool NetworkedQuestCompleted { get; set; } // Quest đã hoàn thành chưa
        [Networked] public TickTimer NetworkedFuelTimer { get; set; }     // Bộ đếm hết nhiên liệu
        [Networked] private TickTimer PowerCutCooldown { get; set; }

        public const float PowerCutHoldSeconds = Outbreak.Infected.InfectedSabotage.Duration; // đủ 3 nhát đập
        public const float PowerCutDrainSeconds = 90f;
        public const float PowerCutCooldownSeconds = 45f;
        public const float PowerCutExp = 15f;

        // ── Convenience Properties ──────────────────────────────────────
        /// <summary>true khi generator đang chạy (có điện)</summary>
        public bool IsRunning => (Object != null && Object.IsValid && Runner != null) && NetworkedFuelTimer.IsRunning && !NetworkedFuelTimer.Expired(Runner);

        public bool QuestCompleted => (Object != null && Object.IsValid) && (bool)NetworkedQuestCompleted;

        private bool _lastRunningState = false;

        public override InteractType InteractionType
        {
            get
            {
                PlayerState local = PlayerState.FindLocalPlayer();
                return local != null && local.IsInfected ? InteractType.Hold : interactionType;
            }
        }

        public override float HoldDuration => PowerCutHoldSeconds;

        private void Awake()
        {
            interactionType = InteractType.Instant;
            promptMessage = "Nạp Nhiên Liệu";
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _);
            if (state != null && state.IsInfected)
            {
                if (!IsSpawnedAndRunning()) return "Máy chưa có điện";
                if (!PowerCutReady())
                {
                    float left = PowerCutCooldown.RemainingTime(Runner) ?? 0f;
                    return $"Cắt điện đang hồi ({Mathf.CeilToInt(left)}s)";
                }
                if (stunned)
                    return string.Empty;
                return "Giữ [E] Cắt nguồn điện";
            }

            bool running = IsRunning;
            float remaining = (running && Runner != null) ? (NetworkedFuelTimer.RemainingTime(Runner) ?? 0f) : 0f;

            if (!QuestCompleted)
            {
                // Giai đoạn nạp quest
                int filled = (Object != null && Object.IsValid) ? Mathf.Min((int)NetworkedTotalFuelAdded, maxFuelNeeded) : 0;
                if (player?.Inventory?.HasItem(requiredItemId, out int _) == true)
                    return $"[E] Nạp Nhiên Liệu ({filled}/{maxFuelNeeded})";
                else
                    return $"Cần '{requiredItemId}' ({filled}/{maxFuelNeeded})";
            }
            else
            {
                // Giai đoạn duy trì
                if (running)
                {
                    string timeStr = FormatTime(remaining);
                    if (player?.Inventory?.HasItem(requiredItemId, out int _) == true)
                        return $"[E] Nạp thêm nhiên liệu (còn {timeStr})";
                    else
                        return $"Điện đang chạy — còn {timeStr}";
                }
                else
                {
                    if (player?.Inventory?.HasItem(requiredItemId, out int _) == true)
                        return $"⚠ HẾT ĐIỆN — [E] Nạp nhiên liệu!";
                    else
                        return $"⚠ HẾT ĐIỆN — Cần '{requiredItemId}'!";
                }
            }
        }

        public override bool CanInteract(PlayerController player)
        {
            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _)
                && state != null && state.IsInfected)
                return !state.IsIncapacitated && !stunned && IsSpawnedAndRunning() && PowerCutReady();

            if (player == null || player.Inventory == null) return false;

            // Luôn cho phép nạp nếu có item, kể cả sau quest (để duy trì điện)
            var taskObj = GetComponent<Outbreak.Game.GameTaskObject>();
            if (taskObj != null && !taskObj.IsTaskActive && !NetworkedQuestCompleted)
            {
                // Nếu đang ở Hồi 1 thì máy cấp điện luôn hợp lệ
                if (TaskManager.Instance != null && TaskManager.Instance.CurrentAct != MatchAct.Act1_Power)
                    return false;
            }

            if (!player.Inventory.HasItem(requiredItemId, out int _)) return false;
            // Không nạp khi đang còn nhiều thời gian (chỉ áp dụng sau khi quest hoàn thành)
            if (NetworkedQuestCompleted)
            {
                float remaining = NetworkedFuelTimer.IsRunning ? (NetworkedFuelTimer.RemainingTime(Runner) ?? 0f) : 0f;
                if (remaining > fuelDurationSeconds * 0.8f) return false; // Chỉ cho nạp khi còn dưới 80%
            }
            return true;
        }

        public override void OnInteract(PlayerController player)
        {
            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _)
                && state != null && state.IsInfected)
            {
                CutPower(state, stunned);
                return;
            }

            if (player == null || player.Inventory == null) return;
            if (!player.Inventory.HasItem(requiredItemId, out int _)) return;

            RPC_SubmitFuel(player.Object.Id);
        }

        private void CutPower(PlayerState state, bool stunned)
        {
            if (!HasStateAuthority || state == null) return;
            if (state.IsIncapacitated || stunned) return;
            if (!IsSpawnedAndRunning() || !PowerCutReady()) return;

            float remaining = NetworkedFuelTimer.RemainingTime(Runner) ?? 0f;
            float next = remaining - PowerCutDrainSeconds;
            NetworkedFuelTimer = next <= 0.5f
                ? TickTimer.None
                : TickTimer.CreateFromSeconds(Runner, next);
            PowerCutCooldown = TickTimer.CreateFromSeconds(Runner, PowerCutCooldownSeconds);
            state.AddEvolutionPoints(PowerCutExp);
            NoiseManager.Instance?.MakeNoise(transform.position, 40f, NoiseType.GeneratorFail);
            Debug.Log($"[FuelGenerator] Infected cắt nguồn. Điện còn {Mathf.Max(0f, next):0}s.");
        }

        private bool IsSpawnedAndRunning()
        {
            return Object != null && Object.IsValid && IsRunning;
        }

        private bool PowerCutReady()
        {
            return Object != null && Object.IsValid && Runner != null && PowerCutCooldown.ExpiredOrNotRunning(Runner);
        }

        [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
        public void RPC_SubmitFuel(NetworkId playerId)
        {
            var playerObj = Runner.FindObject(playerId);
            if (playerObj == null) return;

            var pController = playerObj.GetComponent<PlayerController>();
            if (pController == null || pController.Inventory == null) return;

            if (!pController.Inventory.HasItem(requiredItemId, out int itemIndex)) return;

            bool wasRunning = IsRunning;
            int fuelBefore = NetworkedTotalFuelAdded;

            // Trừ item
            pController.Inventory.ConsumeItem(itemIndex, 1);
            NetworkedTotalFuelAdded++;

            // Gia hạn timer (cộng thêm thời gian)
            float currentRemaining = NetworkedFuelTimer.IsRunning ? (NetworkedFuelTimer.RemainingTime(Runner) ?? 0f) : 0f;
            NetworkedFuelTimer = TickTimer.CreateFromSeconds(Runner, currentRemaining + fuelDurationSeconds);

            RPC_PlayInsertFuelSound();

            Debug.Log($"[FuelGenerator] Nạp thêm 1 {requiredItemId}. Tổng: {NetworkedTotalFuelAdded}. Điện còn: {currentRemaining + fuelDurationSeconds:F0}s");

            bool powerRestored = !wasRunning && fuelBefore > 0;

            // Hoàn thành quest lần đầu
            if (!NetworkedQuestCompleted && NetworkedTotalFuelAdded >= maxFuelNeeded)
            {
                NetworkedQuestCompleted = true;

                var taskObj = GetComponent<Outbreak.Game.GameTaskObject>();
                taskObj?.ReportComplete();

                Outbreak.Game.PowerGridManager.Instance?.EvaluateGrid();

                if (!powerRestored)
                    Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, 40f, Outbreak.Game.NoiseType.GeneratorComplete);
                Debug.Log("[FuelGenerator] ✅ Nhiệm vụ cấp điện hoàn thành! Điện được bật lần đầu.");
            }

            if (powerRestored)
                Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, 40f, Outbreak.Game.NoiseType.PowerRestored);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayInsertFuelSound()
        {
            if (insertFuelAudio != null) insertFuelAudio.Play();
        }

        public override void Render()
        {
            SyncPowerState();
        }

        private void Update()
        {
            // Chỉ gọi SyncPowerState khi Object đã được Spawned (Valid)
            if (Object != null && Object.IsValid)
                SyncPowerState();
        }

        private void SyncPowerState()
        {
            // Guard: chỉ truy cập Networked property khi đã Spawned
            if (Object == null || !Object.IsValid) return;

            bool running = IsRunning;

            // VFX & Audio
            if (activeVFX != null) activeVFX.SetActive(running);
            if (runningAudio != null)
            {
                if (running && !runningAudio.isPlaying) runningAudio.Play();
                else if (!running && runningAudio.isPlaying) runningAudio.Stop();
            }

            // Cập nhật trạng thái cho PowerGridManager khi trạng thái cấp nhiên liệu thay đổi
            if (running != _lastRunningState)
            {
                _lastRunningState = running;
                if (PowerGridManager.Instance != null)
                {
                    PowerGridManager.Instance.IsMainGeneratorOnline = running;
                }
            }
        }

        private static string FormatTime(float seconds)
        {
            int m = Mathf.FloorToInt(seconds / 60);
            int s = Mathf.FloorToInt(seconds % 60);
            return m > 0 ? $"{m}m{s:D2}s" : $"{s}s";
        }
    }
}
