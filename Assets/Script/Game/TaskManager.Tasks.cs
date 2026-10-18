using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using UnityEngine;
using Outbreak.WireTask;

namespace Outbreak.Game
{
    /// <summary>
    /// Quản lý danh mục nhiệm vụ (Task Registry), kích hoạt theo Hồi và đồng bộ mạng đa người chơi.
    /// Tách biệt từ TaskManager theo nguyên lý Single Responsibility Principle (SRP).
    /// </summary>
    public partial class TaskManager
    {
        private List<GameTaskObject> _allTasks = new List<GameTaskObject>();
        private readonly HashSet<int> _completedTaskIndices = new HashSet<int>();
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
            ActiveTasks.Clear();

            foreach (var t in _allTasks)
            {
                if (t == null) continue;

                // 1. Hạ tầng phòng (E-Boxes, cầu dao...): Luôn luôn active trong mọi Hồi
                if (t.category == TaskCategory.RoomInfrastructure || t.GetComponent<EBoxInteraction>() != null)
                {
                    t.Activate();
                    continue;
                }

                // 2. Kiểm tra xem Task có thuộc về Hồi hiện tại hay không qua bộ lọc OOP ActTaskMatcher
                if (ActTaskMatcher.MatchesAct(t, act))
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
        }

        public bool AreAllMandatoryTasksDoneForCurrentAct()
        {
            var sourceList = (_allTasks != null && _allTasks.Count > 0) ? _allTasks : SortedTasks();
            var mandatory = sourceList.FindAll(t => t != null && t.isMandatory && ActTaskMatcher.MatchesAct(t, CurrentAct));
            if (mandatory.Count == 0) return true;
            return mandatory.TrueForAll(t => t.IsCompleted);
        }

        // ── Xử lý hoàn thành nhiệm vụ & Đồng bộ mạng ─────────────────────────

        public void CompleteTask(GameTaskObject task)
        {
            if (task == null) return;

            int taskIndex = SortedTaskIndex(task);
            if (taskIndex < 0) taskIndex = _allTasks.IndexOf(task);

            if (Object != null && Object.IsValid && !HasStateAuthority)
            {
                if (taskIndex >= 0)
                    RPC_ReportTaskCompleted(taskIndex);

                // Cập nhật phản hồi tức thời cho client
                task.MarkComplete();
                ClearEBoxSabotage(task);
                if (taskIndex >= 0) _completedTaskIndices.Add(taskIndex);
                ActiveTasks.Remove(task);
                OnTaskCompleted?.Invoke(task);
                return;
            }

            InternalCompleteTask(task, taskIndex);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReportTaskCompleted(int taskIndex)
        {
            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null && taskIndex >= 0 && taskIndex < _allTasks.Count)
                task = _allTasks[taskIndex];

            if (task != null)
            {
                InternalCompleteTask(task, taskIndex);
            }
        }

        private void InternalCompleteTask(GameTaskObject task, int taskIndex)
        {
            if (task == null) return;
            if (taskIndex >= 0 && _completedTaskIndices.Contains(taskIndex)) return; // Tránh cộng trùng

            string n = (task.displayName + " " + task.gameObject.name).ToLower();

            if (n.Contains("phân tích") || n.Contains("cold")) ReportColdStorageAnalyzed();
            else if (n.Contains("tài liệu") || n.Contains("docs") || n.Contains("mật khẩu") || n.Contains("kho mật") || n.Contains("morse")) ReportFinalDocsCollected();
            else if (n.Contains("vaccine") || n.Contains("tổng hợp")) ReportVaccineCrafted();
            else if (n.Contains("biến áp") || n.Contains("transformer")) PowerGridManager.Instance?.SetTransformerRepaired(true);

            task.MarkComplete();
            ClearEBoxSabotage(task);

            if (taskIndex >= 0)
                _completedTaskIndices.Add(taskIndex);

            // Chỉ tăng biến đếm tiến độ Hồi hiện tại nếu task này thuộc về Hồi hiện tại
            bool matchesCurrentAct = ActTaskMatcher.MatchesAct(task, CurrentAct) || task.category == TaskCategory.RoomInfrastructure;
            if (matchesCurrentAct)
            {
                CompletedTasks += 1;
            }

            ActiveTasks.Remove(task);
            OnTaskCompleted?.Invoke(task);

            if (CurrentAct == MatchAct.Act1_Power && AreAllMandatoryTasksDoneForCurrentAct())
            {
                AdvanceToAct(MatchAct.Act2_Labs);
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
                ActiveTasks.Remove(task);
                OnTaskCompleted?.Invoke(task);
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
            foreach (int idx in completedTaskIndices)
            {
                if (idx >= 0 && idx < _allTasks.Count)
                {
                    _allTasks[idx].AcknowledgeCompleted();
                    _completedTaskIndices.Add(idx);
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
                if (t.GetComponent<ChemicalFormulaPage>() != null
                    || t.GetComponent<ChemicalFormulaSheet>() != null
                    || t.GetComponent<ChemicalMixingStation>() != null)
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
