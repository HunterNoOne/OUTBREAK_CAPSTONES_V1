using Fusion;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System;
using OUTBREAK.Game;
using Outbreak.WireTask;

namespace Outbreak.Game
{
    public partial class TaskManager : NetworkBehaviour
    {
        public static TaskManager Instance { get; private set; }

        [Header("Task Settings")]
        [SerializeField] private int tasksToActivate = 3;

        [Networked] public int RequiredTotalTasks { get; set; }
        [Networked] public int CompletedTasks { get; set; }
        [Networked] public NetworkBool IsGameWon { get; set; }

        private ChangeDetector _changeDetector;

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
        public event Action<GameTaskObject> OnTaskCompleted;
        public event Action<GameTaskObject> OnTaskReopened;
        public event Action OnAllTasksCompleted;
        public event Action<List<GameTaskObject>> OnTasksActivated;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        public void RegisterTask(GameTaskObject task)
        {
            if (!_allTasks.Contains(task))
            {
                _allTasks.Add(task);
            }
        }

        public override void Spawned()
        {
            Debug.Log($"[TaskManager] Spawned! HasStateAuthority: {HasStateAuthority}");
            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
            if (HasStateAuthority)
            {
                StartCoroutine(WaitAndSelectTasks());
            }
            else
            {
                // Client load scene chậm hơn Host sẽ lỡ RPC_SyncActiveTasks → xin Host gửi lại
                RPC_RequestTaskSync();
            }
        }

        private System.Collections.IEnumerator WaitAndSelectTasks()
        {
            // Chờ 0.5s để đảm bảo toàn bộ scene, Network, UI đã load xong
            yield return new WaitForSeconds(0.5f);

            // Luôn tìm lại tất cả các task trên scene phòng trường hợp Awake chạy không đồng đều
            _allTasks = FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToList();
            
            Debug.Log($"[TaskManager] Đã dùng FindObjectsByType và tìm thấy: {_allTasks.Count} GameTaskObject(s).");

            // Đảm bảo thứ tự giống nhau trên tất cả các client (Rất quan trọng cho RPC Sync)
            _allTasks = _allTasks.OrderBy(t => t.gameObject.name).ThenBy(t => t.transform.position.x).ToList();

            // Chế độ theo giai đoạn: MatchFlowManager tự chọn task cho từng giai đoạn,
            // TaskManager chỉ tắt hết task và báo đã sẵn sàng.
            if (IsPhaseMode)
            {
                Debug.Log("[TaskManager] Có MatchFlowManager → chế độ giai đoạn, không random task.");
                SetPhaseTasks(new List<GameTaskObject>(), 0);
                TasksIndexed = true;
                yield break;
            }

            if (_allTasks.Count == 0)
            {
                Debug.LogWarning("[TaskManager] CHÚ Ý: Không tìm thấy GameTaskObject nào! Có thể chúng chưa được load hoặc không nằm trong active scene.");
                yield break;
            }

            int toActivate = Mathf.Min(tasksToActivate, _allTasks.Count);
            CompletedTasks = 0;
            IsGameWon = false;

            // Xử lý logic Mandatory vs Random
            var mandatoryTasks = _allTasks.Where(t => t.isMandatory).ToList();
            var optionalTasks = _allTasks.Where(t => !t.isMandatory).ToList();
            
            System.Random rng = new System.Random();
            var shuffledOptionalTasks = optionalTasks.OrderBy(x => rng.Next()).ToList();

            List<GameTaskObject> selectedTasks = new List<GameTaskObject>();

            // Nhiệm vụ bắt buộc luôn có trong trận, kể cả khi nhiều hơn số task random.
            foreach (var task in mandatoryTasks)
                selectedTasks.Add(task);

            foreach (var task in shuffledOptionalTasks)
            {
                if (selectedTasks.Count < toActivate)
                    selectedTasks.Add(task);
            }

            // Mandatory có thể nhiều hơn tasksToActivate → số task cần làm phải theo danh sách thực tế.
            RequiredTotalTasks = selectedTasks.Count;

            ApplyActiveTasks(selectedTasks);
            TasksIndexed = true;
        }

