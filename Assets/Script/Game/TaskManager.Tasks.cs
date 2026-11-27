using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using UnityEngine;
using OUTBREAK.Game;
using Outbreak.WireTask;

namespace Outbreak.Game
{
    /// <summary>
    /// Quản lý danh mục nhiệm vụ (Task Registry), kích hoạt theo Hồi, kiểm tra điều kiện tiên quyết (Prerequisites)
    /// và đồng bộ mạng đa người chơi chuẩn quyền uy (Server/Host Authority).
    /// </summary>
    public partial class TaskManager
    {
        private List<GameTaskObject> _allTasks = new List<GameTaskObject>();
        private readonly HashSet<int> _completedTaskIndices = new HashSet<int>();
        private readonly HashSet<int> _completedTaskIds = new HashSet<int>();
        private static List<GameTaskObject> _sortedTasksCache;

        public List<GameTaskObject> ActiveTasks { get; private set; } = new List<GameTaskObject>();
        public bool TasksIndexed { get; private set; }

        public static void InvalidateSortedTasksCache()
        {
            _sortedTasksCache = null;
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
            if (_sortedTasksCache == null || _sortedTasksCache.Count == 0)
            {
                _sortedTasksCache = FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .OrderBy(t => t.gameObject.name)
                    .ThenBy(t => t.transform.position.x)
                    .ToList();
            }
            return _sortedTasksCache;
        }

        // ── Khởi tạo & Đồng bộ ban đầu ──────────────────────────────────────

        private IEnumerator WaitAndInitMatchTasks()
        {
            yield return new WaitForSeconds(0.5f);

            InvalidateSortedTasksCache();
            _allTasks = SortedTasks().ToList();

            // Khởi tạo phòng cho tất cả task
            foreach (var t in _allTasks)
            {
                if (t != null)
                {
                    t.EnsureRoomIdResolved();
                    GetRoomIdForTask(t);
                }
            }

            Debug.Log($"[TaskManager] Tìm thấy {_allTasks.Count} GameTaskObject(s). Khởi động Hồi 1.");
            TasksIndexed = true;

            if (!IsPhaseMode)
            {
                string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                Outbreak.Game.MatchStatsTracker.EnsureStarted(sceneName, sceneName);
            }

            // Chế độ theo giai đoạn: MatchFlowManager tự chọn task cho từng giai đoạn
            if (IsPhaseMode)
            {
                Debug.Log("[TaskManager] Có MatchFlowManager → chế độ giai đoạn, không chạy UpdateActTasks mặc định.");
                SetPhaseTasks(new List<GameTaskObject>(), 0);
                yield break;
            }

            UpdateActTasks(CurrentAct);
        }

        private IEnumerator ClientSyncRoutine()
        {
            int retries = 0;
            while (retries < 10 && (ActiveTasks == null || ActiveTasks.Count == 0))
            {
                RPC_RequestTaskSync();
                yield return new WaitForSeconds(1.0f);
                retries++;
            }
        }

        // ── Kích hoạt & Phân bổ nhiệm vụ theo Hồi ────────────────────────────

