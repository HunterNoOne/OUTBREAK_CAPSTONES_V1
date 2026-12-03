using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using UnityEngine;
using OUTBREAK.Game;
using Outbreak.WireTask;
using Outbreak.PasswordDoor;

namespace Outbreak.Game
{
    public partial class TaskManager
    {
        private const int StoragePasscodeTaskId = 204;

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
            if (_sortedTasksCache == null || _sortedTasksCache.Count == 0 || _sortedTasksCache[0] == null)
            {
                // Deterministic tie-breakers ensure Host and Clients always map the exact same taskIndex.
                _sortedTasksCache = FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .OrderBy(t => t.gameObject.name, StringComparer.Ordinal)
                    .ThenBy(t => Mathf.RoundToInt(t.transform.position.x * 100f))
                    .ThenBy(t => Mathf.RoundToInt(t.transform.position.y * 100f))
                    .ThenBy(t => Mathf.RoundToInt(t.transform.position.z * 100f))
                    .ThenBy(t => t.TaskIdInt)
                    .ToList();
            }
            return _sortedTasksCache;
        }

        private static bool IsRoomInfrastructureTask(GameTaskObject task)
        {
            return task != null && (task.category == TaskCategory.RoomInfrastructure || task.GetComponent<EBoxInteraction>() != null);
        }

        private static bool IsPasswordKeypadTask(GameTaskObject task)
        {
            return task != null && (task.TaskIdInt == StoragePasscodeTaskId || task.GetComponent<DoorPasswordBoard>() != null);
        }

