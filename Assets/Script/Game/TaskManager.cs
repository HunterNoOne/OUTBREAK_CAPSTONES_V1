using System;
using System.Collections;
using System.Collections.Generic;
using Fusion;
using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Game
{
    public enum MatchAct
    {
        All = -1,             // Kích hoạt trong mọi Hồi
        Lobby = 0,
        Act1_Power = 1,       // Hồi 1: Máy phát điện chính + Máy biến áp chính + E-Box
        Act2_Labs = 2,        // Hồi 2: Đông Lạnh (phân tích mẫu) & Kỹ Thuật (điều áp + mật khẩu cửa)
        Act3_Vaccine = 3,     // Hồi 3: Điều chế vaccine tại phòng pha chế
        Evacuation = 4,       // Sơ tán: Mang vaccine tới bãi đáp trực thăng
        End = 5               // Kết thúc trận
    }

    /// <summary>
    ///   + TaskManager.Tasks.cs: Quản lý danh mục nhiệm vụ, OOP ActTaskMatcher & đồng bộ mạng.
    ///   + TaskManager.Acts.cs: Các mục tiêu theo Hồi (Mẫu virus, Tài liệu, Vaccine, Sơ tán).
    ///   + TaskManager.Sabotage.cs: Phân hệ phá hoại E-Box & giật dây điện.
    ///   + TaskManager.CameraSlime.cs: Phân hệ ném slime làm mờ camera an ninh.
    /// </summary>
    public partial class TaskManager : NetworkBehaviour
    {
        public static TaskManager Instance { get; private set; }

        [Header("Match Progression (GDD 7.0)")]
        [Networked] private MatchAct NetworkedCurrentAct { get; set; } = MatchAct.Act1_Power;
        [Networked] private float NetworkedMatchTimer { get; set; } = 1500f; // 25 phút = 1500 giây

        private MatchAct _localCurrentAct = MatchAct.Act1_Power;
        public MatchAct CurrentAct
        {
            get => (Object != null && Object.IsValid) ? NetworkedCurrentAct : _localCurrentAct;
            set
            {
                _localCurrentAct = value;
                if (Object != null && Object.IsValid && HasStateAuthority) NetworkedCurrentAct = value;
            }
        }

        private float _localMatchTimer = 1500f;
        public float MatchTimer
        {
            get => (Object != null && Object.IsValid) ? NetworkedMatchTimer : _localMatchTimer;
            set
            {
                _localMatchTimer = value;
                if (Object != null && Object.IsValid && HasStateAuthority) NetworkedMatchTimer = value;
            }
        }

        // ── Legacy Compatibility Variables ──
        [Networked] private int NetworkedRequiredTotalTasks { get; set; } = 4;
        [Networked] private int NetworkedCompletedTasks { get; set; } = 0;
        [Networked] private NetworkBool NetworkedIsGameWon { get; set; }
        [Networked] private NetworkBool NetworkedIsGameLost { get; set; }

        private int _localRequiredTotalTasks = 4;
        public int RequiredTotalTasks
        {
            get => (Object != null && Object.IsValid) ? NetworkedRequiredTotalTasks : _localRequiredTotalTasks;
            set
            {
                _localRequiredTotalTasks = value;
                if (Object != null && Object.IsValid && HasStateAuthority) NetworkedRequiredTotalTasks = value;
            }
        }

        public int TotalTasks => RequiredTotalTasks;

        private int _localCompletedTasks = 0;
        public int CompletedTasks
        {
            get => (Object != null && Object.IsValid) ? NetworkedCompletedTasks : _localCompletedTasks;
            set
            {
                _localCompletedTasks = value;
                if (Object != null && Object.IsValid && HasStateAuthority) NetworkedCompletedTasks = value;
            }
        }

        private bool _localIsGameWon;
        public bool IsGameWon
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsGameWon : _localIsGameWon;
            set
            {
                _localIsGameWon = value;
                if (Object != null && Object.IsValid && HasStateAuthority) NetworkedIsGameWon = value;
            }
        }

        private bool _localIsGameLost;
        public bool IsGameLost
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsGameLost : _localIsGameLost;
            set
            {
                _localIsGameLost = value;
                if (Object != null && Object.IsValid && HasStateAuthority) NetworkedIsGameLost = value;
            }
        }

        [Header("Deadlines Dự Kiến (Giây Đã Trôi Qua)")]
        [SerializeField] private float act1Deadline = 360f;    // 06:00
        [SerializeField] private float act2Deadline = 720f;    // 12:00
        [SerializeField] private float act3Deadline = 1140f;   // 19:00
        [SerializeField] private float totalMatchTime = 1500f; // 25:00

        [Header("Endgame Win UI Prefabs (Gắn Thủ Công)")]
        [Tooltip("Prefab màn hình chiến thắng phe Survivor/DCA (SurvivorVictoryScreen).")]
        [SerializeField] private SurvivorVictoryUI survivorVictoryPrefab;
        [Tooltip("Prefab màn hình chiến thắng phe Infected (WinScreenUI).")]
        [SerializeField] private WinScreenUI infectedWinPrefab;

        private ChangeDetector _changeDetector;
        private float _overdueTickTimer = 0f;
        private float _survivorCheckTimer = 0f;
        private const float SURVIVOR_CHECK_INTERVAL = 0.5f; // Tối ưu: Quét mỗi 0.5s thay vì mỗi tick 60Hz

        // Events
        public event Action<MatchAct> OnActChanged;
        public event Action<GameTaskObject> OnTaskCompleted;
        public event Action<GameTaskObject> OnTaskReopened;
        public event Action OnAllTasksCompleted;
        public event Action<List<GameTaskObject>> OnTasksActivated;
        public event Action<List<GameTaskObject>> OnLocalTasksChanged;
        public event Action<GameTaskObject, string> OnLocalTaskCompleted;
        public event Action<GameTaskObject, string> OnLocalTaskReopened;

        public float ElapsedTime => Mathf.Max(0f, totalMatchTime - MatchTimer);

        /// <summary>true khi scene có MatchFlowManager điều phối task theo giai đoạn.</summary>
        public bool IsPhaseMode => MatchFlowManager.Instance != null && MatchFlowManager.Instance.DrivesTasks;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); return; }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            base.Despawned(runner, hasState);
            InvalidateSortedTasksCache();
            if (Instance == this) Instance = null;
        }

        public override void Spawned()
        {
            Debug.Log($"[TaskManager] Spawned! HasStateAuthority: {HasStateAuthority}");
            InvalidateSortedTasksCache();
            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);

            if (HasStateAuthority)
            {
                MatchTimer = totalMatchTime;
                CurrentAct = MatchAct.Act1_Power;
                RequiredTotalTasks = 4;
                CompletedTasks = 0;
                IsGameWon = false;
                IsGameLost = false;

                StartCoroutine(WaitAndInitMatchTasks());
                StartCoroutine(PreloadEvacQuizPoolRoutine());
            }
            else
            {
                // Client load scene xin Host đồng bộ nhiệm vụ & bộ câu hỏi Quiz Sơ Tán
                StartCoroutine(ClientSyncRoutine());
                RPC_RequestEvacQuizPoolSync();
            }

            if (CurrentAct == MatchAct.Evacuation)
            {
                EvacuationHUD.EnsureInstance();
            }
        }

        public override void FixedUpdateNetwork()
        {
            TickCameraSlimeFixedUpdate();

            if (!HasStateAuthority || IsGameWon || IsGameLost) return;

            // 1. Đếm ngược thời gian trận đấu
            if (CurrentAct != MatchAct.Lobby && CurrentAct != MatchAct.End)
            {
                MatchTimer -= Runner.DeltaTime;
                if (MatchTimer < 0f) MatchTimer = 0f;

                // 2. Kiểm tra phạt trễ hạn EXP cho Infected
                CheckOverduePenalty();

                // 3. Kiểm tra tự động chuyển Hồi 1 sang Hồi 2:
                // Cần tất cả các mục tiêu bắt buộc (Máy cấp điện, Máy biến áp 1 & 2) đã xong
                if (CurrentAct == MatchAct.Act1_Power)
                {
                    bool allMandatoryDone = AreAllMandatoryTasksDoneForCurrentAct();
                    if (allMandatoryDone)
                    {
                        AdvanceToAct(MatchAct.Act2_Labs);
                    }
                }

                // 4. Kiểm tra điều kiện hết giờ trận đấu (25:00)
                if (MatchTimer <= 0f)
                {
                    TriggerInfectedWin("25 minutes elapsed! The helicopter can no longer reach the research facility.", Outbreak.Game.MatchEndReason.TimeUp);
                }

                // 5. Kiểm tra nếu tất cả Survivor gục (chạy theo chu kỳ để tối ưu CPU)
                _survivorCheckTimer += Runner.DeltaTime;
                if (_survivorCheckTimer >= SURVIVOR_CHECK_INTERVAL)
                {
                    _survivorCheckTimer = 0f;
                    CheckAllSurvivorsDowned();
                }

                // 6. Xử lý tiến trình Giai đoạn Sơ tán
                if (CurrentAct == MatchAct.Evacuation)
                {
                    TickEvacuationNetwork();
                }
            }
        }

        public override void Render()
        {
            if (_changeDetector == null) return;

            foreach (var change in _changeDetector.DetectChanges(this))
            {
                switch (change)
                {
                    case nameof(CurrentAct):
                    case "NetworkedCurrentAct":
                        if (CurrentAct == MatchAct.Evacuation)
                        {
                            EvacuationHUD.EnsureInstance();
                        }
                        OnActChanged?.Invoke(CurrentAct);
                        if (!IsPhaseMode)
                        {
                            UpdateActTasks(CurrentAct);
                            if (Object != null && Object.IsValid && !HasStateAuthority)
                            {
                                RPC_RequestTaskSync();
                            }
                        }
                        break;
                    case nameof(IsGameWon):
                    case "NetworkedIsGameWon":
                        if (IsGameWon) OnGameWonLocal();
                        break;
                    case nameof(IsGameLost):
                    case "NetworkedIsGameLost":
                        if (IsGameLost) OnGameLostLocal();
                        break;
                    case nameof(CurrentEvacState):
                        if (CurrentAct == MatchAct.Evacuation)
                        {
                            EvacuationHUD.EnsureInstance();
                        }
                        OnEvacStateChanged?.Invoke(CurrentEvacState);
                        break;
                    case nameof(SelectedHelipadIndex):
                        OnHelipadSelected?.Invoke(SelectedHelipadIndex);
                        break;
                    case nameof(IsEvacContested):
                        OnEvacContestedChanged?.Invoke(IsEvacContested);
                        break;
                }
            }
        }

        // ── Tiến trình & Phạt trễ hạn ────────────────────────────────────────

        private void CheckOverduePenalty()
        {
            float deadline = GetActDeadline(CurrentAct);
            if (ElapsedTime > deadline && CurrentAct != MatchAct.Evacuation)
            {
                _overdueTickTimer += Runner.DeltaTime;
                if (_overdueTickTimer >= 60f)
                {
                    _overdueTickTimer = 0f;
                    AddExpToAllInfected(10f);
                    Debug.Log($"<color=#FF5555>[TaskManager] Trễ hạn Hồi {(int)CurrentAct}! Đã cộng +10 EXP cho Infected.</color>");
                }
            }
            else
            {
                _overdueTickTimer = 0f;
            }
        }

        private float GetActDeadline(MatchAct act)
        {
            return act switch
            {
                MatchAct.Act1_Power => act1Deadline,
                MatchAct.Act2_Labs => act2Deadline,
                MatchAct.Act3_Vaccine => act3Deadline,
                _ => totalMatchTime
            };
        }

        private void CheckAllSurvivorsDowned()
        {
            // Gục chưa phải thua: Survivor gục còn maxIncapacitationTime (~30s) để được cứu, hết giờ mới bị
            // chuyển hoá (ConvertIntoInfected đổi role sang Infected). Infected chỉ thắng khi trận từng có
            // Survivor mà giờ không còn ai mang role Survivor (đã bị chuyển hoá hết hoặc rời phòng).
            int survivors = 0;
            foreach (var ps in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (ps != null && (ps.IsSurvivor || ps.IsDCA)) survivors++;
            }

            if (survivors > _maxSurvivorsSeen) _maxSurvivorsSeen = survivors;

            if (survivors == 0 && _maxSurvivorsSeen > 0)
            {
                TriggerInfectedWin("All Survivors have been converted into Infected!");
            }
        }

        /// <summary>
        /// Chuyển sang Hồi tiếp theo và thưởng +60 EXP cho Infected
        /// </summary>
        public void AdvanceToAct(MatchAct nextAct)
        {
            if (CurrentAct >= nextAct) return;

            if (Object != null && Object.IsValid && !HasStateAuthority)
            {
                RPC_RequestAdvanceToAct(nextAct);
                return;
            }

            CurrentAct = nextAct;

            // Khi bước sang Hồi 2: Điện tổng kế thừa từ Hồi 1 và random E-Box phòng Tech Room
            if (nextAct == MatchAct.Act2_Labs)
            {
                if (PowerGridManager.Instance != null)
                {
                    PowerGridManager.Instance.IsMainGeneratorOnline = true;
                    PowerGridManager.Instance.IsMainTransformerOnline = true;
                    PowerGridManager.Instance.EvaluateGrid();
                }

                var techRoom = RoomPowerZone.AllRooms.Find(r => r != null && r.RoomID == "TechRoom");
                if (techRoom != null && (techRoom.Object == null || techRoom.HasStateAuthority))
                {
                    techRoom.RandomizeEBoxStates();
                }
            }

            // Thưởng +60 EXP cho Infected để cân bằng sức mạnh
            AddExpToAllInfected(60f);

            Debug.Log($"<color=#00FFA3>[TaskManager] === BƯỚC SANG {GetActTitle(CurrentAct)}! Thưởng +60 EXP cho Infected. ===</color>");

            if (CurrentAct == MatchAct.Evacuation)
            {
                EvacuationHUD.EnsureInstance();
            }

            OnActChanged?.Invoke(CurrentAct);
            if (!IsPhaseMode) UpdateActTasks(CurrentAct);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestAdvanceToAct(MatchAct nextAct)
        {
            AdvanceToAct(nextAct);
        }

        public string GetActTitle(MatchAct act)
        {
            return act switch
            {
                MatchAct.Act1_Power => "ACT 1: RESTORE POWER GRID & TRANSFORMERS",
                MatchAct.Act2_Labs => "ACT 2: ANALYZE SAMPLES & GATHER DOCUMENTS",
                MatchAct.Act3_Vaccine => "ACT 3: SYNTHESIZE COMPLETE VACCINE",
                MatchAct.Evacuation => "EVACUATION PHASE: HELIPAD",
                _ => "MATCH CONCLUDED"
            };
        }

        // ── Kết thúc trận đấu (Thắng / Thua) ──────────────────────────────────

        public void TriggerGameWin()
        {
            if (!HasStateAuthority || IsGameWon || IsGameLost) return;

            CompletedTasks = 4;
            BroadcastMatchSummarySnapshot();

            IsGameWon = true;
            CurrentAct = MatchAct.End;
            Debug.Log("<color=#00FFA3>>>> NGĂN DỊCH CHIẾN THẮNG! Trực thăng đã cứu toàn đội! <<<</color>");
            MatchStatsTracker.GetOrCreate()
                .SubmitMatchResultOnce(MatchResult.ContainmentWin, MatchEndReason.VaccineDelivered, ElapsedTime);
        }

        public void TriggerInfectedWin(string reason = "", MatchEndReason endReason = MatchEndReason.AllSurvivorsDown)
        {
            if (!HasStateAuthority || IsGameWon || IsGameLost) return;

            BroadcastMatchSummarySnapshot();

            MatchStatsTracker.GetOrCreate()
                .SubmitMatchResultOnce(MatchResult.OutbreakWin, endReason, ElapsedTime);

            // Ghi trước IsGameLost để client đọc được cùng lúc khi hiện màn thắng.
            InfectedWinReason = string.IsNullOrEmpty(reason) ? "" : reason;
            VictoryTrackIndex = WinScreenUI.ChooseVictoryTrackIndex(); // Host chọn 1 bài → mọi máy phát cùng bài
            IsGameLost = true;
            CurrentAct = MatchAct.End;
            Debug.Log($"<color=#FF5555>>>> DỊCH BỆNH CHIẾN THẮNG! Lý do: {reason} <<<</color>");
        }

        private void BroadcastMatchSummarySnapshot()
        {
            MatchStatsTracker tracker = MatchStatsTracker.GetOrCreate();
            MatchSummarySnapshot snapshot = tracker.BuildSummarySnapshot(CompletedTasks, TotalTasks);
            if (snapshot == null) return;

            if (Object != null && Object.IsValid)
            {
                string payload = SerializeCompactSnapshot(snapshot);
                RPC_SyncMatchSummary(payload);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_SyncMatchSummary(string payload)
        {
            if (string.IsNullOrEmpty(payload)) return;
            MatchSummarySnapshot snapshot = DeserializeCompactSnapshot(payload);
            if (snapshot != null)
                MatchStatsTracker.ApplySyncedSnapshot(snapshot);
        }

        private static string SerializeCompactSnapshot(MatchSummarySnapshot s)
        {
            var sb = new System.Text.StringBuilder(256);
            sb.Append(SanitizeField(s.MapName)).Append('|')
              .Append(s.DurationSeconds).Append('|')
              .Append(s.CompletedTasks).Append('|')
              .Append(s.TotalTasks).Append('|')
              .Append(s.SurvivorsAlive).Append('|')
              .Append(s.InfectedCount).Append('|')
              .Append(SanitizeField(s.MvpName)).Append('|')
              .Append(SanitizeField(s.MvpReason));

            if (s.Players != null)
            {
                for (int i = 0; i < s.Players.Count; i++)
                {
                    PlayerSummaryEntry p = s.Players[i];
                    if (p == null) continue;
                    sb.Append('\n')
                      .Append(SanitizeField(p.Username)).Append(';')
                      .Append(SanitizeField(p.StartingRole)).Append(';')
                      .Append(SanitizeField(p.FinalRole)).Append(';')
                      .Append(p.TasksCompleted).Append(';')
                      .Append(p.Rescues).Append(';')
                      .Append(p.DownsInflicted).Append(';')
                      .Append(p.ConversionsInflicted).Append(';')
                      .Append(p.LeftEarly ? '1' : '0');
                }
            }

            return sb.ToString();
        }

        private static MatchSummarySnapshot DeserializeCompactSnapshot(string payload)
        {
            string[] lines = payload.Split('\n');
            if (lines.Length == 0) return null;

            string[] head = lines[0].Split('|');
            if (head.Length < 8) return null;

            var snapshot = new MatchSummarySnapshot
            {
                MapName = head[0],
                DurationSeconds = ParseIntSafe(head[1]),
                CompletedTasks = ParseIntSafe(head[2]),
                TotalTasks = ParseIntSafe(head[3]),
                SurvivorsAlive = ParseIntSafe(head[4]),
                InfectedCount = ParseIntSafe(head[5]),
                MvpName = head[6],
                MvpReason = head[7],
                Players = new System.Collections.Generic.List<PlayerSummaryEntry>()
            };

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrEmpty(lines[i])) continue;
                string[] cols = lines[i].Split(';');
                if (cols.Length < 8) continue;

                snapshot.Players.Add(new PlayerSummaryEntry
                {
                    Username = cols[0],
                    StartingRole = cols[1],
                    FinalRole = cols[2],
                    TasksCompleted = ParseIntSafe(cols[3]),
                    Rescues = ParseIntSafe(cols[4]),
                    DownsInflicted = ParseIntSafe(cols[5]),
                    ConversionsInflicted = ParseIntSafe(cols[6]),
                    LeftEarly = cols[7] == "1"
                });
            }

            return snapshot;
        }

        private static string SanitizeField(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Replace("|", "/").Replace(";", ",").Replace("\n", " ").Replace("\r", string.Empty);
        }

        private static int ParseIntSafe(string s) => int.TryParse(s, out int v) ? v : 0;

        private void OnGameWonLocal()
        {
            OnAllTasksCompleted?.Invoke();
            ShowEndgameUI(true);
        }

        private void OnGameLostLocal()
        {
            ShowEndgameUI(false);
        }

        private void ShowEndgameUI(bool survivorWin)
        {
            if (survivorWin)
            {
                var victoryUI = Outbreak.UI.SurvivorVictoryUI.EnsureInstance(survivorVictoryPrefab);
                if (victoryUI != null)
                {
                    victoryUI.ShowVictory(SelectedHelipadIndex, ElapsedTime);
                    return;
                }

                var fallbackWinUI = WinScreenUI.GetOrCreate(infectedWinPrefab);
                if (fallbackWinUI != null)
                {
                    fallbackWinUI.Show(MatchOutcome.ContainmentWin);
                }
                return;
            }

            // Infected thắng: màn key art + nhạc, Host đưa cả phòng về Lobby sau đếm ngược (TaskManager.Outbreak.cs).
            ShowOutbreakEndgame();
        }

        public static void AddExpToAllInfected(float exp)
        {
            foreach (var ps in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (ps != null && ps.IsInfected)
                {
                    ps.AddEvolutionPoints(exp);
                }
            }
        }
    }
}
