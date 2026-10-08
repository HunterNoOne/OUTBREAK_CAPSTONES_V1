using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using Fusion;
using OUTBREAK.Core;
using OUTBREAK.Game;
using Outbreak.Game;

namespace Outbreak.UI
{
    public class TaskListUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI counterText;
        [SerializeField] private Transform taskListContainer;
        [SerializeField] private GameObject taskEntryPrefab; // Prefab có chứa class TaskEntryUI hoặc cấu trúc tương tự

        private Dictionary<GameTaskObject, TaskEntryUI> _entries = new Dictionary<GameTaskObject, TaskEntryUI>();

        private IEnumerator Start()
        {
            Debug.Log("[TaskListUI] Đang khởi tạo, đợi NetworkRunner...");
            // Đợi NetworkRunner và LocalPlayer khởi tạo xong
            NetworkRunner runner = null;
            while (runner == null || runner.LocalPlayer == PlayerRef.None)
            {
                runner = FindFirstObjectByType<NetworkRunner>();
                yield return new WaitForSeconds(0.5f);
            }

            Debug.Log($"[TaskListUI] Đã tìm thấy LocalPlayer. Role: {PlayerRoleRegistry.GetRole(runner.LocalPlayer)}");

            // Kiểm tra role local
            PlayerRole localRole = PlayerRoleRegistry.GetRole(runner.LocalPlayer);
            
            // Chỉ hiển thị cho Survivor hoặc DCA
            bool shouldShow = localRole == PlayerRole.Survivor || localRole == PlayerRole.DCA;
            
            if (!shouldShow)
            {
                Debug.Log("[TaskListUI] Role không phải Survivor/DCA -> Ẩn UI.");
                gameObject.SetActive(false);
                yield break;
            }

            Debug.Log("[TaskListUI] Đợi TaskManager.Instance...");
            // Đợi TaskManager khởi tạo xong
            while (TaskManager.Instance == null)
            {
                yield return new WaitForSeconds(0.5f);
            }
            
            Debug.Log("[TaskListUI] Đã link với TaskManager! Subscribe events...");

            TaskManager.Instance.OnTasksActivated += HandleTasksActivated;
            TaskManager.Instance.OnTaskCompleted += HandleTaskCompleted;
            TaskManager.Instance.OnAllTasksCompleted += HandleAllTasksCompleted;
            
            // Nếu TaskManager đã khởi tạo xong task trước khi script này chạy
            if (TaskManager.Instance.ActiveTasks != null && TaskManager.Instance.ActiveTasks.Count > 0)
            {
                Debug.Log($"[TaskListUI] TaskManager đã có {TaskManager.Instance.ActiveTasks.Count} tasks, gọi HandleTasksActivated ngay lập tức!");
                HandleTasksActivated(TaskManager.Instance.ActiveTasks);
            }
            else
            {
                Debug.Log("[TaskListUI] TaskManager chưa kích hoạt task nào, đang chờ OnTasksActivated event...");
            }
        }

        private void OnDestroy()
        {
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTasksActivated -= HandleTasksActivated;
                TaskManager.Instance.OnTaskCompleted -= HandleTaskCompleted;
                TaskManager.Instance.OnAllTasksCompleted -= HandleAllTasksCompleted;
            }
        }

        private void HandleTasksActivated(List<GameTaskObject> activeTasks)
        {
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
                            kvp.Value?.MarkAsCompleted();
                            break;
                        }
                    }
                }
            }
            UpdateCounter();
        }

        private void HandleAllTasksCompleted()
        {
            UpdateCounter();
        }

        private void UpdateCounter()
        {
            if (TaskManager.Instance != null)
            {
                int completed = TaskManager.Instance.CompletedTasks;
                int total = TaskManager.Instance.RequiredTotalTasks;
                if (counterText != null)
                {
                    counterText.text = $"{completed}/{total}";
                }
            }
        }
    }
}
