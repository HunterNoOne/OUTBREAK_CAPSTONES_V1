using Fusion;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System;

namespace Outbreak.Game
{
    public class TaskManager : NetworkBehaviour
    {
        public static TaskManager Instance { get; private set; }

        [Header("Task Settings")]
        [SerializeField] private int tasksToActivate = 3;

        [Networked] public int RequiredTotalTasks { get; set; }
        [Networked] public int CompletedTasks { get; set; }
        [Networked] public NetworkBool IsGameWon { get; set; }

        private ChangeDetector _changeDetector;

        private List<GameTaskObject> _allTasks = new List<GameTaskObject>();
        
        // Cần truy cập từ bên ngoài UI
        public List<GameTaskObject> ActiveTasks { get; private set; } = new List<GameTaskObject>();

        // Events
        public event Action<GameTaskObject> OnTaskCompleted;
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

            if (_allTasks.Count == 0)
            {
                Debug.LogWarning("[TaskManager] CHÚ Ý: Không tìm thấy GameTaskObject nào! Có thể chúng chưa được load hoặc không nằm trong active scene.");
                yield break;
            }

            int toActivate = Mathf.Min(tasksToActivate, _allTasks.Count);
            RequiredTotalTasks = toActivate;
            CompletedTasks = 0;
            IsGameWon = false;

            // Xử lý logic Mandatory vs Random
            var mandatoryTasks = _allTasks.Where(t => t.isMandatory).ToList();
            var optionalTasks = _allTasks.Where(t => !t.isMandatory).ToList();
            
            System.Random rng = new System.Random();
            var shuffledOptionalTasks = optionalTasks.OrderBy(x => rng.Next()).ToList();

            List<GameTaskObject> selectedTasks = new List<GameTaskObject>();
            
            // Ưu tiên chọn mandatory trước
            foreach (var task in mandatoryTasks)
            {
                if (selectedTasks.Count < toActivate)
                    selectedTasks.Add(task);
            }

            // Điền thêm các task random cho đủ số lượng
            foreach (var task in shuffledOptionalTasks)
            {
                if (selectedTasks.Count < toActivate)
                    selectedTasks.Add(task);
            }

            // Kích hoạt các task được chọn, tắt phần còn lại
            ActiveTasks.Clear();
            List<int> activeIndices = new List<int>();

            for (int i = 0; i < _allTasks.Count; i++)
            {
                var task = _allTasks[i];
                if (selectedTasks.Contains(task))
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

            // Client luôn tìm và sort giống hệt Host
            _allTasks = FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OrderBy(t => t.gameObject.name).ThenBy(t => t.transform.position.x).ToList();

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
            if (task == null) return;
            Debug.Log($"[TaskManager] Nhận yêu cầu CompleteTask: {task.displayName}. HasStateAuthority: {HasStateAuthority}");

            int taskIndex = _allTasks.IndexOf(task);
            string taskName = task.gameObject != null ? task.gameObject.name : "";
            string displayName = task.displayName ?? "";

            // Luôn đánh dấu task này đã xong
            task.MarkComplete();

            if (Object != null && Object.IsValid && !HasStateAuthority)
            {
                // Client: gửi yêu cầu lên Host kèm cả index và tên để đảm bảo 100% không bị lệch
                RPC_RequestCompleteTask(taskIndex, taskName, displayName);
                // Kích hoạt local event ngay trên client này
                OnTaskCompleted?.Invoke(task);
                return;
            }

            CompletedTasks += 1;
            Debug.Log($"[TaskManager] Đã tăng CompletedTasks = {CompletedTasks}/{RequiredTotalTasks}");

            // Thông báo UI local của Host
            OnTaskCompleted?.Invoke(task);

            // Báo cho tất cả client khác qua mạng
            if (Object != null && Object.IsValid && HasStateAuthority)
            {
                RPC_NotifyTaskCompleted(taskIndex, taskName, displayName);
            }

            CheckWinCondition();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestCompleteTask(int taskIndex, string taskName, string displayName)
        {
            GameTaskObject matchedTask = FindTaskByIndexOrName(taskIndex, taskName, displayName);
            if (matchedTask != null)
            {
                CompleteTask(matchedTask);
            }
            else
            {
                Debug.LogWarning($"[TaskManager] Host không tìm thấy task với index: {taskIndex}, name: {taskName}, displayName: {displayName}. Tăng count fallback.");
                CompleteTask(1);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyTaskCompleted(int taskIndex, string taskName, string displayName)
        {
            if (HasStateAuthority) return; // Host đã xử lý rồi

            GameTaskObject matchedTask = FindTaskByIndexOrName(taskIndex, taskName, displayName);
            if (matchedTask != null)
            {
                matchedTask.MarkComplete();
                OnTaskCompleted?.Invoke(matchedTask);
                Debug.Log($"<color=#00FFA3>[TaskManager] [Client] Đã đồng bộ hoàn thành task qua mạng: {matchedTask.displayName}</color>");
            }
            else
            {
                Debug.LogWarning($"[TaskManager] [Client] Nhận hoàn thành task index: {taskIndex}, name: {taskName} nhưng không khớp instance.");
            }
        }

        public GameTaskObject FindTaskByIndexOrName(int taskIndex, string taskName, string displayName)
        {
            // 1. Thử theo index nếu hợp lệ
            if (taskIndex >= 0 && taskIndex < _allTasks.Count)
            {
                var candidate = _allTasks[taskIndex];
                if (candidate != null)
                {
                    if (string.IsNullOrEmpty(taskName) || candidate.gameObject.name == taskName || candidate.displayName == displayName)
                    {
                        return candidate;
                    }
                }
            }

            // 2. Tìm trong _allTasks hoặc ActiveTasks theo tên
            foreach (var t in _allTasks)
            {
                if (t == null) continue;
                if (!string.IsNullOrEmpty(taskName) && t.gameObject.name == taskName) return t;
                if (!string.IsNullOrEmpty(displayName) && t.displayName == displayName) return t;
            }

            // 3. Tìm trong toàn bộ scene (kể cả inactive)
            var allSceneTasks = FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in allSceneTasks)
            {
                if (t == null) continue;
                if (!string.IsNullOrEmpty(taskName) && t.gameObject.name == taskName) return t;
                if (!string.IsNullOrEmpty(displayName) && t.displayName == displayName) return t;
            }

            return null;
        }

        private void CheckWinCondition()
        {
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
    }
}
