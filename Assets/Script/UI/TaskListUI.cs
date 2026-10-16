using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using Fusion;
using OUTBREAK.Game;
using Outbreak.Game;

namespace Outbreak.UI
{
    public class TaskListUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI counterText;
        [SerializeField] private TextMeshProUGUI actTitleText;   // Tiêu đề Hồi (Ví dụ: HỒI 1: KHỞI ĐỘNG NGUỒN ĐIỆN)
        [SerializeField] private TextMeshProUGUI timerText;      // Đồng hồ trận đấu 25:00
        [SerializeField] private Transform taskListContainer;
        [SerializeField] private GameObject taskEntryPrefab; // Prefab có chứa class TaskEntryUI hoặc cấu trúc tương tự

        private Dictionary<GameTaskObject, TaskEntryUI> _entries = new Dictionary<GameTaskObject, TaskEntryUI>();
        private CanvasGroup _visibility;
        private PlayerState _localPlayer;
        private TaskManager _taskManager;
        private float _nextPlayerSearch;

        private void Awake()
        {
            _visibility = GetComponent<CanvasGroup>();
            if (_visibility == null)
                _visibility = gameObject.AddComponent<CanvasGroup>();
            SetVisible(false);
        }

        private void LateUpdate()
        {
            if (_localPlayer == null || _localPlayer.Object == null
                || !_localPlayer.Object.IsValid || !_localPlayer.HasInputAuthority)
            {
                _localPlayer = null;
                if (Time.unscaledTime >= _nextPlayerSearch)
                {
                    // Bind to this HUD's runner when Fusion uses multiple peers.
                    NetworkRunner runner = NetworkRunner.GetRunnerForGameObject(gameObject);
                    _localPlayer = PlayerState.FindLocalPlayer(runner);
                    _nextPlayerSearch = Time.unscaledTime + 0.25f;
                }
            }

            // Registry values are local to a process; CurrentRole is replicated to clients.
            bool visible = _localPlayer != null && _localPlayer.IsNetworkReady
                && (_localPlayer.IsSurvivor || _localPlayer.IsDCA);
            SetVisible(visible);

            if (visible && _taskManager != null)
            {
                UpdateCounter();
            }
        }

        private void SetVisible(bool visible)
        {
            _visibility.alpha = visible ? 1f : 0f;
            _visibility.interactable = visible;
            _visibility.blocksRaycasts = visible;
        }

        private IEnumerator Start()
        {
            // Tự động kích hoạt hệ thống dẫn đường đến nhiệm vụ
            TaskNavigationGuide.EnsureInstance();

            Debug.Log("[TaskListUI] Đợi TaskManager.Instance...");
            // Đợi TaskManager khởi tạo xong
            while (TaskManager.Instance == null)
            {
                yield return new WaitForSeconds(0.5f);
            }
            
            Debug.Log("[TaskListUI] Đã link với TaskManager! Subscribe events...");
            _taskManager = TaskManager.Instance;
            _taskManager.OnTasksActivated += HandleTasksActivated;
            _taskManager.OnTaskCompleted += HandleTaskCompleted;
            _taskManager.OnTaskReopened += HandleTaskReopened;
            _taskManager.OnAllTasksCompleted += HandleAllTasksCompleted;
            _taskManager.OnActChanged += HandleActChanged;
            
            // Cập nhật tiêu đề Hồi hiện tại
            UpdateActHeader();

            // Nếu TaskManager đã khởi tạo xong task trước khi script này chạy
            if (_taskManager.ActiveTasks != null && _taskManager.ActiveTasks.Count > 0)
            {
                Debug.Log($"[TaskListUI] TaskManager đã có {TaskManager.Instance.ActiveTasks.Count} tasks, gọi HandleTasksActivated ngay lập tức!");
                HandleTasksActivated(_taskManager.ActiveTasks);
            }
            else
            {
                Debug.Log("[TaskListUI] TaskManager chưa kích hoạt task nào, đang chờ OnTasksActivated event...");
            }
        }

