using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>
    /// Định nghĩa cấu hình một nhiệm vụ trong trận đấu.
    /// Giúp thiết kế viên dễ dàng thêm mới, phân loại, sắp xếp và gán điều kiện kích hoạt.
    /// </summary>
    [Serializable]
    public class TaskDefinitionEntry
    {
        [Tooltip("Mã số định danh duy nhất (VD: 101, 102, 201, 301, ...)")]
        public int taskId;

        [Tooltip("Mã chuỗi ký hiệu (VD: TASK_GEN_MAIN, TASK_DOC_1, ...)")]
        public string taskKey;

        [Tooltip("Tên hiển thị trên giao diện người chơi")]
        public string displayName;

        [Tooltip("Mã phòng tương ứng trên Minimap (HUB, GEN_MAIN, WORKSHOP, CHEMICAL, ...)")]
        public string roomId;

        [Tooltip("Hồi xuất hiện của nhiệm vụ")]
        public MatchAct assignedAct = MatchAct.Act1_Power;

        [Tooltip("Phân loại nhiệm vụ (Mục tiêu chính, Hạ tầng phòng, hay Nhiệm vụ phụ)")]
        public TaskCategory category = TaskCategory.MainObjective;

        [Tooltip("Nhiệm vụ bắt buộc hoàn thành để chuyển sang Hồi kế tiếp")]
        public bool isMandatory = true;

        [Tooltip("Thứ tự ưu tiên sắp xếp hiển thị trên TaskList")]
        public int sortOrder = 0;

        [Tooltip("Điều kiện kích hoạt: Danh sách Task ID bắt buộc phải hoàn thành trước thì task này mới mở")]
        public List<int> prerequisiteTaskIds = new List<int>();

        [Tooltip("Ghi chú hướng dẫn cho thiết kế viên")]
        [TextArea(1, 2)]
        public string description;
    }

    /// <summary>
    /// Bảng cơ sở dữ liệu nhiệm vụ (ScriptableObject).
    /// Cho phép thêm, sửa, phân chia phòng và cấu hình điều kiện kích hoạt một cách trực quan trong Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "TaskDatabase", menuName = "Outbreak/Tasks/Task Database", order = 10)]
    public class TaskDatabaseSO : ScriptableObject
    {
        private static TaskDatabaseSO _cachedInstance;

        public static void InvalidateCache()
        {
            _cachedInstance = null;
        }

        public static TaskDatabaseSO Instance
        {
            get
            {
#if UNITY_EDITOR
                if (!Application.isPlaying && _cachedInstance == null)
                {
                    // Ưu tiên load từ TaskOs nếu người dùng làm việc tại thư mục đó, hoặc Resources
                    string[] guids = UnityEditor.AssetDatabase.FindAssets("TaskDatabase t:TaskDatabaseSO");
                    if (guids.Length > 0)
                    {
                        for (int i = 0; i < guids.Length; i++)
                        {
                            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<TaskDatabaseSO>(path);
                            if (asset != null)
                            {
                                _cachedInstance = asset;
                                break;
                            }
                        }
                    }
                }
#endif
                if (_cachedInstance == null)
                {
                    _cachedInstance = Resources.Load<TaskDatabaseSO>("TaskDatabase");
                    if (_cachedInstance == null)
                    {
                        _cachedInstance = Resources.Load<TaskDatabaseSO>("TaskOs/TaskDatabase");
                    }
                }
                return _cachedInstance;
            }
        }

        [Header("Danh Sách Nhiệm Vụ Toàn Trận")]
        [SerializeField] private List<TaskDefinitionEntry> tasks = new List<TaskDefinitionEntry>();

        public IReadOnlyList<TaskDefinitionEntry> AllTasks => tasks;

        public TaskDefinitionEntry GetTask(int taskId)
        {
            return tasks.Find(t => t != null && t.taskId == taskId);
        }

        public TaskDefinitionEntry GetTaskByKey(string taskKey)
        {
            if (string.IsNullOrEmpty(taskKey)) return null;
            return tasks.Find(t => t != null && string.Equals(t.taskKey, taskKey, StringComparison.OrdinalIgnoreCase));
        }

        public TaskDefinitionEntry FindTaskByName(string taskName)
        {
            if (string.IsNullOrEmpty(taskName)) return null;
            string lower = taskName.ToLower().Trim();

            // 1. Khớp chính xác
            var exact = tasks.Find(t => t != null && !string.IsNullOrEmpty(t.displayName) && t.displayName.ToLower().Trim() == lower);
            if (exact != null) return exact;

            // 2. Khớp từ khóa
            return tasks.Find(t => t != null && !string.IsNullOrEmpty(t.displayName) && (lower.Contains(t.displayName.ToLower()) || t.displayName.ToLower().Contains(lower)));
        }

        public string GetRoomIdForTask(int taskId, string taskName)
        {
            if (taskId > 0)
            {
                var entry = GetTask(taskId);
                if (entry != null && !string.IsNullOrEmpty(entry.roomId)) return entry.roomId;
            }

            if (!string.IsNullOrEmpty(taskName))
            {
                var entry = FindTaskByName(taskName);
                if (entry != null && !string.IsNullOrEmpty(entry.roomId)) return entry.roomId;
            }

            return null;
        }

        public List<TaskDefinitionEntry> GetTasksForAct(MatchAct act)
        {
            return tasks.FindAll(t => t != null && (t.assignedAct == act || t.assignedAct == MatchAct.All));
        }

        public void SetTasks(List<TaskDefinitionEntry> newTasks)
        {
            tasks = newTasks ?? new List<TaskDefinitionEntry>();
        }
    }
}
