using System;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using OUTBREAK.Game;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace Outbreak.Game
{
    public enum MatchState : byte
    {
        Briefing = 0,   // Đầu trận: hiện vai trò + mục tiêu, chưa có task nào bật
        Playing = 1,    // Đang chơi các giai đoạn (PhaseIndex)
        Extraction = 2, // Đã có Vaccine: mang tới điểm thoát và giữ đủ thời gian
        Ended = 3
    }

    public enum MatchResult : byte
    {
        None = 0,
        ContainmentWin = 1, // Survivor + DCA thắng
        OutbreakWin = 2     // Infected thắng
    }

    public enum MatchEndReason : byte
    {
        None = 0,
        VaccineDelivered = 1,
        AllSurvivorsDown = 2,
        TimeUp = 3
    }

    /// <summary>
    /// Một giai đoạn trong trận. Mỗi giai đoạn bật một nhóm task (pool), bắt buộc hoàn thành
    /// requiredCount task trong số đó để sang giai đoạn kế tiếp.
    /// </summary>
    [Serializable]
    public class MatchPhaseDefinition
    {
        [Tooltip("VD: 'KHÔI PHỤC ĐIỆN'")]
        public string title = "PHASE";

        [Tooltip("Mục tiêu hiện cho Survivor & DCA")]
        [TextArea(1, 3)] public string survivorObjective = "Complete objectives";

        [Tooltip("Mục tiêu hiện cho Infected")]
        [TextArea(1, 3)] public string infectedObjective = "Stop the Survivors";

        [Tooltip("Câu dẫn truyện hiện trên banner khi giai đoạn bắt đầu")]
        [TextArea(1, 3)] public string storyLine = "";

        [Tooltip("Tất cả task có thể xuất hiện trong giai đoạn này")]
        public List<GameTaskObject> taskPool = new List<GameTaskObject>();

        [Tooltip("Tổng số task bật trong giai đoạn. Task có tick 'isMandatory' luôn được bật, phần còn lại random từ pool. 0 = bật tất cả.")]
        [Min(0)] public int activeCount = 0;

        [Tooltip("Số task cần hoàn thành để qua giai đoạn. 0 = tất cả task đã bật.")]
        [Min(0)] public int requiredCount = 0;

        [Tooltip("EXP cộng cho mỗi Infected khi giai đoạn này hoàn thành (giúp Infected theo kịp nhịp trận).")]
        [Min(0f)] public float infectedEvolutionBonus = 0f;

        [Tooltip("Bán kính tiếng ồn báo cho Infected tại vị trí task cuối cùng khi giai đoạn hoàn thành. 0 = tắt.")]
        [Min(0f)] public float completionNoiseRadius = 0f;

        [Tooltip("Gọi trên MỌI client khi giai đoạn bắt đầu (bật đèn, mở cửa trang trí, đổi nhạc...).")]
        public UnityEvent onStarted = new UnityEvent();

        [Tooltip("Gọi trên MỌI client khi giai đoạn hoàn thành.")]
        public UnityEvent onCompleted = new UnityEvent();
    }

    /// <summary>
    /// Điều phối toàn bộ một trận đấu: Briefing → các Giai đoạn → Extraction → Kết thúc.
    /// Host là nguồn sự thật duy nhất; client chỉ nhận state qua [Networked] và đổi UI.
    ///
    /// SETUP: đặt 1 GameObject trong scene map có NetworkObject + MatchFlowManager,
    /// điền danh sách phases, gán ExtractionZone. Khi có component này, TaskManager
    /// chuyển sang chế độ "theo giai đoạn" thay vì random 3 task.
    /// </summary>
    public class MatchFlowManager : NetworkBehaviour
    {
        public static MatchFlowManager Instance { get; private set; }

        [Header("Match Timing")]
        [SerializeField] private float briefingSeconds = 12f;
        [SerializeField] private float matchDurationSeconds = 900f;
        [Tooltip("Số giây trở về Lobby sau khi trận kết thúc")]
        [SerializeField] private float returnToLobbyDelay = 8f;

        [Header("Match History")]
        [SerializeField] private string mapId;
        [SerializeField] private string mapName;

        [Header("Phases")]
        [SerializeField] private List<MatchPhaseDefinition> phases = new List<MatchPhaseDefinition>();

        [Header("Extraction (sau khi pha xong Vaccine)")]
        [SerializeField] private ExtractionZone extractionZone;
        [SerializeField] private string vaccineItemId = "item_vaccine_ultra";
        [Tooltip("Bỏ tick nếu muốn chỉ cần Survivor đứng trong vùng (không cần cầm Vaccine).")]
        [SerializeField] private bool extractionRequiresVaccine = true;
        [SerializeField] private float extractionHoldSeconds = 20f;
        [Tooltip("Tốc độ mất tiến độ thoát khi không còn ai giữ vùng (giây tiến độ / giây).")]
        [SerializeField] private float extractionDecayPerSecond = 0.5f;
        [TextArea(1, 3)] [SerializeField] private string extractionSurvivorObjective = "Bring the Vaccine to the Extraction Point and hold the zone";
        [TextArea(1, 3)] [SerializeField] private string extractionInfectedObjective = "Stop the Vaccine carrier before they extract";
        [SerializeField] private UnityEvent onExtractionStarted = new UnityEvent();

        [Header("Lose Conditions")]
        [Tooltip("Infected thắng ngay khi không còn Survivor nào đứng được (tất cả gục hoặc đã bị chuyển hoá).")]
        [SerializeField] private bool outbreakWinWhenAllSurvivorsDown = true;
        [Tooltip("Khi hết giờ mà vẫn có người mang Vaccine trong vùng thoát → cho đá hiệp phụ tới khi họ rời vùng.")]
        [SerializeField] private bool allowOvertimeDuringExtraction = true;

        [Networked] public MatchState State { get; private set; }
        [Networked] public int PhaseIndex { get; private set; }
        [Networked] public TickTimer BriefingTimer { get; private set; }
        [Networked] public TickTimer MatchTimer { get; private set; }
        [Networked] public float ExtractionProgress { get; private set; }
        [Networked] public NetworkBool IsOvertime { get; private set; }
        [Networked] public MatchResult Result { get; private set; }
        [Networked] public MatchEndReason EndReason { get; private set; }
        [Networked] public int StartingSurvivorCount { get; private set; }
        /// <summary>Host chọn 1 bài nhạc Infected thắng → mọi client phát cùng bài.</summary>
        [Networked] private int VictoryTrackIndex { get; set; }

        // Thống kê cho màn tổng kết cuối trận
        [Networked] public int StatSurvivorsConverted { get; private set; }
        [Networked] public float StatMatchSeconds { get; private set; }

        /// <summary>Đổi State hoặc PhaseIndex (mọi client).</summary>
        public event Action OnFlowChanged;
        /// <summary>Trận kết thúc (mọi client).</summary>
        public event Action<MatchResult, MatchEndReason> OnMatchEnded;

        public IReadOnlyList<MatchPhaseDefinition> Phases => phases;
        public int PhaseCount => phases.Count;
        public float ExtractionHoldSeconds => extractionHoldSeconds;
        public ExtractionZone Extraction => extractionZone;

        public MatchPhaseDefinition CurrentPhase =>
            State == MatchState.Playing && PhaseIndex >= 0 && PhaseIndex < phases.Count ? phases[PhaseIndex] : null;

        public float RemainingMatchSeconds =>
            Runner != null && MatchTimer.IsRunning ? Mathf.Max(0f, MatchTimer.RemainingTime(Runner) ?? 0f) : matchDurationSeconds;

        public float RemainingBriefingSeconds =>
            Runner != null && BriefingTimer.IsRunning ? Mathf.Max(0f, BriefingTimer.RemainingTime(Runner) ?? 0f) : 0f;

        private ChangeDetector _changeDetector;
        private float _survivorCheckTimer;
        private bool _endHandledLocally;
        private int _lastStartedPhaseLocal = -1;
        private MatchState _lastStateLocal = MatchState.Briefing;
        private Vector3 _lastCompletedTaskPosition;
        private readonly HashSet<PlayerRef> _convertedSurvivors = new HashSet<PlayerRef>();
        private readonly HashSet<PlayerRef> _startingSurvivors = new HashSet<PlayerRef>();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>TaskManager hỏi để biết có chuyển sang chế độ giai đoạn hay không.</summary>
        public bool DrivesTasks => isActiveAndEnabled && phases.Count > 0;

        public override void Spawned()
        {
            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);

            if (HasStateAuthority)
            {
                State = MatchState.Briefing;
                PhaseIndex = -1;
                Result = MatchResult.None;
                EndReason = MatchEndReason.None;
                BriefingTimer = TickTimer.CreateFromSeconds(Runner, briefingSeconds);
            }

            _lastStateLocal = State;
            OnFlowChanged?.Invoke();
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            switch (State)
            {
                case MatchState.Briefing:
                    TickBriefing();
                    break;
                case MatchState.Playing:
                    TickSurvivorChecks();
                    TickTimeLimit(false);
                    break;
                case MatchState.Extraction:
                    TickSurvivorChecks();
                    bool carrierInZone = TickExtraction();
                    TickTimeLimit(carrierInZone);
                    break;
            }
        }

        // ── Host: Briefing ────────────────────────────────────────────────

        private void TickBriefing()
        {
            if (!BriefingTimer.Expired(Runner)) return;
            if (TaskManager.Instance == null || !TaskManager.Instance.TasksIndexed) return;

            _startingSurvivors.Clear();
            foreach (PlayerState p in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (p != null && p.IsSurvivor) _startingSurvivors.Add(p.Object.InputAuthority);
            }
            StartingSurvivorCount = _startingSurvivors.Count;

            MatchStatsTracker.GetOrCreate().BeginMatch(ResolvedMapId, ResolvedMapName);

            MatchTimer = TickTimer.CreateFromSeconds(Runner, matchDurationSeconds);
            StartPhase(0);
        }

        // ── Host: Phases ──────────────────────────────────────────────────

        private void StartPhase(int index)
        {
            if (index >= phases.Count)
            {
                StartExtraction();
                return;
            }

            MatchPhaseDefinition phase = phases[index];
            List<GameTaskObject> pool = phase.taskPool.Where(t => t != null).Distinct().ToList();

            // Task tick "isMandatory" luôn được bật; phần còn lại random cho đủ activeCount.
            int activeCount = phase.activeCount <= 0 ? pool.Count : Mathf.Min(phase.activeCount, pool.Count);
            System.Random rng = new System.Random();
            List<GameTaskObject> selected = pool.Where(t => t.isMandatory).ToList();
            foreach (GameTaskObject t in pool.Where(t => !t.isMandatory).OrderBy(_ => rng.Next()))
            {
                if (selected.Count >= activeCount) break;
                selected.Add(t);
            }

            int required = phase.requiredCount <= 0 ? selected.Count : Mathf.Min(phase.requiredCount, selected.Count);

            State = MatchState.Playing;
            PhaseIndex = index;

            TaskManager.Instance.SetPhaseTasks(selected, required);
            Debug.Log($"[MatchFlow] Bắt đầu giai đoạn {index + 1}/{phases.Count}: {phase.title} — bật {selected.Count} task, cần {required}.");

            // Giai đoạn không có task nào (cấu hình sai hoặc để trống) → bỏ qua để trận không bị kẹt.
            if (required == 0)
            {
                Debug.LogWarning($"[MatchFlow] Giai đoạn '{phase.title}' không có task, tự động bỏ qua.", this);
                CompletePhase();
            }
        }

        /// <summary>TaskManager (host) gọi sau mỗi task hoàn thành ở chế độ giai đoạn.</summary>
        public void HandleTaskCompleted(GameTaskObject task)
        {
            if (!HasStateAuthority || State != MatchState.Playing) return;
            if (task != null) _lastCompletedTaskPosition = task.transform.position;

            TaskManager tm = TaskManager.Instance;
            if (tm != null && tm.CompletedTasks >= tm.RequiredTotalTasks)
                CompletePhase();
        }

        private void CompletePhase()
        {
            MatchPhaseDefinition phase = CurrentPhase;
            if (phase != null)
            {
                RPC_PhaseCompleted(PhaseIndex);

                if (phase.infectedEvolutionBonus > 0f)
                {
                    foreach (PlayerState p in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
                    {
                        if (p != null && p.IsInfected) p.AddEvolutionPoints(phase.infectedEvolutionBonus);
                    }
                }

                if (phase.completionNoiseRadius > 0f && NoiseManager.Instance != null)
                {
                    NoiseManager.Instance.MakeNoise(_lastCompletedTaskPosition, phase.completionNoiseRadius, NoiseType.GeneratorComplete);
                }
            }

            StartPhase(PhaseIndex + 1);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PhaseCompleted(int phaseIndex)
        {
            if (phaseIndex >= 0 && phaseIndex < phases.Count)
                phases[phaseIndex].onCompleted?.Invoke();
        }

        // ── Host: Extraction ──────────────────────────────────────────────

        private void StartExtraction()
        {
            State = MatchState.Extraction;
            PhaseIndex = phases.Count;
            ExtractionProgress = 0f;
            TaskManager.Instance?.SetPhaseTasks(new List<GameTaskObject>(), 0);
            Debug.Log("[MatchFlow] Vaccine đã sẵn sàng → giai đoạn SƠ TÁN.");

            if (extractionZone == null)
            {
                Debug.LogWarning("[MatchFlow] Chưa gán ExtractionZone → Survivor thắng ngay khi xong giai đoạn cuối.", this);
                EndMatch(MatchResult.ContainmentWin, MatchEndReason.VaccineDelivered);
            }
        }

        /// <returns>true nếu đang có người hợp lệ trong vùng thoát</returns>
        private bool TickExtraction()
        {
            if (extractionZone == null) return false;

            bool anyCarrier = false;
            foreach (PlayerState p in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (p == null || !p.IsSurvivor || p.IsIncapacitated) continue;
                if (!extractionZone.Contains(p.transform.position)) continue;
                if (extractionRequiresVaccine)
                {
                    PlayerController pc = p.GetComponent<PlayerController>();
                    if (pc == null || pc.Inventory == null || !pc.Inventory.HasItem(vaccineItemId)) continue;
                }
                anyCarrier = true;
                break;
            }

            float dt = Runner.DeltaTime;
            ExtractionProgress = anyCarrier
                ? Mathf.Min(extractionHoldSeconds, ExtractionProgress + dt)
                : Mathf.Max(0f, ExtractionProgress - extractionDecayPerSecond * dt);

            if (ExtractionProgress >= extractionHoldSeconds)
                EndMatch(MatchResult.ContainmentWin, MatchEndReason.VaccineDelivered);

            return anyCarrier;
        }

        // ── Host: Lose conditions ─────────────────────────────────────────

        private void TickSurvivorChecks()
        {
            _survivorCheckTimer -= Runner.DeltaTime;
            if (_survivorCheckTimer > 0f) return;
            _survivorCheckTimer = 0.5f;

            int standing = 0;
            foreach (PlayerState p in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (p == null || !p.IsNetworkReady) continue;
                PlayerRef owner = p.Object.InputAuthority;
                if (p.IsSurvivor && !p.IsIncapacitated) standing++;
                if (p.IsInfected && _startingSurvivors.Contains(owner) && _convertedSurvivors.Add(owner))
                    StatSurvivorsConverted = _convertedSurvivors.Count;
            }

            // Không bao giờ kết thúc vì "hết Survivor" nếu đầu trận đã không có Survivor (test 1-2 người).
            if (outbreakWinWhenAllSurvivorsDown && StartingSurvivorCount > 0 && standing == 0)
                EndMatch(MatchResult.OutbreakWin, MatchEndReason.AllSurvivorsDown);
        }

        private void TickTimeLimit(bool carrierInZone)
        {
            if (!MatchTimer.Expired(Runner)) return;

            if (allowOvertimeDuringExtraction && State == MatchState.Extraction && (carrierInZone || ExtractionProgress > 0f))
            {
                IsOvertime = true;
                return;
            }

            EndMatch(MatchResult.OutbreakWin, MatchEndReason.TimeUp);
        }

        private void EndMatch(MatchResult result, MatchEndReason reason)
        {
            if (State == MatchState.Ended) return;
            StatMatchSeconds = matchDurationSeconds - RemainingMatchSeconds;
            Result = result;
            EndReason = reason;
            if (result == MatchResult.OutbreakWin)
                VictoryTrackIndex = Outbreak.UI.WinScreenUI.ChooseVictoryTrackIndex();
            State = MatchState.Ended;
            Debug.Log($"[MatchFlow] KẾT THÚC TRẬN: {result} ({reason})");

            MatchStatsTracker.GetOrCreate().SubmitMatchResultOnce(result, reason, StatMatchSeconds);
        }

        private string ResolvedMapId =>
            string.IsNullOrWhiteSpace(mapId) ? SceneManager.GetActiveScene().name : mapId;

        private string ResolvedMapName =>
            string.IsNullOrWhiteSpace(mapName) ? SceneManager.GetActiveScene().name : mapName;

        // ── All clients ───────────────────────────────────────────────────

        public override void Render()
        {
            if (_changeDetector == null) return;

            bool flowChanged = false;
            foreach (string change in _changeDetector.DetectChanges(this))
            {
                if (change == nameof(State) || change == nameof(PhaseIndex))
                    flowChanged = true;
            }

            if (!flowChanged) return;

            if (State == MatchState.Playing && PhaseIndex != _lastStartedPhaseLocal
                && PhaseIndex >= 0 && PhaseIndex < phases.Count)
            {
                _lastStartedPhaseLocal = PhaseIndex;
                phases[PhaseIndex].onStarted?.Invoke();
            }

            if (State == MatchState.Extraction && _lastStateLocal != MatchState.Extraction)
                onExtractionStarted?.Invoke();

            _lastStateLocal = State;
            OnFlowChanged?.Invoke();

            if (State == MatchState.Ended && !_endHandledLocally)
            {
                _endHandledLocally = true;
                HandleMatchEndedLocal();
            }
        }

        private void HandleMatchEndedLocal()
        {
            OnMatchEnded?.Invoke(Result, EndReason);

            PlayerState local = PlayerState.FindLocalPlayer(Runner);
            bool localIsInfected = local != null && local.IsInfected;
            var outcome = Result == MatchResult.OutbreakWin
                ? Outbreak.UI.MatchOutcome.OutbreakWin
                : Outbreak.UI.MatchOutcome.ContainmentWin;
            int track = Result == MatchResult.OutbreakWin ? VictoryTrackIndex : -1;

            Outbreak.UI.WinScreenUI.GetOrCreate()
                .Show(outcome, localIsInfected, BuildEndSubtitle(), returnToLobbyDelay, track);

            if (HasStateAuthority)
                Invoke(nameof(ReturnToLobby), returnToLobbyDelay);
        }

        private void ReturnToLobby() => NetWorkManager.Instance?.ReturnAllToLobby();

        /// <summary>Lý do kết thúc + một câu kiến thức y tế công cộng gắn với kết quả (Educational Insight).</summary>
        public string BuildEndSubtitle()
        {
            string reasonLine;
            string insight;
            switch (EndReason)
            {
                case MatchEndReason.VaccineDelivered:
                    reasonLine = "The Vaccine sample has been safely extracted. The outbreak is contained!";
                    insight = "Rapid coordination between responders and disease control shortens the time to a vaccine.";
                    break;
                case MatchEndReason.AllSurvivorsDown:
                    reasonLine = "No Survivors remain standing. The outbreak has spread across the facility.";
                    insight = "Prompt treatment of infected individuals breaks the chain of transmission.";
                    break;
                case MatchEndReason.TimeUp:
                    reasonLine = "Time's up! The outbreak has spiraled out of control.";
                    insight = "In an outbreak response, time is critical — delays allow the disease to spread.";
                    break;
                default:
                    return string.Empty;
            }

            int minutes = Mathf.FloorToInt(StatMatchSeconds / 60f);
            int seconds = Mathf.FloorToInt(StatMatchSeconds % 60f);
            return $"{reasonLine}\n<size=80%>Time: {minutes:00}:{seconds:00} · Survivors Converted: {StatSurvivorsConverted}/{StartingSurvivorCount}</size>\n<size=75%><i>💡 {insight}</i></size>";
        }

        /// <summary>Mục tiêu hiển thị cho người chơi theo vai.</summary>
        public string GetObjectiveFor(bool isInfected)
        {
            switch (State)
            {
                case MatchState.Briefing:
                    return isInfected ? "Prepare to hunt..." : "Get ready... Listen to instructions";
                case MatchState.Playing:
                    MatchPhaseDefinition p = CurrentPhase;
                    if (p == null) return string.Empty;
                    return isInfected ? p.infectedObjective : p.survivorObjective;
                case MatchState.Extraction:
                    return isInfected ? extractionInfectedObjective : extractionSurvivorObjective;
                default:
                    return string.Empty;
            }
        }
    }
}