        private void OnDestroy()
        {
            if (_taskManager != null)
            {
                _taskManager.OnTasksActivated -= HandleTasksActivated;
                _taskManager.OnTaskCompleted -= HandleTaskCompleted;
                _taskManager.OnTaskReopened -= HandleTaskReopened;
                _taskManager.OnAllTasksCompleted -= HandleAllTasksCompleted;
                _taskManager.OnActChanged -= HandleActChanged;
            }
        }

        private void HandleTasksActivated(List<GameTaskObject> activeTasks)
        {
            if (taskEntryPrefab == null || taskListContainer == null)
            {
                Debug.LogError("[TaskListUI] Missing task entry prefab or container.", this);
                return;
            }
            // Xóa UI cũ (nếu có)
            foreach (Transform child in taskListContainer)
            {
                Destroy(child.gameObject);
            }
            _entries.Clear();

            // Tạo UI mới
            foreach (var task in activeTasks)
            {
                if (taskEntryPrefab == null || taskListContainer == null)
                {
                    Debug.LogError("[TaskListUI] THIẾU PREFAB HOẶC CONTAINER! Vui lòng kéo thả taskEntryPrefab và taskListContainer vào script trong Inspector.");
                    return;
                }

                var go = Instantiate(taskEntryPrefab, taskListContainer);
                var entryUI = go.GetComponent<TaskEntryUI>();
                
                if (entryUI != null)
                {
                    entryUI.Initialize(task);
                    _entries[task] = entryUI;
                }
                else
                {
                    Debug.LogError("[TaskListUI] Prefab không có script TaskEntryUI!");
                }
            }
            
            Debug.Log("[TaskListUI] Đã tạo xong danh sách UI.");

            UpdateCounter();
        }

        private void HandleTaskCompleted(GameTaskObject completedTask)
        {
            if (completedTask != null)
            {
                completedTask.MarkComplete();

                if (_entries.TryGetValue(completedTask, out var entryUI))
                {
                    entryUI.MarkAsCompleted();
                }
                else
                {
                    foreach (var kvp in _entries)
                    {
                        if (kvp.Key != null && !string.IsNullOrEmpty(kvp.Key.displayName) &&
                            string.Equals(kvp.Key.displayName, completedTask.displayName, System.StringComparison.OrdinalIgnoreCase))
                        {
                            kvp.Key.MarkComplete();
                            kvp.Value?.MarkAsCompleted();
                            break;
                        }
                    }
                }
            }
            UpdateCounter();
        }

        private void HandleTaskReopened(GameTaskObject reopenedTask)
        {
            if (reopenedTask != null && _entries.TryGetValue(reopenedTask, out TaskEntryUI entryUI))
                entryUI.MarkAsOpen();
            UpdateCounter();
        }

        private void HandleAllTasksCompleted()
        {
            UpdateCounter();
        }

        private void HandleActChanged(MatchAct newAct)
        {
            UpdateActHeader();
            UpdateCounter();
        }

        private void UpdateActHeader()
        {
            if (_taskManager != null && actTitleText != null)
            {
                actTitleText.text = _taskManager.GetActTitle(_taskManager.CurrentAct);
            }
        }

        private void UpdateCounter()
        {
            if (_taskManager == null) return;

            // Định dạng thời gian đếm ngược mm:ss
            float remaining = _taskManager.MatchTimer;
            int min = Mathf.FloorToInt(remaining / 60f);
            int sec = Mathf.FloorToInt(remaining % 60f);
            string timeStr = $"{min:D2}:{sec:D2}";

            if (timerText != null)
            {
                timerText.text = timeStr;
            }

            int completed = _taskManager.CompletedTasks;
            int total = _taskManager.RequiredTotalTasks;

            if (counterText != null)
            {
                // Nếu không có timerText riêng, tích hợp cả Hồi và Đồng hồ vào counterText
                if (timerText == null)
                {
                    counterText.text = $"[HỒI {(int)_taskManager.CurrentAct}/4]  ⏱️ {timeStr}";
                }
                else
                {
                    counterText.text = $"{completed}/{total}";
                }
            }

            if (actTitleText != null)
            {
                actTitleText.text = _taskManager.GetActTitle(_taskManager.CurrentAct);
            }
        }
    }
}