        /// <summary>true khi scene có MatchFlowManager điều phối task theo giai đoạn.</summary>
        public bool IsPhaseMode => MatchFlowManager.Instance != null && MatchFlowManager.Instance.DrivesTasks;

        /// <summary>Host: đã quét & sort xong toàn bộ task trong scene.</summary>
        public bool TasksIndexed { get; private set; }

        /// <summary>
        /// Host: thay danh sách task đang bật bằng task của giai đoạn mới, reset bộ đếm
        /// (TaskListUI hiển thị tiến độ của riêng giai đoạn hiện tại).
        /// </summary>
        public void SetPhaseTasks(List<GameTaskObject> tasks, int requiredCount)
        {
            if (!HasStateAuthority) return;
            CompletedTasks = 0;
            RequiredTotalTasks = requiredCount;
            ApplyActiveTasks(tasks);
        }

        private void ApplyActiveTasks(List<GameTaskObject> selectedTasks)
        {
            // Kích hoạt các task được chọn, tắt phần còn lại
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

            // Gửi RPC báo cho các client khác danh sách các task (theo index trong _allTasks)
            RPC_SyncActiveTasks(activeIndices.ToArray());

            // Thông báo UI local của Host
            OnTasksActivated?.Invoke(ActiveTasks);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncActiveTasks(int[] activeTaskIndices)
        {
            if (HasStateAuthority) return; // Host đã xử lý rồi
            ApplySyncedTasks(activeTaskIndices, Array.Empty<int>(), Array.Empty<int>());
        }

        [Rpc(RpcSources.Proxies, RpcTargets.StateAuthority)]
        private void RPC_RequestTaskSync(RpcInfo info = default)
        {
            // Host chưa chọn task xong → lúc chọn xong sẽ broadcast cho mọi client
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
            // Client luôn tìm và sort giống hệt Host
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
                var task = _allTasks[i];
                if (activeTaskIndices.Contains(i))
                {
                    task.Activate();
                    ActiveTasks.Add(task);
                }
                else
                {
                    task.Deactivate();
                }
            }

            foreach (int idx in sabotagedBoxIndices)
                TaskAtSortedIndex(idx)?.GetComponent<EBoxInteraction>()?.SetSabotaged(true);

            OnTasksActivated?.Invoke(ActiveTasks);
        }

        public override void Render()
        {
            foreach (var change in _changeDetector.DetectChanges(this))
            {
                switch (change)
                {
                    case nameof(IsGameWon):
                        if (IsGameWon)
                        {
                            OnGameWon();
                        }
                        break;
                }
            }
        }

        // Hỗ trợ backward compatibility cho các hệ thống cũ nếu có
        public void CompleteTask(int taskValue = 1)
        {
            if (Object != null && Object.IsValid && !HasStateAuthority) return;
            CompletedTasks += taskValue;
            CheckWinCondition();
        }