        private IEnumerator WaitAndInitMatchTasks()
        {
            yield return new WaitForSeconds(0.5f);

            InvalidateSortedTasksCache();
            _allTasks = SortedTasks().ToList();

            foreach (var t in _allTasks)
            {
                if (t != null)
                {
                    t.EnsureRoomIdResolved();
                    GetRoomIdForTask(t);
                }
            }

            SyncAllRoomPowerZoneEBoxes();

            Debug.Log($"[TaskManager] Tìm thấy {_allTasks.Count} GameTaskObject(s). Khởi động Hồi 1.");
            TasksIndexed = true;

            if (!IsPhaseMode)
            {
                string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                MatchStatsTracker.EnsureStarted(sceneName, sceneName);
            }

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
                if (MatchFlowManager.Instance != null && MatchFlowManager.Instance.State == MatchState.Briefing)
                {
                    yield return new WaitForSeconds(1.0f);
                    continue;
                }

                RPC_RequestTaskSync();
                yield return new WaitForSeconds(1.0f);
                retries++;
            }
        }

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

                if (IsRoomInfrastructureTask(t))
                {
                    if (!t.IsCompleted)
                        t.Activate();
                    continue;
                }

                if (_completedTaskIndices.Contains(i) || (t.TaskIdInt > 0 && _completedTaskIds.Contains(t.TaskIdInt)))
                {
                    continue;
                }

                if (ActTaskMatcher.MatchesAct(t, act))
                {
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

            RecalculateActProgressCounters();

            Debug.Log($"[TaskManager] Đã kích hoạt {ActiveTasks.Count} nhiệm vụ cho {act}");
            OnTasksActivated?.Invoke(ActiveTasks);
            OnLocalTasksChanged?.Invoke(ActiveTasks);

            if (Object != null && Object.IsValid && HasStateAuthority)
            {
                BroadcastActiveTasksSync();
            }
        }

        public List<GameTaskObject> GetTasksForCurrentAct()
        {
            var source = (_allTasks != null && _allTasks.Count > 0) ? _allTasks : SortedTasks();
            var result = new List<GameTaskObject>();
            MatchAct act = CurrentAct;

            for (int i = 0; i < source.Count; i++)
            {
                var task = source[i];
                if (task == null || IsRoomInfrastructureTask(task)) continue;
                if (ActTaskMatcher.MatchesAct(task, act))
                    result.Add(task);
            }

            result.Sort((a, b) =>
            {
                int idA = a.TaskIdInt > 0 ? a.TaskIdInt : int.MaxValue;
                int idB = b.TaskIdInt > 0 ? b.TaskIdInt : int.MaxValue;
                int cmp = idA.CompareTo(idB);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.gameObject.name, b.gameObject.name);
            });

            return result;
        }

        private void RecalculateActProgressCounters()
        {
            if (IsPhaseMode) return;

            var actTasks = GetTasksForCurrentAct();
            int completed = 0;
            for (int i = 0; i < actTasks.Count; i++)
            {
                var task = actTasks[i];
                int idx = _allTasks.IndexOf(task);
                if (idx < 0) idx = SortedTaskIndex(task);
                bool isDone = task.IsCompleted
                    || (task.TaskIdInt > 0 && _completedTaskIds.Contains(task.TaskIdInt))
                    || (task.TaskIdInt <= 0 && idx >= 0 && _completedTaskIndices.Contains(idx));
                if (isDone) completed++;
            }

            RequiredTotalTasks = actTasks.Count;
            CompletedTasks = completed;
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

            for (int i = 0; i < _allTasks.Count; i++)
            {
                var task = _allTasks[i];
                if (task == null) continue;
                bool isDone = (task.TaskIdInt > 0 && _completedTaskIds.Contains(task.TaskIdInt))
                    || (task.TaskIdInt <= 0 && _completedTaskIndices.Contains(i));

                if (selectedTasks.Contains(task) && !isDone)
                {
                    task.Activate();
                    ActiveTasks.Add(task);
                }
                else
                {
                    task.Deactivate();
                }
            }

            BroadcastActiveTasksSync();
            OnTasksActivated?.Invoke(ActiveTasks);
            OnLocalTasksChanged?.Invoke(ActiveTasks);
        }

        public bool AreAllMandatoryTasksDoneForCurrentAct()
        {
            var sourceList = (_allTasks != null && _allTasks.Count > 0) ? _allTasks : SortedTasks();
            var mandatory = sourceList.FindAll(t => t != null && t.isMandatory && ActTaskMatcher.MatchesAct(t, CurrentAct));
            if (mandatory.Count == 0) return true;
            return mandatory.TrueForAll(t => t.IsCompleted || (t.TaskIdInt > 0 && _completedTaskIds.Contains(t.TaskIdInt)));
        }

        private bool ArePrerequisitesMetForAct(GameTaskObject task, MatchAct currentAct)
        {
            if (task == null) return false;
            if (IsPasswordKeypadTask(task)) return true;

            int[] prereqs = task.PrerequisiteTaskIds;
            if (prereqs == null || prereqs.Length == 0) return true;

            for (int i = 0; i < prereqs.Length; i++)
            {
                int reqId = prereqs[i];
                if (_completedTaskIds.Contains(reqId)) continue;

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
                Debug.Log("[TaskManager] Đã mở khóa thêm nhiệm vụ tiếp theo theo điều kiện tiên quyết!");
                OnTasksActivated?.Invoke(ActiveTasks);
                OnLocalTasksChanged?.Invoke(ActiveTasks);

                if (Object != null && Object.IsValid && HasStateAuthority)
                {
                    BroadcastActiveTasksSync();
                }
            }
        }

        public void CompleteTask(GameTaskObject task)
        {
            if (task == null) return;

            int taskIndex = _allTasks.IndexOf(task);
            if (taskIndex < 0) taskIndex = SortedTaskIndex(task);

            if (Object != null && Object.IsValid && !HasStateAuthority)
            {
                if (taskIndex >= 0 || task.TaskIdInt > 0)
                    RPC_ReportTaskCompleted(taskIndex, task.TaskIdInt);
                return;
            }

            InternalCompleteTask(task, taskIndex, Runner != null ? Runner.LocalPlayer : PlayerRef.None);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReportTaskCompleted(int taskIndex, int taskId = 0, RpcInfo info = default)
        {
            GameTaskObject task = ResolveTask(taskIndex, taskId);
            if (task != null)
            {
                int resolvedIdx = _allTasks.IndexOf(task);
                if (resolvedIdx >= 0) taskIndex = resolvedIdx;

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

                        var pState = playerObj.GetComponent<PlayerState>();
                        if (pState != null && pState.IsInfected)
                        {
                            Debug.LogWarning($"[TaskManager] Từ chối hoàn thành task '{task.displayName}' từ {info.Source}: Người chơi là Infected!");
                            return;
                        }
                    }
                }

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
            if (task.TaskIdInt > 0 && _completedTaskIds.Contains(task.TaskIdInt)) return;
            if (task.TaskIdInt <= 0 && taskIndex >= 0 && _completedTaskIndices.Contains(taskIndex)) return;

            if (completer != PlayerRef.None)
                MatchStatsTracker.Instance?.RecordTaskCompleted(completer);

            string n = (task.displayName + " " + task.gameObject.name).ToLower();

            if (n.Contains("phân tích") || n.Contains("cold")) ReportColdStorageAnalyzed();
            else if (n.Contains("tài liệu") || n.Contains("docs") || n.Contains("mật khẩu") || n.Contains("kho mật") || n.Contains("morse")) ReportFinalDocsCollected();
            else if (n.Contains("vaccine") || n.Contains("tổng hợp")) ReportVaccineCrafted();
            else if (n.Contains("biến áp") || n.Contains("transformer")) PowerGridManager.Instance?.SetTransformerRepaired(true);

            task.MarkComplete();
            MarkEBoxRepaired(task);

            if (taskIndex >= 0)
                _completedTaskIndices.Add(taskIndex);
            if (task.TaskIdInt > 0)
                _completedTaskIds.Add(task.TaskIdInt);

            if (IsPhaseMode)
            {
                if (!IsRoomInfrastructureTask(task))
                    CompletedTasks += 1;
            }
            else
            {
                RecalculateActProgressCounters();
            }

            ActiveTasks.Remove(task);
            string roomId = GetRoomIdForTask(task);
            OnTaskCompleted?.Invoke(task);
            OnLocalTaskCompleted?.Invoke(task, roomId);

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

            if (Object != null && Object.IsValid && HasStateAuthority && (taskIndex >= 0 || task.TaskIdInt > 0))
            {
                RPC_BroadcastTaskCompleted(taskIndex, task.TaskIdInt);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_BroadcastTaskCompleted(int taskIndex, int taskId = 0)
        {
            if (HasStateAuthority) return;

            GameTaskObject task = ResolveTask(taskIndex, taskId);
            if (task != null)
            {
                int localIdx = _allTasks.IndexOf(task);
                if (localIdx >= 0) _completedTaskIndices.Add(localIdx);
                else if (taskIndex >= 0 && task.TaskIdInt <= 0) _completedTaskIndices.Add(taskIndex);

                if (task.TaskIdInt > 0) _completedTaskIds.Add(task.TaskIdInt);
                else if (taskId > 0) _completedTaskIds.Add(taskId);

                task.MarkComplete();
                MarkEBoxRepaired(task);
                ActiveTasks.Remove(task);
                RecalculateActProgressCounters();
                string roomId = GetRoomIdForTask(task);
                OnTaskCompleted?.Invoke(task);
                OnLocalTaskCompleted?.Invoke(task, roomId);
            }
            else if (taskId > 0)
            {
                _completedTaskIds.Add(taskId);
            }
        }

        private void BroadcastActiveTasksSync()
        {
            BuildSyncPayload(out int[] activeIndices, out int[] activeIds, out int[] completedIndices, out int[] completedIds);
            RPC_SyncActiveTasks(activeIndices, activeIds, completedIndices, completedIds);
        }

        private void BuildSyncPayload(out int[] activeIndices, out int[] activeIds, out int[] completedIndices, out int[] completedIds)
        {
            var actIdxList = new List<int>();
            var actIdList = new List<int>();
            for (int i = 0; i < _allTasks.Count; i++)
            {
                var t = _allTasks[i];
                if (t == null || !ActiveTasks.Contains(t)) continue;
                actIdxList.Add(i);
                if (t.TaskIdInt > 0) actIdList.Add(t.TaskIdInt);
            }

            activeIndices = actIdxList.ToArray();
            activeIds = actIdList.ToArray();
            completedIndices = _completedTaskIndices.ToArray();
            completedIds = _completedTaskIds.ToArray();
        }

        private GameTaskObject FindTaskById(int taskId)
        {
            if (taskId <= 0) return null;

            if (_allTasks != null)
            {
                for (int i = 0; i < _allTasks.Count; i++)
                {
                    var t = _allTasks[i];
                    if (t != null && t.TaskIdInt == taskId) return t;
                }
            }

            var live = FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < live.Length; i++)
            {
                if (live[i] != null && live[i].TaskIdInt == taskId) return live[i];
            }
            return null;
        }

        private GameTaskObject ResolveTask(int taskIndex, int taskId)
        {
            if (taskId > 0)
            {
                GameTaskObject byId = FindTaskById(taskId);
                if (byId != null) return byId;
            }

            if (taskIndex >= 0 && taskIndex < _allTasks.Count && _allTasks[taskIndex] != null)
                return _allTasks[taskIndex];

            return TaskAtSortedIndex(taskIndex);
        }

        private void EnsureAllTasksInitializedWithoutShifting()
        {
            if (_allTasks == null || _allTasks.Count == 0)
            {
                InvalidateSortedTasksCache();
                _allTasks = SortedTasks().ToList();
                return;
            }

            var live = FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < live.Length; i++)
            {
                if (live[i] != null && !_allTasks.Contains(live[i]))
                    _allTasks.Add(live[i]);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncActiveTasks(int[] activeTaskIndices, int[] activeTaskIds, int[] completedTaskIndices, int[] completedTaskIds)
        {
            if (HasStateAuthority) return;
            ApplySyncedTasks(activeTaskIndices, activeTaskIds, completedTaskIndices, completedTaskIds, Array.Empty<int>());
        }

        [Rpc(RpcSources.Proxies, RpcTargets.StateAuthority)]
        private void RPC_RequestTaskSync(RpcInfo info = default)
        {
            if (!TasksIndexed || info.Source == PlayerRef.None) return;

            var activeIdx = new List<int>();
            var activeIds = new List<int>();
            for (int i = 0; i < _allTasks.Count; i++)
            {
                var t = _allTasks[i];
                if (t == null || !t.IsTaskActive || IsRoomInfrastructureTask(t)) continue;
                bool isDone = (t.TaskIdInt > 0 && _completedTaskIds.Contains(t.TaskIdInt))
                    || (t.TaskIdInt <= 0 && _completedTaskIndices.Contains(i));
                if (isDone) continue;

                activeIdx.Add(i);
                if (t.TaskIdInt > 0) activeIds.Add(t.TaskIdInt);
            }

            RPC_SyncTasksTo(info.Source, activeIdx.ToArray(), activeIds.ToArray(), _completedTaskIndices.ToArray(), _completedTaskIds.ToArray(), _sabotagedBoxes.ToArray());
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncTasksTo([RpcTarget] PlayerRef target, int[] activeTaskIndices, int[] activeTaskIds, int[] completedTaskIndices, int[] completedTaskIds, int[] sabotagedBoxIndices)
        {
            if (HasStateAuthority) return;
            ApplySyncedTasks(activeTaskIndices, activeTaskIds, completedTaskIndices, completedTaskIds, sabotagedBoxIndices);
        }

        private void ApplySyncedTasks(int[] activeTaskIndices, int[] activeTaskIds, int[] completedTaskIndices, int[] completedTaskIds, int[] sabotagedBoxIndices)
        {
            EnsureAllTasksInitializedWithoutShifting();

            var activeIdxSet = new HashSet<int>(activeTaskIndices ?? Array.Empty<int>());
            var activeIdSet = new HashSet<int>(activeTaskIds ?? Array.Empty<int>());
            var completedIdxSet = new HashSet<int>(completedTaskIndices ?? Array.Empty<int>());
            var completedIdSet = new HashSet<int>(completedTaskIds ?? Array.Empty<int>());

            _completedTaskIndices.Clear();
            _completedTaskIds.Clear();
            foreach (int id in completedIdSet)
            {
                if (id > 0) _completedTaskIds.Add(id);
            }

            ActiveTasks.Clear();
            for (int i = 0; i < _allTasks.Count; i++)
            {
                GameTaskObject task = _allTasks[i];
                if (task == null) continue;

                // Story tasks (TaskIdInt > 0) match strictly by TaskIdInt to avoid index-shift desync when scene tasks despawn.
                bool isCompleted = task.TaskIdInt > 0
                    ? completedIdSet.Contains(task.TaskIdInt)
                    : completedIdxSet.Contains(i);

                if (isCompleted)
                {
                    task.AcknowledgeCompleted();
                    _completedTaskIndices.Add(i);
                    if (task.TaskIdInt > 0) _completedTaskIds.Add(task.TaskIdInt);
                    MarkEBoxRepaired(task);
                    continue;
                }

                if (task.IsCompleted)
                    task.Reopen();

                bool isActive = task.TaskIdInt > 0
                    ? activeIdSet.Contains(task.TaskIdInt)
                    : activeIdxSet.Contains(i);

                if (isActive)
                {
                    task.Activate();
                    ActiveTasks.Add(task);
                }
                else if (IsRoomInfrastructureTask(task))
                {
                    task.Activate();
                }
                else
                {
                    task.Deactivate();
                }
            }

            foreach (int idx in sabotagedBoxIndices)
            {
                GameTaskObject sabotagedTask = (idx >= 0 && idx < _allTasks.Count && _allTasks[idx] != null)
                    ? _allTasks[idx]
                    : TaskAtSortedIndex(idx);
                EBoxInteraction sabotagedBox = sabotagedTask != null ? sabotagedTask.GetComponent<EBoxInteraction>() : null;
                if (sabotagedBox != null)
                {
                    ApplyEBoxOperationalStateLocal(sabotagedTask, sabotagedBox, idx, false);
                }
            }

            RoomPowerZone.EvaluateAllRoomsFromGrid();
            RecalculateActProgressCounters();
            OnTasksActivated?.Invoke(ActiveTasks);
            OnLocalTasksChanged?.Invoke(ActiveTasks);
        }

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

    public static class ActTaskMatcher
    {
        public static bool MatchesAct(GameTaskObject t, MatchAct act)
        {
            if (t == null) return false;

            if (t.GetComponent<VaccineSynthesisPod>() != null)
                return false;

            if (act == MatchAct.Act1_Power)
            {
                if (t.GetComponent<ChemicalMixingStation>() != null)
                    return false;

                string rawName = (t.displayName + " " + t.gameObject.name).ToLower();
                if (rawName.Contains("tài liệu") || rawName.Contains("phiếu") || rawName.Contains("formula") || rawName.Contains("vaccine") || rawName.Contains("pha chế"))
                    return false;
            }

            if (t.assignedAct != MatchAct.Lobby)
            {
                return t.assignedAct == MatchAct.All || t.assignedAct == act;
            }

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