        public void UpdateActTasks(MatchAct act)
        {
            if (_allTasks == null || _allTasks.Count == 0)
            {
                _allTasks = SortedTasks().ToList();
                for (int i = 0; i < _allTasks.Count; i++)
                {
                    if (_allTasks[i] != null)
                        _allTasks[i].EnsureRoomIdResolved();
                }
            }

            ActiveTasks.Clear();

            for (int i = 0; i < _allTasks.Count; i++)
            {
                var t = _allTasks[i];
                if (t == null) continue;

                if (_completedTaskIndices.Contains(i) || (t.TaskIdInt > 0 && _completedTaskIds.Contains(t.TaskIdInt)))
                {
                    continue;
                }

                // 1. Hạ tầng phòng (E-Boxes, cầu dao...): Luôn luôn active trong mọi Hồi
                if (t.category == TaskCategory.RoomInfrastructure || t.GetComponent<EBoxInteraction>() != null)
                {
                    t.Activate();
                    continue;
                }

                // 2. Kiểm tra xem Task có thuộc về Hồi hiện tại hay không qua bộ lọc OOP ActTaskMatcher
                if (ActTaskMatcher.MatchesAct(t, act))
                {
                    // Kiểm tra điều kiện tiên quyết (Prerequisites) trong cùng Hồi (không khóa bởi task của Hồi trước đã qua)
                    if (ArePrerequisitesMetForAct(t, act))
                    {
                        t.Activate();
                        ActiveTasks.Add(t);
                    }
                    else
                    {
                        t.Deactivate();
                    }
                }
                else
                {
                    t.Deactivate();
                }
            }

            Debug.Log($"[TaskManager] Đã kích hoạt {ActiveTasks.Count} nhiệm vụ cho {act}");
            OnTasksActivated?.Invoke(ActiveTasks);
            OnLocalTasksChanged?.Invoke(ActiveTasks);

            if (Object != null && Object.IsValid && HasStateAuthority)
            {
                List<int> activeIndices = new List<int>();
                for (int i = 0; i < _allTasks.Count; i++)
                {
                    if (ActiveTasks.Contains(_allTasks[i]))
                        activeIndices.Add(i);
                }
                RPC_SyncActiveTasks(activeIndices.ToArray(), _completedTaskIndices.ToArray());
            }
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

            RPC_SyncActiveTasks(activeIndices.ToArray(), _completedTaskIndices.ToArray());
            OnTasksActivated?.Invoke(ActiveTasks);
            OnLocalTasksChanged?.Invoke(ActiveTasks);
        }

        public bool AreAllMandatoryTasksDoneForCurrentAct()
        {
            var sourceList = (_allTasks != null && _allTasks.Count > 0) ? _allTasks : SortedTasks();
            var mandatory = sourceList.FindAll(t => t != null && t.isMandatory && ActTaskMatcher.MatchesAct(t, CurrentAct));
            if (mandatory.Count == 0) return true;
            return mandatory.TrueForAll(t => t.IsCompleted);
        }

        private bool ArePrerequisitesMetForAct(GameTaskObject task, MatchAct currentAct)
        {
            if (task == null) return false;
            int[] prereqs = task.PrerequisiteTaskIds;
            if (prereqs == null || prereqs.Length == 0) return true;

            for (int i = 0; i < prereqs.Length; i++)
            {
                int reqId = prereqs[i];
                if (_completedTaskIds.Contains(reqId)) continue;

                // Khi trận đấu đã bước sang Hồi mới (vd: Hồi 3), không khóa task của Hồi hiện tại
                // chỉ vì prerequisite thuộc Hồi trước (vd: 201/202/203 của Hồi 2) chưa nằm trong _completedTaskIds.
                MatchAct reqAct = ResolveActForTaskId(reqId);
                if (reqAct != MatchAct.Lobby && reqAct < currentAct)
                    continue;

                return false;
            }

            return true;
        }

        private MatchAct ResolveActForTaskId(int taskId)
        {
            if (taskId <= 0) return MatchAct.Lobby;

            if (_allTasks != null)
            {
                for (int i = 0; i < _allTasks.Count; i++)
                {
                    var candidate = _allTasks[i];
                    if (candidate != null && candidate.TaskIdInt == taskId)
                        return candidate.assignedAct;
                }
            }

            var db = TaskDatabaseSO.Instance;
            if (db != null)
            {
                var entry = db.GetTask(taskId);
                if (entry != null) return entry.assignedAct;
            }

            if (taskId >= 100 && taskId < 200) return MatchAct.Act1_Power;
            if (taskId >= 200 && taskId < 300) return MatchAct.Act2_Labs;
            if (taskId >= 300 && taskId < 400) return MatchAct.Act3_Vaccine;
            return MatchAct.Lobby;
        }