        public void CompleteTask(GameTaskObject task)
        {
            Debug.Log($"[TaskManager] Nhận yêu cầu CompleteTask: {task?.displayName}. HasStateAuthority: {HasStateAuthority}");
            
            if (Object != null && Object.IsValid && !HasStateAuthority)
            {
                int idx = _allTasks.IndexOf(task);
                if (idx != -1)
                {
                    RPC_RequestCompleteTask(idx);
                }
                return;
            }

            int taskIndex = _allTasks.IndexOf(task);
            if (taskIndex != -1 && !_completedTaskIndices.Add(taskIndex))
                return; // Task này đã được tính rồi

            task?.AcknowledgeCompleted();
            ClearEBoxSabotage(task);
            CompletedTasks += 1;
            Debug.Log($"[TaskManager] Đã tăng CompletedTasks = {CompletedTasks}/{RequiredTotalTasks}");
            // Thông báo UI local ngay lập tức để counterText và TaskEntryUI cập nhật
            if (task != null)
            {
                OnTaskCompleted?.Invoke(task);
            }

            // RPC báo UI cho các client khác nếu đang kết nối mạng
            if (Object != null && Object.IsValid && HasStateAuthority && task != null && taskIndex != -1)
                RPC_NotifyTaskCompleted(taskIndex);

            if (IsPhaseMode)
                MatchFlowManager.Instance.HandleTaskCompleted(task);
            else
                CheckWinCondition();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestCompleteTask(int taskIndex)
        {
            if (taskIndex >= 0 && taskIndex < _allTasks.Count)
            {
                CompleteTask(_allTasks[taskIndex]);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyTaskCompleted(int taskIndex)
        {
            if (HasStateAuthority) return; // Host đã kích hoạt local rồi, tránh double invoke

            if (taskIndex >= 0 && taskIndex < _allTasks.Count)
            {
                var task = _allTasks[taskIndex];
                task.AcknowledgeCompleted();
                task.GetComponent<EBoxInteraction>()?.SetSabotaged(false);
                OnTaskCompleted?.Invoke(task);
            }
        }

        private void CheckWinCondition()
        {
            if (IsPhaseMode) return; // MatchFlowManager quyết định thắng/thua

            Debug.Log($"[TaskManager] Nhiệm vụ đã hoàn thành! ({CompletedTasks}/{RequiredTotalTasks})");
            if (CompletedTasks >= RequiredTotalTasks && !IsGameWon)
            {
                TriggerGameWin();
            }
        }

        public void AddNewTask(int taskValue = 1)
        {
            if (!HasStateAuthority) return;
            
            RequiredTotalTasks += taskValue;
            Debug.Log($"[TaskManager] Đã thêm nhiệm vụ mới! Tổng số cần thiết: {RequiredTotalTasks}");
        }

        public void TriggerGameWin()
        {
            if (!HasStateAuthority) return;
            
            if (!IsGameWon)
            {
                IsGameWon = true;
                Debug.Log("[TaskManager] Trò chơi kết thúc, Survivor đã chiến thắng!");
            }
        }

        private void OnGameWon()
        {
            OnAllTasksCompleted?.Invoke();
            Debug.Log(">>> WIN SCREEN: NHIỆM VỤ HOÀN TẤT! CHIẾN THẮNG! <<<");

            // Báo cho tất cả client hiện Win Panel
            RPC_ShowWinPanel();

            // Host: đợi 5s rồi chuyển tất cả về Lobby
            if (HasStateAuthority)
            {
                StartCoroutine(DelayReturnToLobby(5f));
            }
        }

        private IEnumerator DelayReturnToLobby(float delay)
        {
            yield return new WaitForSeconds(delay);
            NetWorkManager.Instance?.ReturnAllToLobby();
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_ShowWinPanel()
        {
            // Tìm WinScreenUI trong scene và bật lên
            var winUI = FindFirstObjectByType<Outbreak.UI.WinScreenUI>(FindObjectsInactive.Include);
            if (winUI != null)
            {
                winUI.Show(true); // true = Survivor/DCA thắng
            }
            else
            {
                Debug.LogWarning("[TaskManager] Không tìm thấy WinScreenUI trong scene! Hãy thêm vào.");
            }
        }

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
            // Phải đứng trong sải tay (attackRange) — cộng chút dung sai cho độ trễ mạng
            if (!Outbreak.Infected.InfectedSabotage.IsWithinReach(obj.transform, box, 0.75f)) return false;
            if (Time.time < CutReadyAt(taskIndex)) return false;
            if (_sabotagedBoxes.Contains(taskIndex)) return false; // Đã hỏng sẵn, chờ Survivor sửa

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
