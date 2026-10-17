using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;
using Outbreak.WireTask;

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
    /// Bộ Điều Khiển Tiến Trình Trận Đấu & Nhiệm Vụ Theo Hồi (Match & Act State Machine)
    /// - Quản lý 4 giai đoạn cốt truyện theo chuẩn GDD 7.0.
    /// - Đồng hồ trận đấu 25:00 (1500 giây) + Cơ chế phạt trễ hạn EXP cho Infected.
    /// - Tích hợp cây nguồn điện PowerGridManager, E-Box đôi và điều kiện liên hoàn.
    /// - Duy trì tương thích ngược 100% với TaskListUI, TaskNavigationGuide, WinScreenUI.
    /// </summary>
    public partial class TaskManager : NetworkBehaviour
    {
        public static TaskManager Instance { get; private set; }

        [Header("Match Progression (GDD 7.0)")]
        [Networked] private MatchAct NetworkedCurrentAct { get; set; } = MatchAct.Act1_Power;
        [Networked] private float NetworkedMatchTimer { get; set; } = 1500f; // 25 phút = 1500 giây
        [Networked] private NetworkBool NetworkedIsEvacOvertime { get; set; }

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

        private bool _localIsEvacOvertime;
        public bool IsEvacOvertime
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsEvacOvertime : _localIsEvacOvertime;
            set
            {
                _localIsEvacOvertime = value;
                if (Object != null && Object.IsValid && HasStateAuthority) NetworkedIsEvacOvertime = value;
            }
        }

        // ── Hồi 2 State ──
        [Networked] public NetworkBool IsColdStorageAnalyzed { get; set; }
        [Networked] public NetworkBool IsFinalDocsCollected { get; set; }

        // ── Hồi 3 State ──
        [Networked] public NetworkBool IsVaccineCrafted { get; set; }

        // ── Sơ Tán State ──
        [Networked] public int SelectedHelipadIndex { get; set; } = -1; // 0: Helipad A, 1: Helipad B
        [Networked] public float EvacDefenseProgress { get; set; } = 0f; // 0 -> 100%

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
        [SerializeField] private float act1Deadline = 360f;   // 06:00
        [SerializeField] private float act2Deadline = 720f;   // 12:00
        [SerializeField] private float act3Deadline = 1140f;  // 19:00
        [SerializeField] private float totalMatchTime = 1500f;// 25:00

        private ChangeDetector _changeDetector;
        private float _overdueTickTimer = 0f;
        private List<GameTaskObject> _allTasks = new List<GameTaskObject>();

        // Host: index các task đã tính điểm, chống cộng trùng khi 2 người cùng báo xong 1 task
        private readonly HashSet<int> _completedTaskIndices = new HashSet<int>();
        private readonly HashSet<int> _boxesBeingWired = new HashSet<int>();
        // Host: E-Box đã bị Infected phá (index theo SortedTasks), xoá khi nối dây xong
        private readonly HashSet<int> _sabotagedBoxes = new HashSet<int>();
        private readonly Dictionary<int, float> _eboxCutReadyAt = new Dictionary<int, float>();

        public const float EBoxCutCooldown = 45f;
        public const float EBoxCutExp = 15f;

        // Cần truy cập từ bên ngoài UI
        public List<GameTaskObject> ActiveTasks { get; private set; } = new List<GameTaskObject>();

        // Events
        public event Action<MatchAct> OnActChanged;
        public event Action<GameTaskObject> OnTaskCompleted;
        public event Action<GameTaskObject> OnTaskReopened;
        public event Action OnAllTasksCompleted;
        public event Action<List<GameTaskObject>> OnTasksActivated;

        public float ElapsedTime => Mathf.Max(0f, totalMatchTime - MatchTimer);

        /// <summary>true khi scene có MatchFlowManager điều phối task theo giai đoạn.</summary>
        public bool IsPhaseMode => MatchFlowManager.Instance != null && MatchFlowManager.Instance.DrivesTasks;

        /// <summary>Host: đã quét & sort xong toàn bộ task trong scene.</summary>
        public bool TasksIndexed { get; private set; }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); return; }
        }

        public override void Spawned()
        {
            Debug.Log($"[TaskManager] Spawned! HasStateAuthority: {HasStateAuthority}");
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
            }
            else
            {
                // Client load scene chậm hơn Host sẽ lỡ RPC_SyncActiveTasks → xin Host gửi lại
                RPC_RequestTaskSync();
            }
        }

        private IEnumerator WaitAndInitMatchTasks()
        {
            yield return new WaitForSeconds(0.5f);

            _allTasks = FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OrderBy(t => t.gameObject.name).ThenBy(t => t.transform.position.x).ToList();

            Debug.Log($"[TaskManager] Tìm thấy {_allTasks.Count} GameTaskObject(s). Khởi động Hồi 1.");
            TasksIndexed = true;

            // Chế độ theo giai đoạn: MatchFlowManager tự chọn task cho từng giai đoạn
            if (IsPhaseMode)
            {
                Debug.Log("[TaskManager] Có MatchFlowManager → chế độ giai đoạn, không chạy UpdateActTasks mặc định.");
                SetPhaseTasks(new List<GameTaskObject>(), 0);
                yield break;
            }

            UpdateActTasks(CurrentAct);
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

                // 3. Kiểm tra tự động chuyển Hồi 1 sang Hồi 2 khi máy phát + biến áp có điện
                if (CurrentAct == MatchAct.Act1_Power)
                {
                    if (PowerGridManager.Instance != null && PowerGridManager.Instance.IsMainPowerOnline)
                    {
                        AdvanceToAct(MatchAct.Act2_Labs);
                    }
                }

                // 4. Kiểm tra điều kiện hết giờ trận đấu (25:00)
                if (MatchTimer <= 0f && !IsEvacOvertime)
                {
                    TriggerInfectedWin("Hết 25 phút! Trực thăng không thể tiếp cận viện nghiên cứu.");
                }

                // 5. Kiểm tra nếu tất cả Survivor gục
                CheckAllSurvivorsDowned();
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
                        OnActChanged?.Invoke(CurrentAct);
                        if (!IsPhaseMode) UpdateActTasks(CurrentAct);
                        break;
                    case nameof(IsGameWon):
                    case "NetworkedIsGameWon":
                        if (IsGameWon) OnGameWonLocal();
                        break;
                    case nameof(IsGameLost):
                    case "NetworkedIsGameLost":
                        if (IsGameLost) OnGameLostLocal();
                        break;
                }
            }
        }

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
                if (ps != null && ps.IsSurvivor) survivors++;
            }

            if (survivors > _maxSurvivorsSeen) _maxSurvivorsSeen = survivors;

            if (survivors == 0 && _maxSurvivorsSeen > 0)
            {
                TriggerInfectedWin("Tất cả Survivor đã bị chuyển hoá thành Infected!");
            }
        }

        /// <summary>
        /// Chuyển sang Hồi tiếp theo và thưởng +60 EXP cho Infected
        /// </summary>
        public void AdvanceToAct(MatchAct nextAct)
        {
            if (!HasStateAuthority || CurrentAct >= nextAct) return;

            CurrentAct = nextAct;
            CompletedTasks = (int)nextAct - 1;

            // Thưởng +60 EXP cho Infected để cân bằng sức mạnh
            AddExpToAllInfected(60f);

            Debug.Log($"<color=#00FFA3>[TaskManager] === BƯỚC SANG {GetActTitle(CurrentAct)}! Thưởng +60 EXP cho Infected. ===</color>");

            OnActChanged?.Invoke(CurrentAct);
            if (!IsPhaseMode) UpdateActTasks(CurrentAct);
        }

        public string GetActTitle(MatchAct act)
        {
            return act switch
            {
                MatchAct.Act1_Power => "HỒI 1: KHỞI ĐỘNG NGUỒN ĐIỆN & BIẾN ÁP",
                MatchAct.Act2_Labs => "HỒI 2: PHÂN TÍCH MẪU & THU THẬP TÀI LIỆU",
                MatchAct.Act3_Vaccine => "HỒI 3: ĐIỀU CHẾ VACCINE HOÀN CHỈNH",
                MatchAct.Evacuation => "GIAI ĐOẠN SƠ TÁN: BÃI ĐÁP TRỰC THĂNG",
                _ => "KẾT THÚC TRẬN ĐẤU"
            };
        }

        private void UpdateActTasks(MatchAct act)
        {
            ActiveTasks.Clear();

            foreach (var t in _allTasks)
            {
                if (t == null) continue;

                // 1. Hạ tầng phòng (E-Boxes, cầu dao...): Luôn luôn active trong mọi Hồi
                if (t.category == TaskCategory.RoomInfrastructure || t.GetComponent<Outbreak.WireTask.EBoxInteraction>() != null)
                {
                    t.Activate();
                    continue; // Không chiếm chỗ trong danh sách mục tiêu chính của TaskListUI
                }

                // 2. Kiểm tra xem Task có thuộc về Hồi hiện tại hay không
                if (IsTaskForAct(t, act))
                {
                    t.Activate();
                    ActiveTasks.Add(t);
                }
                else
                {
                    t.Deactivate();
                }
            }

            Debug.Log($"[TaskManager] Đã kích hoạt {ActiveTasks.Count} nhiệm vụ cho {act}");
            OnTasksActivated?.Invoke(ActiveTasks);
        }

        public void SetPhaseTasks(List<GameTaskObject> tasks, int requiredCount)
        {
            if (!HasStateAuthority) return;
            CompletedTasks = 0;
            RequiredTotalTasks = requiredCount;
            ApplyActiveTasks(tasks);
        }

        private void ApplyActiveTasks(List<GameTaskObject> selectedTasks)
        {
            ActiveTasks.Clear();
            List<int> activeIndices = new List<int>();

            for (int i = 0; i < _allTasks.Count; i++)
            {
                var task = _allTasks[i];
                if (selectedTasks.Contains(task) && !_completedTaskIndices.Contains(i))
                {
                    task.Activate();
                    ActiveTasks.Add(task);
                    activeIndices.Add(i);
                }
                else
                {
                    task.Deactivate();
                }
            }

            RPC_SyncActiveTasks(activeIndices.ToArray());
            OnTasksActivated?.Invoke(ActiveTasks);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncActiveTasks(int[] activeTaskIndices)
        {
            if (HasStateAuthority) return;
            ApplySyncedTasks(activeTaskIndices, Array.Empty<int>(), Array.Empty<int>());
        }

        [Rpc(RpcSources.Proxies, RpcTargets.StateAuthority)]
        private void RPC_RequestTaskSync(RpcInfo info = default)
        {
            if (!TasksIndexed || info.Source == PlayerRef.None) return;

            List<int> active = new List<int>();
            for (int i = 0; i < _allTasks.Count; i++)
            {
                if (_allTasks[i] != null && _allTasks[i].IsTaskActive && !_completedTaskIndices.Contains(i))
                    active.Add(i);
            }

            RPC_SyncTasksTo(info.Source, active.ToArray(), _completedTaskIndices.ToArray(), _sabotagedBoxes.ToArray());
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncTasksTo([RpcTarget] PlayerRef target, int[] activeTaskIndices, int[] completedTaskIndices, int[] sabotagedBoxIndices)
        {
            if (HasStateAuthority) return;
            ApplySyncedTasks(activeTaskIndices, completedTaskIndices, sabotagedBoxIndices);
        }

        private void ApplySyncedTasks(int[] activeTaskIndices, int[] completedTaskIndices, int[] sabotagedBoxIndices)
        {
            _allTasks = FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OrderBy(t => t.gameObject.name).ThenBy(t => t.transform.position.x).ToList();

            foreach (int idx in completedTaskIndices)
            {
                if (idx >= 0 && idx < _allTasks.Count)
                    _allTasks[idx].AcknowledgeCompleted();
            }

            ActiveTasks.Clear();
            for (int i = 0; i < _allTasks.Count; i++)
            {
                if (activeTaskIndices.Contains(i))
                {
                    _allTasks[i].Activate();
                    ActiveTasks.Add(_allTasks[i]);
                }
                else
                {
                    _allTasks[i].Deactivate();
                }
            }

            foreach (int idx in sabotagedBoxIndices)
                TaskAtSortedIndex(idx)?.GetComponent<EBoxInteraction>()?.SetSabotaged(true);

            OnTasksActivated?.Invoke(ActiveTasks);
        }

        private bool IsTaskForAct(GameTaskObject t, MatchAct act)
        {
            string n = (t.displayName + " " + t.gameObject.name).ToLower();
            switch (act)
            {
                case MatchAct.Act1_Power:
                    // Hồi 1: Máy cấp điện (FuelGenerator), Máy phát điện số 1, 2, Máy biến áp
                    if (n.Contains("điều áp") || n.Contains("regulator") || n.Contains("kỹ thuật") || n.Contains("tech") || n.Contains("số 3"))
                        return false;
                    return n.Contains("cấp điện") || n.Contains("phát điện") || n.Contains("biến áp") || n.Contains("fuel") || n.Contains("transformer") || n.Contains("generator");

                case MatchAct.Act2_Labs:
                    // Hồi 2: Máy điều áp (cho phòng kỹ thuật), Phân tích mẫu đông lạnh, Mật khẩu phòng kỹ thuật, Tài liệu cuối
                    return n.Contains("đông lạnh") || n.Contains("kỹ thuật") || n.Contains("điều áp") || n.Contains("regulator") || n.Contains("phân tích") || n.Contains("mật khẩu") || n.Contains("tài liệu") || n.Contains("số 3");

                case MatchAct.Act3_Vaccine:
                    // Hồi 3: Pha chế vaccine hoàn chỉnh
                    return n.Contains("pha chế") || n.Contains("vaccine") || n.Contains("tổng hợp");

                case MatchAct.Evacuation:
                    // Giai đoạn sơ tán: Bãi đáp trực thăng
                    return n.Contains("sơ tán") || n.Contains("bãi đáp") || n.Contains("helipad");

                default:
                    return false;
            }
        }

        /// <summary>
        /// Kiểm tra xem toàn bộ các mục tiêu bắt buộc (isMandatory) của Hồi hiện tại đã hoàn thành hay chưa
        /// </summary>
        public bool AreAllMandatoryTasksDoneForCurrentAct()
        {
            var mandatory = ActiveTasks.FindAll(t => t != null && t.isMandatory);
            if (mandatory.Count == 0) return false;
            return mandatory.TrueForAll(t => t.IsCompleted);
        }

        // ── Báo cáo hoàn thành các mục tiêu theo Hồi ───────────────────────────────

        public void ReportColdStorageAnalyzed()
        {
            if (!HasStateAuthority)
            {
                RPC_ReportColdStorageAnalyzed();
                return;
            }

            IsColdStorageAnalyzed = true;
            Debug.Log("[TaskManager] Đã hoàn thành Task Phân Tích Mẫu Virus (Phòng Đông Lạnh)!");
            CheckAct2Completion();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReportColdStorageAnalyzed()
        {
            ReportColdStorageAnalyzed();
        }

        public void ReportFinalDocsCollected()
        {
            if (!HasStateAuthority)
            {
                RPC_ReportFinalDocsCollected();
                return;
            }

            IsFinalDocsCollected = true;
            Debug.Log("[TaskManager] Đã thu thập Tài Liệu Cuối & Trang Bị (Phòng Kỹ Thuật)!");
            CheckAct2Completion();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReportFinalDocsCollected()
        {
            ReportFinalDocsCollected();
        }

        private void CheckAct2Completion()
        {
            if (IsColdStorageAnalyzed && IsFinalDocsCollected && CurrentAct == MatchAct.Act2_Labs)
            {
                AdvanceToAct(MatchAct.Act3_Vaccine);
            }
        }

        public void ReportVaccineCrafted()
        {
            if (!HasStateAuthority)
            {
                RPC_ReportVaccineCrafted();
                return;
            }

            IsVaccineCrafted = true;
            Debug.Log("[TaskManager] Đã điều chế thành công Mẫu Vaccine Hoàn Chỉnh!");
            AdvanceToAct(MatchAct.Evacuation);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReportVaccineCrafted()
        {
            ReportVaccineCrafted();
        }

        public void AddEvacDefenseProgress(float amount)
        {
            if (!HasStateAuthority) return;

            EvacDefenseProgress = Mathf.Clamp(EvacDefenseProgress + amount, 0f, 100f);
            if (EvacDefenseProgress >= 100f && !IsGameWon)
            {
                TriggerGameWin();
            }
        }

        public void SetSelectedHelipad(int index)
        {
            if (!HasStateAuthority) return;
            SelectedHelipadIndex = index;
            Debug.Log($"[TaskManager] DCA đã chọn bãi đáp trực thăng: {(index == 0 ? "Helipad Alpha" : "Helipad Beta")}");
        }

        // ── Kết thúc trận đấu (Thắng / Thua) ──────────────────────────────────────

        public void TriggerGameWin()
        {
            if (!HasStateAuthority || IsGameWon || IsGameLost) return;

            IsGameWon = true;
            CurrentAct = MatchAct.End;
            CompletedTasks = 4;
            Debug.Log("<color=#00FFA3>>>> NGĂN DỊCH CHIẾN THẮNG! Trực thăng đã cứu toàn đội! <<<</color>");
        }

        public void TriggerInfectedWin(string reason = "")
        {
            if (!HasStateAuthority || IsGameWon || IsGameLost) return;

            // Ghi trước IsGameLost để client đọc được cùng lúc khi hiện màn thắng.
            InfectedWinReason = string.IsNullOrEmpty(reason) ? "" : reason;
            VictoryTrackIndex = WinScreenUI.ChooseVictoryTrackIndex(); // Host chọn 1 bài → mọi máy phát cùng bài
            IsGameLost = true;
            CurrentAct = MatchAct.End;
            Debug.Log($"<color=#FF5555>>>> DỊCH BỆNH CHIẾN THẮNG! Lý do: {reason} <<<</color>");
        }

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
            if (!survivorWin)
            {
                // Infected thắng: màn key art + nhạc, Host đưa cả phòng về Lobby sau đếm ngược (TaskManager.Outbreak.cs).
                ShowOutbreakEndgame();
                return;
            }

            WinScreenUI.GetOrCreate().Show(MatchOutcome.ContainmentWin);

            // Tự động mở Quiz tổng kết sau 5 giây nếu có QuizUIController
            StartCoroutine(ShowDebriefingQuizAfterDelay(5f));
        }

        private IEnumerator ShowDebriefingQuizAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            var quizUI = FindFirstObjectByType<QuizUIController>(FindObjectsInactive.Include);
            if (quizUI != null)
            {
                quizUI.gameObject.SetActive(true);
            }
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

        // ── Legacy Adapter Methods (Để không làm hỏng script cũ) ───────────────────

        public void RegisterTask(GameTaskObject task)
        {
            if (!_allTasks.Contains(task)) _allTasks.Add(task);
        }

        public void CompleteTask(int taskValue = 1)
        {
            // Hỗ trợ adapter
        }

        public void CompleteTask(GameTaskObject task)
        {
            if (task == null) return;
            string n = (task.displayName + " " + task.gameObject.name).ToLower();

            if (n.Contains("phân tích") || n.Contains("cold")) ReportColdStorageAnalyzed();
            else if (n.Contains("tài liệu") || n.Contains("docs")) ReportFinalDocsCollected();
            else if (n.Contains("vaccine") || n.Contains("tổng hợp")) ReportVaccineCrafted();
            else if (n.Contains("biến áp") || n.Contains("transformer")) PowerGridManager.Instance?.SetTransformerRepaired(true);

            task.MarkComplete();
            ClearEBoxSabotage(task);

            int taskIndex = _allTasks.IndexOf(task);
            if (taskIndex != -1)
                _completedTaskIndices.Add(taskIndex);

            CompletedTasks += 1;
            OnTaskCompleted?.Invoke(task);

            if (IsPhaseMode && MatchFlowManager.Instance != null)
            {
                MatchFlowManager.Instance.HandleTaskCompleted(task);
            }
        }

        public void AddNewTask(int taskValue = 1) { }

        // ── E-Box Sabotage & Cut Synchronization ──────────────────────────────────

        public void NotifyWireSession(GameTaskObject task, bool open)
        {
            int idx = SortedTaskIndex(task);
            if (idx < 0) return;
            if (Object == null || !Object.IsValid)
            {
                SetBoxBeingWorked(idx, open);
                return;
            }

            RPC_SetWireSession(idx, open);
        }

        public void RequestEBoxCut(GameTaskObject task, NetworkObject actor)
        {
            if (task == null || actor == null || !actor.IsValid) return;
            int idx = SortedTaskIndex(task);
            if (idx < 0) return;
            if (Object == null || !Object.IsValid)
            {
                if (task.IsCompleted)
                    task.Reopen();
                task.GetComponent<EBoxInteraction>()?.ApplyCutLocal();
                return;
            }

            RPC_RequestEBoxCut(idx, actor.Id);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SetWireSession(int taskIndex, NetworkBool open, RpcInfo info = default)
        {
            if (TaskAtSortedIndex(taskIndex) == null) return;
            if (open && !IsSurvivorNearBox(taskIndex, info)) return;
            SetBoxBeingWorked(taskIndex, open);
            RPC_BroadcastWireSession(taskIndex, open);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_BroadcastWireSession(int taskIndex, NetworkBool open)
        {
            TaskAtSortedIndex(taskIndex)?.GetComponent<EBoxInteraction>()?.SetBeingWorked(open);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestEBoxCut(int taskIndex, NetworkId playerId, RpcInfo info = default)
        {
            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null) return;
            if (Runner == null || !Runner.TryFindObject(playerId, out NetworkObject obj)) return;
            if (obj.InputAuthority != info.Source && !(info.Source == PlayerRef.None && Runner.IsServer)) return;
            if (!CanInfectedCutEBox(taskIndex, obj)) return;

            PerformEBoxCut(taskIndex, obj.GetComponent<PlayerState>());
        }

        /// <summary>Host: Infected có được phá E-Box này không. Dùng lúc bắt đầu và trong suốt lúc đập.</summary>
        public bool CanInfectedCutEBox(int taskIndex, NetworkObject obj)
        {
            if (!HasStateAuthority || obj == null || !obj.IsValid) return false;
            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null) return false;

            PlayerController player = obj.GetComponent<PlayerController>();
            Outbreak.Infected.InfectedController infected = obj.GetComponent<Outbreak.Infected.InfectedController>();
            PlayerState state = obj.GetComponent<PlayerState>();
            EBoxInteraction box = task.GetComponent<EBoxInteraction>();
            bool stunned = player != null ? player.IsStunned : infected != null && infected.IsStunned;
            if (state == null || box == null) return false;
            if (!state.IsInfected || state.IsIncapacitated || stunned) return false;
            if (!Outbreak.Infected.InfectedSabotage.IsWithinReach(obj.transform, box, 0.75f)) return false;
            if (Time.time < CutReadyAt(taskIndex)) return false;
            if (_sabotagedBoxes.Contains(taskIndex)) return false;

            return task.IsTaskActive || task.IsCompleted || _boxesBeingWired.Contains(taskIndex);
        }

        /// <summary>Host: giật dây thành công — mở lại task, cộng EP, gây ồn và mất điện ngắn.</summary>
        public void PerformEBoxCut(int taskIndex, PlayerState state)
        {
            if (!HasStateAuthority) return;
            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null) return;

            if (task.IsCompleted)
                ReopenTask(task);

            _boxesBeingWired.Remove(taskIndex);
            _sabotagedBoxes.Add(taskIndex);
            _eboxCutReadyAt[taskIndex] = Time.time + EBoxCutCooldown;
            state?.AddEvolutionPoints(EBoxCutExp);
            NoiseManager.Instance?.MakeNoise(task.transform.position, 40f, NoiseType.GeneratorFail);
            RPC_ApplyEBoxCut(taskIndex);
        }

        private void ReopenTask(GameTaskObject task)
        {
            if (task == null || !task.IsCompleted) return;

            int registeredIndex = _allTasks.IndexOf(task);
            if (registeredIndex >= 0)
                _completedTaskIndices.Remove(registeredIndex);

            if (CompletedTasks > 0)
                CompletedTasks -= 1;

            task.Reopen();
            OnTaskReopened?.Invoke(task);

            int sortedIndex = SortedTaskIndex(task);
            if (Object != null && Object.IsValid && HasStateAuthority && sortedIndex >= 0)
                RPC_NotifyTaskReopened(sortedIndex);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyTaskReopened(int taskIndex)
        {
            if (HasStateAuthority) return;

            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null) return;
            task.Reopen();
            OnTaskReopened?.Invoke(task);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_ApplyEBoxCut(int taskIndex)
        {
            TaskAtSortedIndex(taskIndex)?.GetComponent<EBoxInteraction>()?.ApplyCutLocal();
            PowerZoneController.Instance?.PulseOutage(4f);
        }

        private void ClearEBoxSabotage(GameTaskObject task)
        {
            EBoxInteraction box = task != null ? task.GetComponent<EBoxInteraction>() : null;
            if (box == null) return;
            _sabotagedBoxes.Remove(SortedTaskIndex(task));
            box.SetSabotaged(false);
        }

        private void SetBoxBeingWorked(int taskIndex, bool open)
        {
            if (open) _boxesBeingWired.Add(taskIndex);
            else _boxesBeingWired.Remove(taskIndex);
        }

        private float CutReadyAt(int taskIndex)
        {
            return _eboxCutReadyAt.TryGetValue(taskIndex, out float readyAt) ? readyAt : 0f;
        }

        private bool IsSurvivorNearBox(int taskIndex, RpcInfo info)
        {
            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null) return false;
            foreach (PlayerState player in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (player.Object == null || !player.Object.IsValid || player.Object.InputAuthority != info.Source)
                    continue;
                if (!player.IsSurvivor && !player.IsDCA) return false;
                return Vector3.Distance(player.transform.position, task.transform.position) <= 4f;
            }

            return false;
        }

        public static int SortedTaskIndex(GameTaskObject task)
        {
            if (task == null) return -1;
            return SortedTasks().IndexOf(task);
        }

        public static GameTaskObject TaskAtSortedIndex(int taskIndex)
        {
            List<GameTaskObject> ordered = SortedTasks();
            if (taskIndex < 0 || taskIndex >= ordered.Count) return null;
            return ordered[taskIndex];
        }

        private static List<GameTaskObject> SortedTasks()
        {
            return FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OrderBy(t => t.gameObject.name)
                .ThenBy(t => t.transform.position.x)
                .ToList();
        }
    }
}