        /// <summary>
        /// Mở khóa các task có điều kiện tiên quyết vừa được thỏa mãn sau khi một task hoàn thành.
        /// </summary>
        private void CheckAndActivateUnlockedPrerequisiteTasks()
        {
            bool anyNew = false;
            for (int i = 0; i < _allTasks.Count; i++)
            {
                var t = _allTasks[i];
                if (t == null || t.IsCompleted || _completedTaskIndices.Contains(i) || ActiveTasks.Contains(t))
                    continue;

                if (ActTaskMatcher.MatchesAct(t, CurrentAct) && ArePrerequisitesMetForAct(t, CurrentAct))
                {
                    t.Activate();
                    ActiveTasks.Add(t);
                    anyNew = true;
                }
            }

            if (anyNew)
            {
                Debug.Log($"[TaskManager] Đã mở khóa thêm nhiệm vụ tiếp theo theo điều kiện tiên quyết!");
                OnTasksActivated?.Invoke(ActiveTasks);
                OnLocalTasksChanged?.Invoke(ActiveTasks);

                if (Object != null && Object.IsValid && HasStateAuthority)
                {
                    List<int> activeIndices = new List<int>();
                    for (int i = 0; i < _allTasks.Count; i++)
                    {
                        if (ActiveTasks.Contains(_allTasks[i]))
                            activeIndices.Add(i);
                    }
                    RPC_SyncActiveTasks(activeIndices.ToArray(), _completedTaskIndices.ToArray());
                }
            }
        }

        // ── Xử lý hoàn thành nhiệm vụ & Đồng bộ mạng ─────────────────────────

        /// <summary>
        /// Gọi khi người chơi local hoàn thành một trạm nhiệm vụ.
        /// Tuân thủ nguyên tắc Server Authority: Client KHÔNG tự cập nhật trạng thái mà gửi RPC lên Host duyệt.
        /// </summary>
        public void CompleteTask(GameTaskObject task)
        {
            if (task == null) return;

            int taskIndex = SortedTaskIndex(task);
            if (taskIndex < 0) taskIndex = _allTasks.IndexOf(task);

            if (Object != null && Object.IsValid && !HasStateAuthority)
            {
                // Client gửi yêu cầu lên Host để kiểm tra hợp lệ
                if (taskIndex >= 0)
                    RPC_ReportTaskCompleted(taskIndex, task.TaskIdInt);
                return;
            }

            // Host hoặc chế độ offline test
            InternalCompleteTask(task, taskIndex, Runner != null ? Runner.LocalPlayer : PlayerRef.None);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReportTaskCompleted(int taskIndex, int taskId = 0, RpcInfo info = default)
        {
            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null && taskIndex >= 0 && taskIndex < _allTasks.Count)
                task = _allTasks[taskIndex];

            if (task == null && taskId > 0)
                task = _allTasks.Find(t => t != null && t.TaskIdInt == taskId);

            if (task != null)
            {
                // Xác thực an toàn trên Host: kiểm tra khoảng cách hợp lý của người gửi tới trạm nhiệm vụ
                if (info.Source != PlayerRef.None && Runner != null)
                {
                    var playerObj = Runner.GetPlayerObject(info.Source);
                    if (playerObj != null)
                    {
                        float distSqr = (playerObj.transform.position - task.transform.position).sqrMagnitude;
                        if (distSqr > 25f * 25f)
                        {
                            Debug.LogWarning($"[TaskManager] Từ chối hoàn thành task '{task.displayName}' từ {info.Source}: khoảng cách quá xa ({Mathf.Sqrt(distSqr):F1}m)");
                            return;
                        }

                        // Kiểm tra vai trò: cấm Infected gian lận hoàn thành task
                        var pState = playerObj.GetComponent<PlayerState>();
                        if (pState != null && pState.IsInfected)
                        {
                            Debug.LogWarning($"[TaskManager] Từ chối hoàn thành task '{task.displayName}' từ {info.Source}: Người chơi là Infected!");
                            return;
                        }
                    }
                }

                // Kiểm tra điều kiện tiên quyết
                if (!ArePrerequisitesMetForAct(task, CurrentAct))
                {
                    Debug.LogWarning($"[TaskManager] Từ chối hoàn thành task '{task.displayName}': Chưa thỏa mãn các task điều kiện tiên quyết!");
                    return;
                }

                InternalCompleteTask(task, taskIndex, info.Source);
            }
        }

        private void InternalCompleteTask(GameTaskObject task, int taskIndex, PlayerRef completer = default)
        {
            if (task == null) return;
            if (taskIndex >= 0 && _completedTaskIndices.Contains(taskIndex)) return; // Tránh cộng trùng

            if (completer != PlayerRef.None)
                Outbreak.Game.MatchStatsTracker.Instance?.RecordTaskCompleted(completer);

            string n = (task.displayName + " " + task.gameObject.name).ToLower();

            if (n.Contains("phân tích") || n.Contains("cold")) ReportColdStorageAnalyzed();
            else if (n.Contains("tài liệu") || n.Contains("docs") || n.Contains("mật khẩu") || n.Contains("kho mật") || n.Contains("morse")) ReportFinalDocsCollected();
            else if (n.Contains("vaccine") || n.Contains("tổng hợp")) ReportVaccineCrafted();
            else if (n.Contains("biến áp") || n.Contains("transformer")) PowerGridManager.Instance?.SetTransformerRepaired(true);

            task.MarkComplete();
            ClearEBoxSabotage(task);

            if (taskIndex >= 0)
                _completedTaskIndices.Add(taskIndex);
            if (task.TaskIdInt > 0)
                _completedTaskIds.Add(task.TaskIdInt);

            // Chỉ tăng biến đếm tiến độ Hồi hiện tại nếu task này thuộc về Hồi hiện tại
            bool matchesCurrentAct = ActTaskMatcher.MatchesAct(task, CurrentAct) || task.category == TaskCategory.RoomInfrastructure;
            if (matchesCurrentAct)
            {
                CompletedTasks += 1;
            }

            ActiveTasks.Remove(task);
            string roomId = GetRoomIdForTask(task);
            OnTaskCompleted?.Invoke(task);
            OnLocalTaskCompleted?.Invoke(task, roomId);

            // Mở khóa các task tiếp theo nếu thỏa mãn điều kiện
            CheckAndActivateUnlockedPrerequisiteTasks();

            if (CurrentAct == MatchAct.Act1_Power && AreAllMandatoryTasksDoneForCurrentAct())
            {
                AdvanceToAct(MatchAct.Act2_Labs);
            }
            else if (CurrentAct == MatchAct.Act2_Labs && AreAllMandatoryTasksDoneForCurrentAct())
            {
                AdvanceToAct(MatchAct.Act3_Vaccine);
            }

            if (IsPhaseMode && MatchFlowManager.Instance != null)
            {
                MatchFlowManager.Instance.HandleTaskCompleted(task);
            }

            if (Object != null && Object.IsValid && HasStateAuthority && taskIndex >= 0)
            {
                RPC_BroadcastTaskCompleted(taskIndex);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_BroadcastTaskCompleted(int taskIndex)
        {
            if (HasStateAuthority) return;

            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null && taskIndex >= 0 && taskIndex < _allTasks.Count)
                task = _allTasks[taskIndex];

            if (task != null)
            {
                task.MarkComplete();
                ClearEBoxSabotage(task);
                if (taskIndex >= 0) _completedTaskIndices.Add(taskIndex);
                if (task.TaskIdInt > 0) _completedTaskIds.Add(task.TaskIdInt);
                ActiveTasks.Remove(task);
                string roomId = GetRoomIdForTask(task);
                OnTaskCompleted?.Invoke(task);
                OnLocalTaskCompleted?.Invoke(task, roomId);
            }
        }

        // ── RPCs Đồng bộ danh sách nhiệm vụ ──────────────────────────────────

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncActiveTasks(int[] activeTaskIndices, int[] completedTaskIndices)
        {
            if (HasStateAuthority) return;
            ApplySyncedTasks(activeTaskIndices, completedTaskIndices, Array.Empty<int>());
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
            InvalidateSortedTasksCache();
            _allTasks = SortedTasks().ToList();

            _completedTaskIndices.Clear();
            _completedTaskIds.Clear();
            foreach (int idx in completedTaskIndices)
            {
                if (idx >= 0 && idx < _allTasks.Count)
                {
                    _allTasks[idx].AcknowledgeCompleted();
                    _completedTaskIndices.Add(idx);
                    if (_allTasks[idx].TaskIdInt > 0)
                    {
                        _completedTaskIds.Add(_allTasks[idx].TaskIdInt);
                    }
                }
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
            OnLocalTasksChanged?.Invoke(ActiveTasks);
        }

        /// <summary>
        /// Xác định phòng của task thông qua: trường targetRoomId -> TaskMarker -> TaskDatabaseSO -> MinimapController.
        /// </summary>
        public string GetRoomIdForTask(GameTaskObject task)
        {
            if (task == null) return null;

            if (!string.IsNullOrEmpty(task.TargetRoomId))
            {
                return task.TargetRoomId;
            }

            var marker = task.GetComponent<Minimap.MinimapTaskMarker>();
            if (marker != null && !string.IsNullOrEmpty(marker.TargetRoomId))
            {
                task.TargetRoomId = marker.TargetRoomId;
                return marker.TargetRoomId;
            }

            string dbRoom = TaskDatabaseSO.Instance?.GetRoomIdForTask(task.TaskIdInt, task.displayName);
            if (!string.IsNullOrEmpty(dbRoom))
            {
                task.TargetRoomId = dbRoom;
                return dbRoom;
            }

            if (Minimap.MinimapController.Instance != null)
            {
                string resolved = Minimap.MinimapController.Instance.ResolveRoomIdForTask(task);
                if (!string.IsNullOrEmpty(resolved))
                {
                    task.TargetRoomId = resolved;
                    return resolved;
                }
            }

            return null;
        }

        // ── Legacy Compatibility ───────────────────────────────────────────

        public void RegisterTask(GameTaskObject task)
        {
            if (!_allTasks.Contains(task))
            {
                _allTasks.Add(task);
                InvalidateSortedTasksCache();
            }
        }

        public void CompleteTask(int taskValue = 1) { }
        public void AddNewTask(int taskValue = 1) { }
    }

    /// <summary>
    /// Bộ so khớp OOP phân loại nhiệm vụ cho từng Hồi một cách tường minh, dễ bảo trì.
    /// </summary>
    public static class ActTaskMatcher
    {
        public static bool MatchesAct(GameTaskObject t, MatchAct act)
        {
            if (t == null) return false;

            // picpod2 là buồng điều nhiệt phụ của ChemicalMixingStation, không phải task độc lập
            if (t.GetComponent<VaccineSynthesisPod>() != null)
                return false;

            // Hồi 1 chỉ gồm nguồn điện & biến áp; không bao giờ chứa tài liệu mảnh phiếu hay trạm pha chế
            if (act == MatchAct.Act1_Power)
            {
                if (t.GetComponent<ChemicalMixingStation>() != null)
                    return false;

                string rawName = (t.displayName + " " + t.gameObject.name).ToLower();
                if (rawName.Contains("tài liệu") || rawName.Contains("phiếu") || rawName.Contains("formula") || rawName.Contains("vaccine") || rawName.Contains("pha chế"))
                    return false;
            }

            // Nếu đã được gán tường minh trong Inspector (khác Lobby = Tự Động Nhận Diện)
            if (t.assignedAct != MatchAct.Lobby)
            {
                return t.assignedAct == MatchAct.All || t.assignedAct == act;
            }

            // Chỉ fallback nhận diện theo tên khi assignedAct == MatchAct.Lobby (Tự Động Nhận Diện)
            string n = (t.displayName + " " + t.gameObject.name).ToLower();

            return act switch
            {
                MatchAct.Act1_Power => IsAct1PowerTask(n),
                MatchAct.Act2_Labs => IsAct2LabsTask(n),
                MatchAct.Act3_Vaccine => IsAct3VaccineTask(n),
                MatchAct.Evacuation => IsEvacuationTask(n),
                _ => false
            };
        }

        private static bool IsAct1PowerTask(string n)
        {
            if (n.Contains("điều áp") || n.Contains("regulator") || n.Contains("kỹ thuật") || n.Contains("tech") || n.Contains("số 3"))
                return false;
            return n.Contains("cấp điện") || n.Contains("phát điện") || n.Contains("biến áp") || n.Contains("fuel") || n.Contains("transformer") || n.Contains("generator");
        }

        private static bool IsAct2LabsTask(string n)
        {
            return n.Contains("đông lạnh") || n.Contains("kỹ thuật") || n.Contains("điều áp") || n.Contains("regulator") || n.Contains("phân tích") || n.Contains("mật khẩu") || n.Contains("tài liệu") || n.Contains("kho mật") || n.Contains("morse") || n.Contains("secret") || n.Contains("số 3");
        }

        private static bool IsAct3VaccineTask(string n)
        {
            return n.Contains("pha chế") || n.Contains("vaccine") || n.Contains("tổng hợp");
        }

        private static bool IsEvacuationTask(string n)
        {
            return n.Contains("sơ tán") || n.Contains("bãi đáp") || n.Contains("helipad");
        }
    }
}
